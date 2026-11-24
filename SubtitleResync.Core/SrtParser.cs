using System.Globalization;
using System.Text.RegularExpressions;

namespace SubtitleResync.Core;

public static partial class SrtParser
{
    public static IReadOnlyList<SubtitleEntry> Parse(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var normalized = content.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n');
        var trimmed = normalized.Trim('\n', ' ', '\t');
        if (trimmed.Length == 0)
        {
            return Array.Empty<SubtitleEntry>();
        }

        var blocks = Regex.Split(trimmed, @"\n[ \t]*\n+");
        var entries = new List<SubtitleEntry>(blocks.Length);

        for (var blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
        {
            entries.Add(ParseBlock(blocks[blockIndex], blockIndex + 1));
        }

        return entries;
    }

    private static SubtitleEntry ParseBlock(string block, int blockNumber)
    {
        var lines = block.Split('\n');
        var firstLine = lines[0].Trim();
        if (!int.TryParse(firstLine, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index <= 0)
        {
            throw new SrtFormatException(blockNumber, "the first line must be a positive integer index.");
        }

        if (lines.Length < 3)
        {
            throw new SrtFormatException(blockNumber, "a timestamp line and subtitle text are required.");
        }

        var timestampMatch = TimestampLineRegex().Match(lines[1].Trim());
        if (!timestampMatch.Success)
        {
            throw new SrtFormatException(blockNumber, "the timestamp line must use 'HH:mm:ss,fff --> HH:mm:ss,fff'.");
        }

        if (!TryParseTimestamp(timestampMatch.Groups[1].Value, out var start) ||
            !TryParseTimestamp(timestampMatch.Groups[2].Value, out var end))
        {
            throw new SrtFormatException(blockNumber, "the timestamp contains an invalid time value.");
        }

        if (end < start)
        {
            throw new SrtFormatException(blockNumber, "the end time cannot be before the start time.");
        }

        var text = string.Join('\n', lines[2..]).TrimEnd();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new SrtFormatException(blockNumber, "subtitle text cannot be empty.");
        }

        return new SubtitleEntry(index, start, end, text);
    }

    private static bool TryParseTimestamp(string value, out TimeSpan timestamp)
    {
        timestamp = default;
        var parts = value.Split([':', ',']);
        if (parts.Length != 4 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var hours) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ||
            !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds) ||
            hours < 0 || minutes is < 0 or > 59 || seconds is < 0 or > 59 || milliseconds is < 0 or > 999)
        {
            return false;
        }

        try
        {
            timestamp = new TimeSpan(0, hours, minutes, seconds, milliseconds);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    [GeneratedRegex(@"^(\d{2,}:[0-5]\d:[0-5]\d,\d{3})\s+-->\s+(\d{2,}:[0-5]\d:[0-5]\d,\d{3})$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TimestampLineRegex();
}
