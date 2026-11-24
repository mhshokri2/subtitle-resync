using System.Globalization;

namespace SubtitleResync.App;

internal static class TimeText
{
    private const string Format = @"hh\:mm\:ss\.fff";

    public static string FormatTime(TimeSpan value)
    {
        var sign = value < TimeSpan.Zero ? "-" : string.Empty;
        return sign + value.Duration().ToString(Format, CultureInfo.InvariantCulture);
    }

    public static bool TryParse(string value, out TimeSpan time)
    {
        return TimeSpan.TryParseExact(value.Trim(), Format, CultureInfo.InvariantCulture, out time) ||
               TimeSpan.TryParse(value.Trim(), CultureInfo.InvariantCulture, out time);
    }
}
