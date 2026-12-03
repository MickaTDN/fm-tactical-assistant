using System.Collections.Immutable;

namespace FmTacticalAssistant.Core;

public sealed class SyntheticSquadSource : ISquadSource
{
    public CaptureResult Capture(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var positions = ImmutableDictionary<string, int?>.Empty;
        return new(ConnectionState.Synthetic, new(1, "Atlético de Exemplo", DateTimeOffset.UtcNow, true,
        [
            new(1, "João Exemplo", 25, SquadTeam.FirstTeam, LoanStatus.None, 121, 130,
                [new("Handling", AttributeGroup.Goalkeeping, 15), new("Decisions", AttributeGroup.Mental, 12)],
                positions.Add("GK", 20), 8, 17, null, Availability.Available),
            new(2, "Leonor Modelo", 22, SquadTeam.Reserves, LoanStatus.In, 99, 125,
                [new("Passing", AttributeGroup.Technical, 13), new("Stamina", AttributeGroup.Physical, 14)],
                positions.Add("MC", 18), 16, 11, ["Exemplo de característica"], Availability.Unknown),
            new(3, "Rui Demonstração", 17, SquadTeam.Youth, LoanStatus.Out, null, null,
                [new("Consistency", AttributeGroup.Hidden, null)],
                positions.Add("ST", 18), null, 16, null, Availability.Unknown)
        ]));
    }

    public ConnectionState CheckCurrent(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ConnectionState.Synthetic;
    }
}
