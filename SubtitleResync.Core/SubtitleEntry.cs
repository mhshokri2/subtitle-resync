namespace SubtitleResync.Core;

/// <summary>
/// A single SRT subtitle entry.
/// </summary>
public sealed record SubtitleEntry
{
    public SubtitleEntry(int index, TimeSpan start, TimeSpan end, string text)
    {
        if (index <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index), "Subtitle index must be positive.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        if (end < start)
        {
            throw new ArgumentException("Subtitle end time cannot be before its start time.", nameof(end));
        }

        Index = index;
        Start = start;
        End = end;
        Text = text;
    }

    public int Index { get; }

    public TimeSpan Start { get; }

    public TimeSpan End { get; }

    public string Text { get; }
}
