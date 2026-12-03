using System.Buffers.Binary;
using System.Collections.Immutable;
using FmTacticalAssistant.Core;
using static FmTacticalAssistant.Reader.Fm27Fields;

namespace FmTacticalAssistant.Reader;

// Club, team and loan traversal adapted from FMSuperScout core/Dumper.cs (MIT).
internal sealed class SquadReader(IReadMemory source)
{
    internal const int TeamLimit = 64;
    internal const int SquadLimit = 200;
    private readonly ReadMemory memory = new(source);

    internal (CaptureResult Result, SquadAnchor? Anchor) Capture(CancellationToken cancellationToken)
    {
        var candidates = CandidateScanner.Scan(source, cancellationToken);
        var managers = new List<ManagerAnchor>();
        var players = new Dictionary<ulong, PersonAddress>();
        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (candidate.Offset == ManagerOffset)
            {
                if (FindManagedClub(candidate) is { } manager)
                    managers.Add(manager);
            }
            else
            {
                players.TryAdd(candidate.Person, candidate);
                players.TryAdd(candidate.Block, candidate);
            }
        }

        if (managers.Count == 0)
            return (new(ConnectionState.ClubNotFound), null);
        if (managers.Count != 1)
            return (new(ConnectionState.AmbiguousClub), null);

        var managed = managers[0];
        var clubTeams = memory.Vector(managed.Club + ClubTeams, TeamLimit);
        string? clubName = memory.FmString(managed.Club + ClubName, nested: false) ??
            memory.FmString(managed.Club + ClubShortName, nested: false);
        if (clubTeams is null || clubName is null || !clubTeams.Entries.Contains(managed.Team))
            return (new(ConnectionState.IncompleteRead), null);

        var local = new Dictionary<PersonAddress, byte>();
        var watchedTeams = new List<TeamAnchor>();
        var watchedLinks = new List<MemberLink>();
        foreach (ulong team in clubTeams.Entries.Distinct())
        {
            if (ReadTeam(team, managed.Club) is not { } roster)
                return (new(ConnectionState.IncompleteRead), null);
            watchedTeams.Add(roster);
            foreach (ulong entry in roster.Players.Entries)
            {
                if (entry == 0)
                    continue;
                if (ResolvePlayer(entry, players, out var link) is not { } player)
                    return (new(ConnectionState.IncompleteRead), null);
                if (link is not null)
                    watchedLinks.Add(link);
                local[player] = local.TryGetValue(player, out byte type) ? Math.Min(type, roster.Type) : roster.Type;
            }
        }
        if (local.Count == 0 || !watchedTeams.Any(team => team.Type == 0 && team.Players.Entries.Any(entry => entry != 0)))
            return (new(ConnectionState.IncompleteRead), null);

        // Visit external teams only when a contract points to their club. Keep external
        // memberships exclusively for known members/contracted players of the managed club.
        var (owners, contracted, externalClubs) = FindOwners(candidates, managed.Club, cancellationToken);
        var away = new Dictionary<PersonAddress, (TeamAnchor Team, MemberLink? Link)>();
        var ambiguousAway = new HashSet<PersonAddress>();
        foreach (ulong club in externalClubs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (memory.Vector(club + ClubTeams, TeamLimit) is not { } teams)
                continue;
            foreach (ulong team in teams.Entries.Distinct())
            {
                if (ReadTeam(team, club) is not { } roster)
                    continue;
                foreach (ulong entry in roster.Players.Entries)
                {
                    if (entry == 0 || ResolvePlayer(entry, players, out var link) is not { } player ||
                        !contracted.Contains(player))
                        continue;
                    if (away.TryGetValue(player, out var previous) && previous.Team.Club != club)
                        ambiguousAway.Add(player);
                    else if (previous.Team is null || roster.Type < previous.Team.Type)
                        away[player] = (roster, link);
                }
            }
        }

        var decoder = new PlayerDecoder(source, memory);
        var result = ImmutableArray.CreateBuilder<Player>();
        var watchedPlayers = new List<PlayerAnchor>();
        var uids = new HashSet<uint>();
        var selected = local.Keys.Concat(away.Keys).Distinct();
        foreach (var person in selected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ulong? owner = owners.GetValueOrDefault(person);
            byte? localType = local.TryGetValue(person, out byte type) ? type : null;
            var loan = LoanStatus.Unknown;
            if (owner == managed.Club && !ambiguousAway.Contains(person) && away.TryGetValue(person, out var external))
            {
                loan = LoanStatus.Out;
                watchedTeams.Add(external.Team);
                if (external.Link is not null)
                    watchedLinks.Add(external.Link);
            }
            else if (owner is > 0 && owner != managed.Club && localType is not null)
            {
                loan = LoanStatus.In;
            }

            // Conflicting external memberships establish neither where a player is training
            // nor eligibility. Retain the row for the managed club with unknown loan status.
            var player = decoder.Decode(person, ClassifyTeam(localType), loan);
            if (player is null || !uids.Add(player.Uid))
                return (new(ConnectionState.IncompleteRead), null);
            result.Add(player);
            watchedPlayers.Add(new(person.Person, player.Uid, owner));
        }

