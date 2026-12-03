using System.Buffers.Binary;
using System.Text;
using FmTacticalAssistant.Core;
using FmTacticalAssistant.Reader;
using static FmTacticalAssistant.Reader.Fm27Fields;

var tests = new (string Name, Action Run)[]
{
    ("Identidade Steam e PE exata", CheckIdentity),
    ("Política da compilação e demonstração independente", () => CheckSources(args.Contains("--local-homologation"))),
    ("Plantel, equipas, empréstimos e valores desconhecidos", CheckRoster),
    ("Recusa de listas parciais, ambiguidades e UIDs duplicados", CheckPartial),
    ("Invalidação após mudar a carreira ou o plantel", CheckInvalidation),
    ("Cancelamento da leitura", CheckCancellation)
};

int failures = 0;
foreach (var (name, run) in tests)
{
    try
    {
        run();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception error)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {name}: {error}");
    }
}
Console.WriteLine($"{tests.Length - failures}/{tests.Length} verificações passaram.");
return failures == 0 ? 0 : 1;

static void CheckIdentity()
{
    const string manifest = """
        "AppState"
        {
            "appid" "4530370"
            "buildid" "26797085"
            "installdir" "Football Manager 27"
        }
        """;
    Require(BuildIdentity.MatchesSteam(manifest, "Football Manager 27"), "Manifesto válido");
    Require(!BuildIdentity.MatchesSteam(manifest.Replace("26797085", "26797086"), "Football Manager 27"),
        "Build Steam desconhecido");
    Require(!BuildIdentity.MatchesSteam(manifest, "Outro jogo"), "Instalação diferente");
    Require(!BuildIdentity.MatchesSteam(manifest + "\r\n\"buildid\" \"26797085\"", "Football Manager 27"),
        "Valores duplicados");

    var header = new byte[512];
    BinaryPrimitives.WriteUInt16LittleEndian(header, 0x5A4D);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(60), 128);
    var pe = header.AsSpan(128);
    BinaryPrimitives.WriteUInt32LittleEndian(pe, 0x4550);
    BinaryPrimitives.WriteUInt16LittleEndian(pe[4..], 0x8664);
    BinaryPrimitives.WriteUInt32LittleEndian(pe[8..], BuildIdentity.PeTimestamp);
    BinaryPrimitives.WriteUInt16LittleEndian(pe[20..], 240);
    BinaryPrimitives.WriteUInt16LittleEndian(pe[24..], 0x20B);
    BinaryPrimitives.WriteUInt32LittleEndian(pe[80..], BuildIdentity.ImageSize);
    Require(BuildIdentity.MatchesImage(BuildIdentity.ProductVersion, (int)BuildIdentity.ImageSize, header), "PE válido");
    Require(!BuildIdentity.MatchesImage("27.1.1", (int)BuildIdentity.ImageSize, header), "Versão incompleta");
    Require(!BuildIdentity.MatchesImage(BuildIdentity.ProductVersion, 1, header), "Tamanho do módulo incorreto");
    pe[8] ^= 1;
    Require(!BuildIdentity.MatchesImage(BuildIdentity.ProductVersion, (int)BuildIdentity.ImageSize, header),
        "Identidade PE incorreta");
    Require(!BuildIdentity.MatchesImage(BuildIdentity.ProductVersion, (int)BuildIdentity.ImageSize, header.AsSpan(0, 100)),
        "Cabeçalho parcial");
}

static void CheckSources(bool expectLocalHomologation)
{
    Require(LiveSquadSource.LocalHomologationEnabled == expectLocalHomologation, "Política da compilação");
    if (!expectLocalHomologation)
    {
        var live = new LiveSquadSource().Capture(default);
        Require(live is { State: ConnectionState.LiveReadingDisabled, Snapshot: null },
            "O bloqueio precede qualquer ligação");
    }
    var synthetic = new SyntheticSquadSource().Capture(default);
    Require(synthetic is { State: ConnectionState.Synthetic, Snapshot: { IsSynthetic: true, Players.Length: 3 } },
        "Demonstração independente");
}

