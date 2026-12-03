using System.Buffers.Binary;
using System.Text.RegularExpressions;

namespace FmTacticalAssistant.Reader;

internal static partial class BuildIdentity
{
    internal const string AppId = "4530370";
    internal const string SteamBuild = "26797085";
    internal const string ProductVersion = "27.1.1+2511875";

    // Publicly reported PE identity for Steam 26797085, documented in the technical analysis.
    internal const uint PeTimestamp = 0x6AFF57A2;
    internal const uint ImageSize = 0x1849A000;

    internal static bool MatchesSteam(string manifest, string installDirectory) =>
        Field(manifest, "appid") == AppId &&
        Field(manifest, "buildid") == SteamBuild &&
        string.Equals(Field(manifest, "installdir"), installDirectory, StringComparison.OrdinalIgnoreCase);

    internal static bool MatchesImage(string? productVersion, int mappedSize, ReadOnlySpan<byte> header)
    {
        if (productVersion != ProductVersion || mappedSize != ImageSize ||
            header.Length < 64 || BinaryPrimitives.ReadUInt16LittleEndian(header) != 0x5A4D)
            return false;

        int peOffset = BinaryPrimitives.ReadInt32LittleEndian(header[60..]);
        if (peOffset < 64 || peOffset > header.Length - 84)
            return false;

        var pe = header[peOffset..];
        return BinaryPrimitives.ReadUInt32LittleEndian(pe) == 0x00004550 &&
            BinaryPrimitives.ReadUInt16LittleEndian(pe[4..]) == 0x8664 &&
            BinaryPrimitives.ReadUInt32LittleEndian(pe[8..]) == PeTimestamp &&
            BinaryPrimitives.ReadUInt16LittleEndian(pe[20..]) >= 60 &&
            BinaryPrimitives.ReadUInt16LittleEndian(pe[24..]) == 0x20B &&
            BinaryPrimitives.ReadUInt32LittleEndian(pe[80..]) == ImageSize;
    }

    private static string? Field(string manifest, string key)
    {
        var values = ManifestField().Matches(manifest).Where(match =>
            string.Equals(match.Groups["key"].Value, key, StringComparison.OrdinalIgnoreCase)).ToArray();
        return values.Length == 1 ? values[0].Groups["value"].Value : null;
    }

    [GeneratedRegex("""^[\t ]*"(?<key>[^"\r\n]+)"[\t ]*"(?<value>[^"\r\n]*)"[\t ]*\r?$""", RegexOptions.Multiline)]
    private static partial Regex ManifestField();
}
