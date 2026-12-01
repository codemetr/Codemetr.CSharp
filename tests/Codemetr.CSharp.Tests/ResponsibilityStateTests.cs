using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed class ResponsibilityStateTests
{
    [Theory]
    [InlineData("int P { get; set; }", "this.P", "observed")]
    [InlineData("int P { get; init; }", "other.P", "review")]
    [InlineData("int P { get; }", "nameof(P).Length", "review")]
    [InlineData("int P => 1;", "P", "unavailable")]
    [InlineData("abstract int P { get; }", "P", "unavailable")]
    [InlineData("static int P { get; set; }", "P", "unavailable")]
    public async Task OnlyCurrentInstanceStoredPropertiesConnectMethods(string member, string second, string status)
    {
        using var root = new TempDirectory();
        root.Write("Subject.cs", $"abstract class Subject {{ protected {member} int A() => P; int B(Subject other) => {second}; }}");
        var run = await SolidCli.Run(root, "analyze", "--solid-principle", "S");
        Assert.Equal(0, run.Exit);
        using var document = JsonDocument.Parse(run.Output);
        var report = document.RootElement;
        var row = Assert.Single(report.GetProperty("solid").GetProperty("s").EnumerateArray());
        Assert.Equal(status, row.GetProperty("status").GetString());
        var ordinary = Assert.Single(report.GetProperty("cohesion").EnumerateArray());
        Assert.False(ordinary.GetProperty("applicable").GetBoolean());
        Assert.Equal(0, ordinary.GetProperty("instanceFieldCount").GetInt32());
    }

    [Fact]
    public async Task AutoPropertyCanConnectDelegatingPartialMethodsOnlyFromMeasurableParts()
    {
        using var root = new TempDirectory();
        root.Write("Consumer.cs", "partial class A { void One() => Port.Clear(); void Two() => this.Port.Clear(); }");
        root.Write("State.cs", "partial class A { System.Collections.Generic.List<int> Port { get; } = new(); }");
        var rows = await SolidCli.Section(root, "S", "Consumer.cs");
        Assert.Equal("observed", rows[0].GetProperty("status").GetString());
        root.Write("codemetr.json", """{ "exclude": ["State.cs"] }""");
        rows = await SolidCli.Section(root, "S", "Consumer.cs");
        Assert.Equal("unavailable", rows[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task DuplicateTypeNamesRetainEachDeclarationsEvidenceLocation()
    {
        using var root = new TempDirectory();
        root.Write("One.cs", "class Duplicate { int x; int A() => x; int B() => x; }");
        root.Write("Two.cs", "class Duplicate { int y; int C() => y; int D() => y; }");
        var rows = await SolidCli.Section(root, "S");
        Assert.Equal(["One.cs", "Two.cs"], rows.EnumerateArray()
            .Select(row => row.GetProperty("evidence")[0].GetProperty("file").GetString()));
    }
}