static void CheckRoster()
{
    var memory = new Fixture();
    // Data reads can fail after a successful scan of the same region.
    memory.FailOnceAt = memory.ReserveBlock + Positions;
    var (result, anchor) = new SquadReader(memory).Capture(default);
    Require(result.State == ConnectionState.Ready && anchor is not null, "Captura válida");
    var snapshot = result.Snapshot!;
    Require(snapshot.ClubUid == 90 && snapshot.Club == "Atlético de Teste" && !snapshot.IsSynthetic &&
        snapshot.Players.Length == 4, "Clube e quatro jogadores");
    var first = snapshot.Players.Single(p => p.Uid == 1);
    Require(first.Name == "Jogador Um" && first.Team == SquadTeam.FirstTeam &&
        first.Loan == LoanStatus.Unknown, "Identidade e categoria");
    Require(first.CurrentAbility == 123 && first.PotentialAbility == 151 &&
        first.Positions["ST"] == 19 && first.Positions["GK"] == 0 &&
        first.RightFoot == 18 && first.LeftFoot == 7, "Escalas");
    foreach (var group in Enum.GetValues<AttributeGroup>())
        Require(first.Attributes.Any(attribute => attribute.Group == group), $"Grupo {group}");
    Require(first.Attributes.Single(a => a.Key == "Pace").Value == 15 &&
        first.Attributes.Single(a => a.Key == "Crossing").Value is null &&
        first.Attributes.Single(a => a.Key == "Professionalism").Value == 14, "Atributos e sentinelas");
    Require(first.Traits is null && first.Availability == Availability.Unknown && first.Age is null, "Campos por validar");
    var reserve = snapshot.Players.Single(p => p.Uid == 2);
    Require(reserve.Team == SquadTeam.Reserves && reserve.Loan == LoanStatus.In &&
        reserve.CurrentAbility is null && reserve.Positions.Values.All(value => value is null), "Cedido ao clube e leitura parcial");
    Require(snapshot.Players.Single(p => p.Uid == 3).Team == SquadTeam.Youth, "Jovens");
    Require(snapshot.Players.Single(p => p.Uid == 4).Loan == LoanStatus.Out, "Cedido a outro clube");
}

static void CheckPartial()
{
    var memory = new Fixture();
    memory.Pointer(Fixture.FirstList, 0x23000);
    Require(new SquadReader(memory).Capture(default).Result is { State: ConnectionState.IncompleteRead, Snapshot: null },
        "Entrada não resolvida invalida a lista");
    memory = new Fixture();
    memory.UInt32(memory.ReservePerson + PersonUid, 1);
    Require(new SquadReader(memory).Capture(default).Result is { State: ConnectionState.IncompleteRead, Snapshot: null },
        "UID duplicado é recusado");
    memory = new Fixture();
    memory.AddSecondManager();
    Require(new SquadReader(memory).Capture(default).Result is { State: ConnectionState.AmbiguousClub, Snapshot: null },
        "Dois treinadores válidos");
    memory = new Fixture();
    memory.Pointer(Fixture.FirstTeam + TeamManager, 0);
    Require(new SquadReader(memory).Capture(default).Result is { State: ConnectionState.ClubNotFound, Snapshot: null },
        "Sem treinador vinculado");
    memory = new Fixture { RejectRegionReads = true };
    try
    {
        new SquadReader(memory).Capture(default);
        throw new InvalidOperationException("Região parcial aceite");
    }
    catch (MemoryReadException)
    {
    }
}

static void CheckInvalidation()
{
    var memory = new Fixture();
    var reader = new SquadReader(memory);
    var (_, anchor) = reader.Capture(default);
    Require(anchor is not null && reader.IsCurrent(anchor, default), "Âncora inicial");
    memory.Pointer(Fixture.FirstList, 0);
    Require(!reader.IsCurrent(anchor!, default), "Alteração da lista sem trocar de vetor");
    var indirect = new Fixture();
    reader = new SquadReader(indirect);
    var (_, indirectAnchor) = reader.Capture(default);
    indirect.Pointer(0x1B000 + 8, 0x11000 + PlayerOffset);
    Require(indirectAnchor is not null && !reader.IsCurrent(indirectAnchor, default), "Mudança de ponteiro na entrada indireta");
    var fresh = new Fixture();
    reader = new SquadReader(fresh);
    var (_, freshAnchor) = reader.Capture(default);
    fresh.UInt32(Fixture.ManagedClub + PersonUid, 95);
    Require(freshAnchor is not null && !reader.IsCurrent(freshAnchor, default), "Mudança de clube/carreira");
}

