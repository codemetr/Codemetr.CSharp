namespace Codemetr.CSharp.Tests;

public sealed class InterfaceUsageTests
{
    [Fact]
    public async Task SelectionShowsPeerClientAndUnusedMembers()
    {
        using var dir = new TempDirectory();
        dir.Write("Contract.cs", "interface IStore<T> { T Get(); void Put(T t); int Size { get; } } interface IEmpty { int X(); }");
        dir.Write("Reader.cs", "class Reader { int Read(IStore<int> s) => s.Get(); }");
        dir.Write("Writer.cs", "class Writer { void Write(IStore<int> s) => s?.Put(7); }");
        dir.Write("Probe.g.cs", "class Probe { int F(IStore<int> s) => s.Size; }");
        var matrix = Assert.Single((await SolidCli.Section(dir, "I", "Reader.cs")).EnumerateArray());
        Assert.Equal("review", matrix.GetProperty("status").GetString());
        var members = matrix.GetProperty("interfaceMembers").EnumerateArray().Select(s => s.GetString()!).ToArray();
        Assert.Equal(["IStore<T>.Get()", "IStore<T>.Put(T)", "IStore<T>.Size"], members);
        var clients = matrix.GetProperty("consumers").EnumerateArray().ToArray();
        Assert.Equal(["Reader","Writer"], clients.Select(client => client.GetProperty("type").GetString()));
        Assert.Equal(["IStore<T>.Get()","IStore<T>.Put(T)"], clients.Select(client => client.GetProperty("members")[0].GetString()));
        var empty = Assert.Single((await SolidCli.Section(dir, "I", "--type", "IEmpty")).EnumerateArray());
        Assert.Equal("unavailable", empty.GetProperty("status").GetString());
    }
}
