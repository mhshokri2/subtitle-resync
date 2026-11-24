using System.Globalization;
using System.Text;

namespace SubtitleResync.Core;

public static class SrtWriter
{
    public static string Write(IEnumerable<SubtitleEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var builder = new StringBuilder();
        var first = true;
        foreach (var entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);

            if (!first)
            {
                builder.AppendLine();
            }

            builder.Append(entry.Index.ToString(CultureInfo.InvariantCulture)).AppendLine();
            builder.Append(FormatTimestamp(entry.Start)).Append(" --> ").AppendLine(FormatTimestamp(entry.End));
            builder.Append(entry.Text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n"));
            builder.AppendLine();
            first = false;
        }

        return builder.ToString();
    }

    private static string FormatTimestamp(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            throw new FormatException("SRT timestamps cannot be negative.");
        }

        return $"{(int)value.TotalHours:00}:{value.Minutes:00}:{value.Seconds:00},{value.Milliseconds:000}";
    }
}
