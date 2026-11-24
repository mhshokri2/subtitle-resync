using SubtitleResync.Core;

namespace SubtitleResync.Tests;

public sealed class SrtParserTests
{
    [Fact]
    public void Parse_ReadsEntryWithTimestampAndText()
    {
        const string content = "1\n00:00:01,250 --> 00:00:03,500\nHello world";

        var entries = SrtParser.Parse(content);

        var entry = Assert.Single(entries);
        Assert.Equal(1, entry.Index);
        Assert.Equal(TimeSpan.FromMilliseconds(1250), entry.Start);
        Assert.Equal(TimeSpan.FromMilliseconds(3500), entry.End);
        Assert.Equal("Hello world", entry.Text);
    }

    [Fact]
    public void Parse_PreservesMultiLineTextAndCrLfSeparators()
    {
        const string content = "1\r\n00:00:01,000 --> 00:00:02,000\r\nFirst line\r\nSecond line\r\n\r\n2\r\n00:00:03,000 --> 00:00:04,000\r\nNext";

        var entries = SrtParser.Parse(content);

        Assert.Equal(2, entries.Count);
        Assert.Equal("First line\nSecond line", entries[0].Text);
        Assert.Equal("Next", entries[1].Text);
    }

    [Fact]
    public void Writer_ProducesCanonicalSrtThatCanBeParsedAgain()
    {
        var entries = new[]
        {
            new SubtitleEntry(1, TimeSpan.FromMilliseconds(1250), TimeSpan.FromMilliseconds(3500), "Hello\nworld"),
            new SubtitleEntry(2, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(7), "Later")
        };

        var output = SrtWriter.Write(entries);

        Assert.Equal("1\r\n00:00:01,250 --> 00:00:03,500\r\nHello\r\nworld\r\n\r\n2\r\n00:00:05,000 --> 00:00:07,000\r\nLater\r\n", output);
        Assert.Equal(entries, SrtParser.Parse(output));
    }

    [Theory]
    [InlineData("not-a-number\n00:00:01,000 --> 00:00:02,000\nText")]
    [InlineData("1\nnot-a-timestamp\nText")]
    [InlineData("1\n00:00:02,000 --> 00:00:01,000\nText")]
    [InlineData("1\n00:00:01,000 --> 00:00:02,000")]
    public void Parse_RejectsMalformedBlock(string content)
    {
        var exception = Assert.Throws<SrtFormatException>(() => SrtParser.Parse(content));

        Assert.Equal(1, exception.BlockNumber);
    }

    [Fact]
    public void Parse_ReportsTheMalformedBlockNumber()
    {
        const string content = "1\n00:00:01,000 --> 00:00:02,000\nValid\n\ninvalid\n00:00:03,000 --> 00:00:04,000\nBroken";

        var exception = Assert.Throws<SrtFormatException>(() => SrtParser.Parse(content));

        Assert.Equal(2, exception.BlockNumber);
    }
}
