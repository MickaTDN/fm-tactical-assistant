using System.Buffers;
using System.Buffers.Binary;
using static FmTacticalAssistant.Reader.Fm27Fields;

namespace FmTacticalAssistant.Reader;

internal readonly record struct PersonAddress(ulong Person, int Offset)
{
    internal ulong Block => Person - (ulong)Offset;
}

// Region walk and MSVC RTTI offset recognition adapted from FMSuperScout
// core/Dumper.cs and core/MemScan.Win.cs (MIT).
internal static class CandidateScanner
{
    private const int ChunkSize = 4 * 1024 * 1024;
    private const int MaxVtables = 262_144;
    private const int MaxPeople = 2_000_000;
    private const ulong MaxScanBytes = 64UL * 1024 * 1024 * 1024;

    internal static List<PersonAddress> Scan(IReadMemory source, CancellationToken cancellationToken)
    {
        var memory = new ReadMemory(source);
        var offsets = new Dictionary<ulong, int>();
        var candidates = new List<PersonAddress>();
        byte[] buffer = ArrayPool<byte>.Shared.Rent(ChunkSize);
        ulong scanned = 0;
        try
        {
            foreach (var (address, size) in source.Regions())
            {
                if (size > MaxScanBytes - scanned || (address & 7) != 0 || (size & 7) != 0)
                    throw new MemoryReadException();
                scanned += size;
                for (ulong index = 0; index < size;)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    int length = (int)Math.Min((ulong)ChunkSize, size - index);
                    ulong start = address + index;
                    if (!source.Read(start, buffer.AsSpan(0, length)))
                    {
                        length = Math.Min(64 * 1024, length);
                        if (!source.Read(start, buffer.AsSpan(0, length)))
                            throw new MemoryReadException();
                    }

                    for (int i = 0; i < length; i += 8)
                    {
                        ulong vtable = BinaryPrimitives.ReadUInt64LittleEndian(buffer.AsSpan(i, 8));
                        if (vtable < source.ModuleBase + 8 || vtable >= source.ModuleEnd || (vtable & 7) != 0)
                            continue;
                        if (!offsets.TryGetValue(vtable, out int offset))
                        {
                            if (offsets.Count >= MaxVtables)
                                throw new MemoryReadException();
                            ulong? meta = memory.Pointer(vtable - 8);
                            offset = meta >= source.ModuleBase && meta <= source.ModuleEnd - 8
                                ? (int)(memory.UInt32(meta.Value + 4) ?? 0)
                                : 0;
                            offsets.Add(vtable, offset);
                        }

                        ulong person = start + (ulong)i;
                        if (offset is PlayerOffset or PlayerCoachOffset or ManagerOffset &&
                            person >= 0x10000 + (ulong)offset)
                        {
                            if (candidates.Count >= MaxPeople)
                                throw new MemoryReadException();
                            candidates.Add(new(person, offset));
                        }
                    }
                    index += (ulong)length;
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
        return candidates;
    }
}
