namespace Archive.Domain;

public interface IArchive
{
    string Read();
    void Write(string text);
}

public sealed class Reader
{
    public string ReadFrom(IArchive archive) => archive.Read();
}

public sealed class Writer
{
    public void WriteTo(IArchive archive, string text) => archive.Write(text);
}

public sealed class TransferCounts
{
    private int reads;
    private int writes;

    public int RecordRead() => ++reads;
    public int RecordWrite() => ++writes;
}

public enum Format { Text, Markdown }

public static class FormatLabels
{
    public static string Extension(Format format) => format switch
    {
        Format.Text => ".txt",
        Format.Markdown => ".md",
        _ => throw new System.ArgumentOutOfRangeException(nameof(format))
    };

    public static string MediaType(Format format) => format switch
    {
        Format.Text => "text/plain",
        Format.Markdown => "text/markdown",
        _ => throw new System.ArgumentOutOfRangeException(nameof(format))
    };
}