        var anchor = new SquadAnchor(managed, clubTeams, watchedTeams.Distinct().ToArray(), watchedPlayers.ToArray(),
            watchedLinks.Distinct().ToArray());
        if (!IsCurrent(anchor, cancellationToken))
            return (new(ConnectionState.SessionChanged), null);

        var snapshot = new SquadSnapshot(managed.ClubUid, clubName, DateTimeOffset.UtcNow, false,
            [.. result.OrderBy(p => p.Team == SquadTeam.Unknown).ThenBy(p => p.Team).ThenBy(p => p.Uid)]);
        return (new(ConnectionState.Ready, snapshot), anchor);
    }

    internal bool IsCurrent(SquadAnchor anchor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (FindManagedClub(new(anchor.Manager.Person, ManagerOffset)) != anchor.Manager ||
            !anchor.ClubTeams.Matches(memory.Vector(anchor.Manager.Club + ClubTeams, TeamLimit)))
            return false;

        foreach (var team in anchor.Teams)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ReadTeam(team.Team, team.Club) is not { } current || current.Type != team.Type ||
                !team.Players.Matches(current.Players))
                return false;
        }

        foreach (var link in anchor.Links)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (memory.Pointer(link.Field) != link.Pointer)
                return false;
        }

        foreach (var player in anchor.Players)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (memory.UInt32(player.Person + PersonUid) != player.Uid || OwnerClub(player.Person) != player.Owner)
                return false;
        }
        return true;
    }

    private ManagerAnchor? FindManagedClub(PersonAddress person)
    {
        uint? uid = memory.UInt32(person.Person + PersonUid);
        ulong? team = ContractTeamOf(person.Person);
        if (uid is null or 0 or uint.MaxValue || team is null or 0)
            return null;

        ulong? manager = memory.Pointer(team.Value + TeamManager);
        if (manager != person.Person && manager != person.Block)
            return null;

        ulong? club = memory.Pointer(team.Value + TeamClub);
        if (club is null or 0 || memory.UInt32(club.Value + PersonUid) is not (> 0 and < uint.MaxValue and var clubUid))
            return null;
        return new(person.Person, uid.Value, team.Value, club.Value, clubUid);
    }

    private (Dictionary<PersonAddress, ulong?> Owners, HashSet<PersonAddress> Contracted, HashSet<ulong> ExternalClubs)
        FindOwners(List<PersonAddress> candidates, ulong managed, CancellationToken cancellationToken)
    {
        var owners = new Dictionary<PersonAddress, ulong?>();
        var contracted = new HashSet<PersonAddress>();
        var externalClubs = new HashSet<ulong>();
        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (candidate.Offset == ManagerOffset)
                continue;
            ulong? club = OwnerClub(candidate.Person);
            owners.TryAdd(candidate, club);
            if (club == managed)
                contracted.Add(candidate);
            else if (club is > 0)
                externalClubs.Add(club.Value);
        }
        return (owners, contracted, externalClubs);
    }

    private ulong? ContractTeamOf(ulong person)
    {
        ulong? contract = memory.Pointer(person + Contract);
        return contract is > 0 ? memory.Pointer(contract.Value + ContractTeam) : contract;
    }

    private ulong? OwnerClub(ulong person)
    {
        ulong? team = ContractTeamOf(person);
        return team is > 0 ? memory.Pointer(team.Value + TeamClub) : team;
    }

    private TeamAnchor? ReadTeam(ulong team, ulong club)
    {
        if (team == 0 || memory.Pointer(team + TeamClub) != club)
            return null;
        Span<byte> type = stackalloc byte[1];
        if (!source.Read(team + TeamType, type) ||
            memory.Vector(team + TeamPlayers, SquadLimit) is not { } players)
            return null;
        return new(team, club, type[0], players);
    }

    private PersonAddress? ResolvePlayer(ulong entry, Dictionary<ulong, PersonAddress> players, out MemberLink? link)
    {
        link = null;
        if (players.TryGetValue(entry, out var direct))
            return direct;
        Span<byte> fields = stackalloc byte[0x88];
        if (!source.Read(entry, fields))
            return null;
        PersonAddress? match = null;
        for (int i = 0; i < fields.Length; i += 8)
        {
            ulong pointer = BinaryPrimitives.ReadUInt64LittleEndian(fields[i..]);
            if (!players.TryGetValue(pointer, out var candidate))
                continue;
            if (match is not null && match != candidate)
                return null;
            link ??= new(entry + (ulong)i, pointer);
            match = candidate;
        }
        return match;
    }

    private static SquadTeam ClassifyTeam(byte? type) => type switch
    {
        0 => SquadTeam.FirstTeam,
        3 => SquadTeam.Reserves,
        >= 10 and < 255 => SquadTeam.Youth,
        _ => SquadTeam.Unknown
    };
}

internal sealed record ManagerAnchor(ulong Person, uint Uid, ulong Team, ulong Club, uint ClubUid);
internal sealed record TeamAnchor(ulong Team, ulong Club, byte Type, PointerVector Players);
internal sealed record PlayerAnchor(ulong Person, uint Uid, ulong? Owner);
internal sealed record MemberLink(ulong Field, ulong Pointer);
internal sealed record SquadAnchor(ManagerAnchor Manager, PointerVector ClubTeams, TeamAnchor[] Teams, PlayerAnchor[] Players,
    MemberLink[] Links);
