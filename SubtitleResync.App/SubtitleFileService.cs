using System.Text;
using System.IO;
using SubtitleResync.Core;

namespace SubtitleResync.App;

public sealed class SubtitleFileService
{
    static SubtitleFileService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public string LastDetectedEncoding { get; private set; } = "UTF-8";

    public IReadOnlyList<SubtitleEntry> Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var bytes = File.ReadAllBytes(path);
        var (content, encoding) = Decode(bytes);
        LastDetectedEncoding = encoding;
        return SrtParser.Parse(content);
    }

    public void Write(string path, IEnumerable<SubtitleEntry> entries, string? originalPath = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(entries);

        var content = SrtWriter.Write(entries);
        CreateBackups(path, originalPath);
        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static (string Content, string Encoding) Decode(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith(Encoding.UTF8.GetPreamble()))
        {
            return (Encoding.UTF8.GetString(bytes, Encoding.UTF8.GetPreamble().Length, bytes.Length - Encoding.UTF8.GetPreamble().Length), "UTF-8");
        }

        try
        {
            var strictUtf8 = new UTF8Encoding(false, true);
            return (strictUtf8.GetString(bytes), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            return (Encoding.GetEncoding(1256).GetString(bytes), "Windows-1256");
        }
    }

    private static void CreateBackups(string targetPath, string? originalPath)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.GetFullPath(targetPath) };
        if (!string.IsNullOrWhiteSpace(originalPath))
        {
            paths.Add(Path.GetFullPath(originalPath));
        }

        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                File.Copy(path, path + ".bak", overwrite: true);
            }
        }
    }
}
