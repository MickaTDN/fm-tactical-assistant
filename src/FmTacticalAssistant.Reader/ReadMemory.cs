using System.Buffers.Binary;
using System.Text;

namespace FmTacticalAssistant.Reader;

internal interface IReadMemory
{
    ulong ModuleBase { get; }
    ulong ModuleEnd { get; }
    bool Read(ulong address, Span<byte> destination);
    IEnumerable<(ulong Address, ulong Size)> Regions();
}

// Pointer and FM string encoding adapted from FMSuperScout core/MemScan.cs (MIT).
internal sealed class ReadMemory(IReadMemory source)
{
    internal static bool IsAddress(ulong value) => value is >= 0x10000 and <= 0x7FFF_FFFF_FFFF;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    internal ulong? Pointer(ulong address)
    {
        Span<byte> value = stackalloc byte[8];
        if (!source.Read(address, value))
            return null;
        ulong pointer = BinaryPrimitives.ReadUInt64LittleEndian(value);
        return pointer == 0 || IsAddress(pointer) && (pointer & 7) == 0 ? pointer : null;
    }

    internal uint? UInt32(ulong address)
    {
        Span<byte> value = stackalloc byte[4];
        return source.Read(address, value) ? BinaryPrimitives.ReadUInt32LittleEndian(value) : null;
    }

    internal string? FmString(ulong address, bool nested)
    {
        ulong? pointer = Pointer(address);
        if (nested && pointer is > 0)
            pointer = Pointer(pointer.Value);
        if (pointer is null or 0)
            return null;

        Span<byte> buffer = stackalloc byte[128];
        if (!source.Read(pointer.Value + 4, buffer))
        {
            buffer = buffer[..32];
            if (!source.Read(pointer.Value + 4, buffer))
                return null;
        }

        int end = buffer.IndexOf((byte)0);
        if (end <= 0)
            return null;
        try
        {
            string value = StrictUtf8.GetString(buffer[..end]).Trim();
            return value.Length > 0 && !value.Any(char.IsControl) ? value : null;
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    internal PointerVector? Vector(ulong address, int limit)
    {
        Span<byte> header = stackalloc byte[16];
        if (!source.Read(address, header))
            return null;
        ulong begin = BinaryPrimitives.ReadUInt64LittleEndian(header);
        ulong end = BinaryPrimitives.ReadUInt64LittleEndian(header[8..]);
        if (begin == 0 && end == 0)
            return new(0, []);
        if (!IsAddress(begin) || !IsAddress(end) || (begin & 7) != 0 ||
            end < begin || (end - begin) % 8 != 0 || (end - begin) / 8 > (ulong)limit)
            return null;

        int length = (int)(end - begin);
        Span<byte> values = stackalloc byte[length];
        if (length > 0 && !source.Read(begin, values))
            return null;
        var entries = new ulong[length / 8];
        for (int i = 0; i < entries.Length; i++)
        {
            ulong pointer = BinaryPrimitives.ReadUInt64LittleEndian(values[(i * 8)..]);
            if (pointer != 0 && (!IsAddress(pointer) || (pointer & 7) != 0))
                return null;
            entries[i] = pointer;
        }
        return new(begin, entries);
    }
}

internal sealed record PointerVector(ulong Start, ulong[] Entries)
{
    internal bool Matches(PointerVector? other) =>
        other is not null && Start == other.Start && Entries.AsSpan().SequenceEqual(other.Entries);
}
