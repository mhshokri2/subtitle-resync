namespace SubtitleResync.App;

public sealed record TransformModeOption(TransformMode Value, string Label)
{
    public override string ToString() => Label;
}
