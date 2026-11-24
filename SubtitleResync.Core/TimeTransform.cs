namespace SubtitleResync.Core;

public static class TimeTransform
{
    public static IReadOnlyList<SubtitleEntry> ApplyShift(IEnumerable<SubtitleEntry> entries, TimeSpan shift)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return entries
            .Select(entry => TransformEntry(entry, time => time + shift))
            .ToArray();
    }

    public static IReadOnlyList<SubtitleEntry> ApplyTwoPointMapping(
        IEnumerable<SubtitleEntry> entries,
        TimeReferencePoint firstPoint,
        TimeReferencePoint secondPoint)
    {
        return ApplyPiecewiseLinearMapping(entries, [firstPoint, secondPoint]);
    }

    public static IReadOnlyList<SubtitleEntry> ApplyPiecewiseLinearMapping(
        IEnumerable<SubtitleEntry> entries,
        IEnumerable<TimeReferencePoint> referencePoints)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(referencePoints);

        var points = referencePoints
            .OrderBy(point => point.SourceTime)
            .ToArray();

        if (points.Length < 2)
        {
            throw new ArgumentException("At least two reference points are required.", nameof(referencePoints));
        }

        for (var index = 1; index < points.Length; index++)
        {
            if (points[index].SourceTime == points[index - 1].SourceTime)
            {
                throw new ArgumentException("Reference points cannot have duplicate source times.", nameof(referencePoints));
            }
        }

        return entries
            .Select(entry => TransformEntry(entry, time => MapTime(time, points)))
            .ToArray();
    }

    private static SubtitleEntry TransformEntry(SubtitleEntry entry, Func<TimeSpan, TimeSpan> transform)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new SubtitleEntry(entry.Index, transform(entry.Start), transform(entry.End), entry.Text);
    }

    private static TimeSpan MapTime(TimeSpan sourceTime, IReadOnlyList<TimeReferencePoint> points)
    {
        var intervalIndex = FindInterval(sourceTime, points);
        var first = points[intervalIndex];
        var second = points[intervalIndex + 1];

        var sourceMilliseconds = sourceTime.TotalMilliseconds;
        var firstSourceMilliseconds = first.SourceTime.TotalMilliseconds;
        var firstTargetMilliseconds = first.TargetTime.TotalMilliseconds;
        var ratio = (second.TargetTime - first.TargetTime).TotalMilliseconds /
                    (second.SourceTime - first.SourceTime).TotalMilliseconds;
        var intercept = firstTargetMilliseconds - ratio * firstSourceMilliseconds;

        return TimeSpan.FromMilliseconds(ratio * sourceMilliseconds + intercept);
    }

    private static int FindInterval(TimeSpan sourceTime, IReadOnlyList<TimeReferencePoint> points)
    {
        if (sourceTime <= points[0].SourceTime)
        {
            return 0;
        }

        if (sourceTime >= points[^1].SourceTime)
        {
            return points.Count - 2;
        }

        var intervalIndex = 0;
        while (sourceTime > points[intervalIndex + 1].SourceTime)
        {
            intervalIndex++;
        }

        return intervalIndex;
    }
}
