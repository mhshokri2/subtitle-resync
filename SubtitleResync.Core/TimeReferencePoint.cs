namespace SubtitleResync.Core;

/// <summary>
/// Maps a subtitle's source time to the corresponding target time.
/// </summary>
public readonly record struct TimeReferencePoint(TimeSpan SourceTime, TimeSpan TargetTime);
