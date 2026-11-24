namespace SubtitleResync.Core;

public sealed class SrtFormatException : FormatException
{
    public SrtFormatException(int blockNumber, string message)
        : base($"Malformed SRT block {blockNumber}: {message}")
    {
        BlockNumber = blockNumber;
    }

    public int BlockNumber { get; }
}