static void CheckCancellation()
{
    using var token = new CancellationTokenSource();
    token.Cancel();
    try
    {
        new SquadReader(new Fixture()).Capture(token.Token);
        throw new InvalidOperationException("Cancelamento ignorado");
    }
    catch (OperationCanceledException)
    {
    }
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

internal sealed class Fixture : IReadMemory
{
    internal const ulong ManagedClub = 0x15000;
    internal const ulong FirstTeam = 0x16000;
    internal const ulong FirstList = 0x18000;
    private const ulong OtherClub = 0x15100;
    private const ulong OtherTeam = 0x16300;
    private const ulong Manager = 0x19440;
    private const ulong PlayerTable = 0x80100;
    private const ulong CoachTable = 0x80200;
    private const ulong ManagerTable = 0x80300;
    private const ulong RegionBase = 0x10000;
    private const int RegionLength = 0x20000;
    private readonly byte[] data = new byte[0x82000];
    private ulong nextName = 0x20000;

    public ulong ModuleBase => 0x80000;
    public ulong ModuleEnd => 0x82000;
    internal ulong ReserveBlock => 0x12000;
    internal ulong ReservePerson => ReserveBlock + PlayerCoachOffset;
    internal ulong FailOnceAt { get; set; }
    internal bool RejectRegionReads { get; init; }

    internal Fixture()
    {
        Vtable(PlayerTable, 0x80800, PlayerOffset);
        Vtable(CoachTable, 0x80840, PlayerCoachOffset);
        Vtable(ManagerTable, 0x80880, ManagerOffset);
        Person(Manager, ManagerTable, 100, FirstTeam, 0x1C000);

        Player(0x11000, PlayerOffset, PlayerTable, 1, FirstTeam, 0x1C100, "Jogador Um");
        Player(ReserveBlock, PlayerCoachOffset, CoachTable, 2, OtherTeam, 0x1C200, "Jogador Dois");
        Player(0x13000, PlayerOffset, PlayerTable, 3, FirstTeam, 0x1C300, "Jogador Três");
        Player(0x14000, PlayerOffset, PlayerTable, 4, FirstTeam, 0x1C400, "Jogador Quatro");

        UInt32(ManagedClub + PersonUid, 90);
        Name(ManagedClub + ClubName, "Atlético de Teste", nested: false);
        Vector(ManagedClub + ClubTeams, 0x17000, FirstTeam, 0x16100, 0x16200);
        UInt32(OtherClub + PersonUid, 91);
        Vector(OtherClub + ClubTeams, 0x17100, OtherTeam);
        Team(FirstTeam, ManagedClub, 0, FirstList, 0x11000 + PlayerOffset);
        Team(0x16100, ManagedClub, 3, 0x18100, 0x1B000);
        Pointer(0x1B000 + 8, ReservePerson);
        Team(0x16200, ManagedClub, 11, 0x18200, 0x13000 + PlayerOffset);
        Team(OtherTeam, OtherClub, 0, 0x18300, 0x14000 + PlayerOffset);
        Pointer(FirstTeam + TeamManager, Manager);
    }

    internal void AddSecondManager()
    {
        Person(0x1A440, ManagerTable, 101, OtherTeam, 0x1C500);
        Pointer(OtherTeam + TeamManager, 0x1A440);
    }

    public bool Read(ulong address, Span<byte> destination)
    {
        if (RejectRegionReads && address == RegionBase ||
            address > (ulong)data.Length || (ulong)destination.Length > (ulong)data.Length - address)
            return false;
        if (address == FailOnceAt)
        {
            FailOnceAt = 0;
            return false;
        }
        data.AsSpan((int)address, destination.Length).CopyTo(destination);
        return true;
    }

    public IEnumerable<(ulong Address, ulong Size)> Regions()
    {
        yield return (RegionBase, RegionLength);
    }

    internal void Pointer(ulong address, ulong value) =>
        BinaryPrimitives.WriteUInt64LittleEndian(data.AsSpan((int)address), value);

    internal void UInt32(ulong address, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan((int)address), value);

    private void Vtable(ulong table, ulong metadata, int offset)
    {
        Pointer(table - 8, metadata);
        UInt32(metadata + 4, (uint)offset);
    }

    private void Person(ulong address, ulong table, uint uid, ulong ownerTeam, ulong contract)
    {
        Pointer(address, table);
        UInt32(address + PersonUid, uid);
        Pointer(address + Contract, contract);
        Pointer(contract + ContractTeam, ownerTeam);
    }

    private void Player(ulong block, int offset, ulong table, uint uid, ulong ownerTeam, ulong contract, string name)
    {
        ulong person = block + (ulong)offset;
        Person(person, table, uid, ownerTeam, contract);
        Name(person + CommonName, name, nested: true);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan((int)block + Ca), 123);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan((int)block + Pa), 151);
        data[(int)block + Positions + 12] = 19;
        data[(int)block + Attributes + RightFoot] = 90;
        data[(int)block + Attributes + LeftFoot] = 35;
        data[(int)block + Attributes + 0x26] = 75;
        data[(int)block + Attributes] = 255;
        data[(int)person + PersonalityOffset + 4] = 14;
    }

    private void Name(ulong field, string name, bool nested)
    {
        Pointer(field, nextName);
        if (nested)
        {
            Pointer(nextName, nextName + 8);
            nextName += 8;
        }
        Encoding.UTF8.GetBytes(name).CopyTo(data, (int)nextName + 4);
        nextName += 0x100;
    }

    private void Team(ulong team, ulong club, byte type, ulong list, params ulong[] players)
    {
        Pointer(team + TeamClub, club);
        data[(int)(team + TeamType)] = type;
        Vector(team + TeamPlayers, list, players);
    }

    private void Vector(ulong address, ulong list, params ulong[] entries)
    {
        Pointer(address, list);
        Pointer(address + 8, list + (ulong)entries.Length * 8);
        for (int i = 0; i < entries.Length; i++)
            Pointer(list + (ulong)i * 8, entries[i]);
    }
}
