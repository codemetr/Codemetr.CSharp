namespace Archive.Domain;

public sealed class Preview
{
    public string ReadTitle() => new Storage.ReadOnlyArchive("Preview").Read();
}
