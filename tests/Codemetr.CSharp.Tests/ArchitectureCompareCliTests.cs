using System.Text.Json;
using Codemetr.CSharp.Tool;

namespace Codemetr.CSharp.Tests;

public sealed class ArchitectureCompareCliTests
{
    const string Before = """
        namespace Shop.Ui { class Screen { Shop.Data.Store Get() => new(); } }
        namespace Shop.Data { class Store { Shop.Ui.Screen Get() => new(); } }
        """;

    const string Expanded = """
        namespace Shop.Ui {
            class Screen { Shop.Data.Store Get() => new(); Shop.Data.Cache New() => new(); }
        }
        namespace Shop.Data {
            class Store { Shop.Ui.Screen Get() => new(); }
            class Cache { Shop.Ui.Screen Get() => new(); }
        }
        """;

    [Fact]
    public async Task DetectsGroupGrowthAndTypeEdgesAcrossAnExistingLayerRelationship()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        before.Write("Shop.cs", Before);
        after.Write("Shop.cs", Expanded);

        var result = await Compare(before, after, "--layer", "UI=Shop.Ui", "--layer", "Data=Shop.Data");
        Assert.Equal(0, result.Exit);
        using var json = JsonDocument.Parse(result.Output);
        var root = json.RootElement;
        var group = Assert.Single(root.GetProperty("typeCycles").EnumerateArray());
        Assert.Equal("grown", group.GetProperty("change").GetString());
        Assert.Equal("Shop.Data.Cache", Assert.Single(group.GetProperty("addedMembers").EnumerateArray()).GetString());
        Assert.Equal(2, Assert.Single(group.GetProperty("previousGroups").EnumerateArray()).GetArrayLength());
        var edges = root.GetProperty("layerEdges").EnumerateArray().ToArray();
        Assert.Equal(2, edges.Length);
        Assert.All(edges, row => Assert.False(row.GetProperty("newRelationship").GetBoolean()));
        Assert.Contains(edges, row => row.GetProperty("fromLayer").GetString() == "UI" &&
            row.GetProperty("toType").GetString() == "Shop.Data.Cache");
        Assert.Equal(result, await Compare(before, after, "--layer", "UI=Shop.Ui", "--layer", "Data=Shop.Data"));
    }

    [Fact]
    public async Task RequiresComparableSettingsAndAcceptsAnExplicitSharedConfig()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        before.Write("Shop.cs", Before);
        after.Write("Shop.cs", Expanded);
        before.Write("codemetr.json", """{"exclude":["obj/**"]}""");
        var result = await Compare(before, after);
        Assert.Equal(2, result.Exit);
        Assert.Contains("not comparable", result.Error);
        Assert.Empty(result.Output);

        result = await Compare(before, after, "--config", Path.Combine(before.Path, "codemetr.json"), "--format", "text");
        Assert.Equal(0, result.Exit);
        Assert.Contains("grown 2 -> 3", result.Output);
        Assert.Contains("Shop.Data.Cache", result.Output);
        Assert.Contains("Duplicated code lines", result.Output);
    }

    [Fact]
    public async Task AParseFailurePreventsAComparison()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        before.Write("Shop.cs", Before);
        after.Write("Broken.cs", "class Broken { ");

        var result = await Compare(before, after);
        Assert.Equal(2, result.Exit);
        Assert.Contains("Broken.cs", result.Error);
        Assert.Empty(result.Output);
    }

    static async Task<(int Exit, string Output, string Error)> Compare(TempDirectory before, TempDirectory after, params string[] options)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(["compare", "--before", before.Path, "--after", after.Path, ..options],
            TextReader.Null, output, error);
        return (exit, output.ToString(), error.ToString());
    }
}
