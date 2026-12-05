namespace Archive.Storage;

public sealed class ReadOnlyArchive(string text) : Domain.IArchive
{
    public string Read() => text;
    public void Write(string text) => throw new System.NotSupportedException();
}
