using System.Buffers.Binary;
using System.Collections.Immutable;
using FmTacticalAssistant.Core;
using static FmTacticalAssistant.Reader.Fm27Fields;

namespace FmTacticalAssistant.Reader;

// Player fields and name decoding adapted from FMSuperScout core/Dumper.cs (MIT).
internal sealed class PlayerDecoder(IReadMemory source, ReadMemory memory)
{
    internal Player? Decode(PersonAddress person, SquadTeam team, LoanStatus loan)
    {
        uint? uid = memory.UInt32(person.Person + PersonUid);
        if (uid is null or 0 or uint.MaxValue)
            return null;

        string? name = memory.FmString(person.Person + CommonName, nested: true);
        name ??= string.Join(" ", new[]
        {
            memory.FmString(person.Person + FirstName, nested: true),
            memory.FmString(person.Person + LastName, nested: true)
        }.OfType<string>());
        if (name.Length == 0)
            return null;

        Span<byte> data = stackalloc byte[Pa + 2 - Positions];
        bool read = source.Read(person.Block + Positions, data);
        var positions = ImmutableDictionary.CreateBuilder<string, int?>();
        for (int i = 0; i < PositionKeys.Length; i++)
            positions.Add(PositionKeys[i], read && data[i] <= 20 ? data[i] : null);

        var attributes = ImmutableArray.CreateBuilder<PlayerAttribute>(PlayerAttributes.Length + Personality.Length);
        foreach (var (key, offset, group) in PlayerAttributes)
            attributes.Add(new(key, group, read ? Scaled(data[Attributes - Positions + offset]) : null));

        Span<byte> personality = stackalloc byte[Personality.Length];
        bool personalityRead = source.Read(person.Person + PersonalityOffset, personality);
        for (int i = 0; i < Personality.Length; i++)
            attributes.Add(new(Personality[i], AttributeGroup.Hidden,
                personalityRead && personality[i] is >= 1 and <= 20 ? personality[i] : null));

        return new(uid.Value, name, null, team, loan,
            read ? Ability(BinaryPrimitives.ReadUInt16LittleEndian(data[(Ca - Positions)..])) : null,
            read ? Ability(BinaryPrimitives.ReadUInt16LittleEndian(data[(Pa - Positions)..])) : null,
            attributes.MoveToImmutable(), positions.ToImmutable(),
            read ? Scaled(data[Attributes - Positions + LeftFoot]) : null,
            read ? Scaled(data[Attributes - Positions + RightFoot]) : null, null, Availability.Unknown);
    }

    private static int? Scaled(byte raw)
    {
        int value = (raw + 2) / 5;
        return raw <= 100 && value is >= 1 and <= 20 ? value : null;
    }

    private static int? Ability(ushort value) => value is >= 1 and <= 200 ? value : null;
}
