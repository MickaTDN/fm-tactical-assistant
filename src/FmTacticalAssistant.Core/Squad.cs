using System.Collections.Immutable;

namespace FmTacticalAssistant.Core;

public enum SquadTeam { Unknown, FirstTeam, Reserves, Youth }
public enum LoanStatus { Unknown, None, In, Out }
public enum Availability { Unknown, Available, Unavailable }
public enum AttributeGroup { Technical, Mental, Physical, Goalkeeping, Hidden }

public sealed record PlayerAttribute(string Key, AttributeGroup Group, int? Value);

public sealed record Player(
    uint Uid,
    string Name,
    int? Age,
    SquadTeam Team,
    LoanStatus Loan,
    int? CurrentAbility,
    int? PotentialAbility,
    ImmutableArray<PlayerAttribute> Attributes,
    ImmutableDictionary<string, int?> Positions,
    int? LeftFoot,
    int? RightFoot,
    ImmutableArray<string>? Traits,
    Availability Availability);

public sealed record SquadSnapshot(
    uint ClubUid, string Club, DateTimeOffset CapturedAt, bool IsSynthetic, ImmutableArray<Player> Players);

public enum ConnectionState
{
    Ready, Synthetic, LiveReadingDisabled, GameClosed, AccessDenied, UnsupportedBuild, Loading,
    ClubNotFound, AmbiguousClub, IncompleteRead, SessionChanged, Expired, UnsupportedPlatform
}

public sealed record CaptureResult(ConnectionState State, SquadSnapshot? Snapshot = null);

public interface ISquadSource
{
    CaptureResult Capture(CancellationToken cancellationToken);
    ConnectionState CheckCurrent(CancellationToken cancellationToken);
}
