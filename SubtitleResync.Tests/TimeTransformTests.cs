using SubtitleResync.Core;

namespace SubtitleResync.Tests;

public sealed class TimeTransformTests
{
    [Theory]
    [InlineData(500)]
    [InlineData(-500)]
    public void ApplyShift_ShiftsEveryEntryBoundary(int shiftMilliseconds)
    {
        var entries = Entries(new SubtitleEntry(1, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), "Line"));

        var result = TimeTransform.ApplyShift(entries, TimeSpan.FromMilliseconds(shiftMilliseconds));

        var entry = Assert.Single(result);
        Assert.Equal(TimeSpan.FromMilliseconds(2000 + shiftMilliseconds), entry.Start);
        Assert.Equal(TimeSpan.FromMilliseconds(4000 + shiftMilliseconds), entry.End);
    }

    [Fact]
    public void ApplyTwoPointMapping_UsesTheSpecifiedSlopeAndIntercept()
    {
        var entries = Entries(
            new SubtitleEntry(1, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(6), "Before"),
            new SubtitleEntry(2, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(16), "Inside"),
            new SubtitleEntry(3, TimeSpan.FromSeconds(25), TimeSpan.FromSeconds(26), "After"));

        var result = TimeTransform.ApplyTwoPointMapping(
            entries,
            new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20)),
            new(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(40)));

        Assert.Equal(TimeSpan.FromSeconds(10), result[0].Start);
        Assert.Equal(TimeSpan.FromSeconds(30), result[1].Start);
        Assert.Equal(TimeSpan.FromSeconds(50), result[2].Start);
    }

    [Fact]
    public void ApplyPiecewiseLinearMapping_SortsPointsAndUsesEachInterval()
    {
        var entries = Entries(
            new SubtitleEntry(1, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(6), "Before"),
            new SubtitleEntry(2, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(16), "First interval"),
            new SubtitleEntry(3, TimeSpan.FromSeconds(25), TimeSpan.FromSeconds(26), "Second interval"),
            new SubtitleEntry(4, TimeSpan.FromSeconds(35), TimeSpan.FromSeconds(36), "After"));

        var result = TimeTransform.ApplyPiecewiseLinearMapping(entries, new[]
        {
            new TimeReferencePoint(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(60)),
            new TimeReferencePoint(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20)),
            new TimeReferencePoint(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(30))
        });

        Assert.Equal(TimeSpan.FromSeconds(15), result[0].Start);
        Assert.Equal(TimeSpan.FromSeconds(25), result[1].Start);
        Assert.Equal(TimeSpan.FromSeconds(45), result[2].Start);
        Assert.Equal(TimeSpan.FromSeconds(75), result[3].Start);
    }

    [Fact]
    public void ApplyPiecewiseLinearMapping_RejectsDuplicateSourcePoints()
    {
        var entries = Entries(new SubtitleEntry(1, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), "Line"));
        var points = new[]
        {
            new TimeReferencePoint(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)),
            new TimeReferencePoint(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3))
        };

        Assert.Throws<ArgumentException>(() => TimeTransform.ApplyPiecewiseLinearMapping(entries, points));
    }

    [Fact]
    public void ApplyPiecewiseLinearMapping_AllowsNegativeResults()
    {
        var entries = Entries(new SubtitleEntry(1, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), "Line"));

        var result = TimeTransform.ApplyTwoPointMapping(
            entries,
            new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(-10)),
            new(TimeSpan.FromSeconds(20), TimeSpan.Zero));

        var entry = Assert.Single(result);
        Assert.Equal(TimeSpan.FromSeconds(-18), entry.Start);
        Assert.Equal(TimeSpan.FromSeconds(-16), entry.End);
    }

    [Fact]
    public void ApplyPiecewiseLinearMapping_RequiresAtLeastTwoPoints()
    {
        var entries = Entries(new SubtitleEntry(1, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), "Line"));

        Assert.Throws<ArgumentException>(() => TimeTransform.ApplyPiecewiseLinearMapping(entries, Array.Empty<TimeReferencePoint>()));
    }

    private static IReadOnlyList<SubtitleEntry> Entries(params SubtitleEntry[] entries) => entries;
}
