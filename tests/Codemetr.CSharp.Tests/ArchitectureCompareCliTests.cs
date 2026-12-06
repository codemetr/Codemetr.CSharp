using System.Text.Json;
using Codemetr.CSharp.Tool;

namespace Codemetr.CSharp.Tests;

public sealed partial class ArchitectureCompareCliTests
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
    public async Task APreviouslyAmbiguousTypeQualifiesTheObservedCycleAndEdges()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        before.Write("Shop.cs", Before);
        before.Write("Other/Store.cs", "namespace Shop.Data; class Store { }");
        before.Write("Details.cs", "namespace Shop.Data; class Details { }");
        after.Write("Shop.cs", Before);
        after.Write("Details.cs", "namespace Shop.Data; class Details { }");
        after.Write("Reader.cs", "namespace Shop.Ui; class Reader { Shop.Data.Details Fetch() => new(); }");
        after.Write("New.cs", "namespace Separate; class First { Second Get() => new(); } class Second { First Get() => new(); }");

        var result = await Compare(before, after);
        Assert.Equal(0, result.Exit);
        using var json = JsonDocument.Parse(result.Output);
        var root = json.RootElement;
        var cycles = root.GetProperty("typeCycles").EnumerateArray().ToArray();
        Assert.Collection(cycles,
            unrelated => Assert.Equal("new", unrelated.GetProperty("change").GetString()),
            cycle => AssertUncertain(cycle, "change"));
        AssertUncertain(Assert.Single(root.GetProperty("namespaceCycles").EnumerateArray()), "change");
        foreach (var step in cycles[1].GetProperty("witnessEdges").EnumerateArray())
        {
            Assert.Equal(JsonValueKind.Null, step.GetProperty("isNew").ValueKind);
            AssertLocation(step, "Shop.cs", step.GetProperty("fromType").GetString() == "Shop.Data.Store" ? 2 : 1);
        }
        var edges = root.GetProperty("layerEdges").EnumerateArray().ToArray();
        Assert.Equal(3, edges.Length);
        var definite = Assert.Single(edges, edge => edge.GetProperty("fromType").GetString() == "Shop.Ui.Reader");
        Assert.Equal("comparable", definite.GetProperty("comparisonStatus").GetString());
        Assert.All(edges, edge => Assert.Equal(JsonValueKind.Null, edge.GetProperty("newRelationship").ValueKind));
        Assert.All(edges.Where(edge => edge.GetProperty("fromType").GetString() != "Shop.Ui.Reader"),
            edge => AssertUncertain(edge, "comparisonStatus"));
        AssertLocation(Assert.Single(edges, edge => edge.GetProperty("fromType").GetString() == "Shop.Ui.Screen"), "Shop.cs", 1);

        var text = await Compare(before, after, "--format", "text");
        Assert.Contains("Type cycles with added cyclic relationships: 1", text.Output);
        Assert.Contains("New cross-layer type edges: 1", text.Output);
        Assert.Contains("Cross-layer type edges not safely comparable: 2", text.Output);
        Assert.Contains("Shop.Ui.Screen -> Shop.Data.Store [not comparable] at Shop.cs:1", text.Output);
        Assert.Contains("not safely comparable", text.Output);
    }

    [Fact]
    public async Task GrowthWitnessUsesANewMemberEvenWhenTheOldShortCycleSurvives()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        const string oldA = "namespace Shop; class A { B Existing() => new(); }";
        const string b = "namespace Shop; class B { A Existing() => new(); }";
        before.Write("A.cs", oldA);
        before.Write("B.cs", b);
        after.Write("A.cs", "namespace Shop; class A { B Existing() => new(); C Added() => new(); }");
        after.Write("B.cs", b);
        after.Write("C.cs", "namespace Shop; class C { A Added() => new(); }");

        var result = await Compare(before, after);
        Assert.Equal(0, result.Exit);
        using var json = JsonDocument.Parse(result.Output);
        var cycle = Assert.Single(json.RootElement.GetProperty("typeCycles").EnumerateArray());
        var witness = cycle.GetProperty("cycle").GetProperty("witness").EnumerateArray().Select(node => node.GetString()).ToArray();
        Assert.Equal(witness[0], witness[^1]);
        Assert.Contains("Shop.C", witness);
        Assert.Contains("Shop.C -> Shop.A -> Shop.C", (await Compare(before, after, "--format", "text")).Output);
    }

    [Fact]
    public async Task GrowthReportsTheSingleNewReferenceAndTheTwoExistingWitnessEdges()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        const string start = "namespace A;\nclass Start {\n    B.Middle Existing() => new();\n}";
        const string middle = "namespace B;\nclass Middle {\n    A.Start Existing() => new();\n    C.End Forward() => new();\n}";
        foreach (var tree in new[] { before, after })
        {
            tree.Write("A/Start.cs", start);
            tree.Write("B/Middle.cs", middle);
        }
        before.Write("C/End.cs", "namespace C;\nclass End { }");
        after.Write("C/End.cs", "namespace C;\nclass End {\n    // Close the longer loop.\n    A.Start Close() => new();\n}");

        var result = await Compare(before, after);
        Assert.Equal(0, result.Exit);
        using var json = JsonDocument.Parse(result.Output);
        var root = json.RootElement;
        var typeCycle = Assert.Single(root.GetProperty("typeCycles").EnumerateArray());
        var namespaceCycle = Assert.Single(root.GetProperty("namespaceCycles").EnumerateArray());
        Assert.Equal("grown", typeCycle.GetProperty("change").GetString());
        Assert.Equal("grown", namespaceCycle.GetProperty("change").GetString());
        Assert.Equal(new[] { "C.End", "A.Start", "B.Middle", "C.End" }, Witness(typeCycle));
        Assert.Equal(new[] { "C", "A", "B", "C" }, Witness(namespaceCycle));
        foreach (var cycle in new[] { typeCycle, namespaceCycle })
        {
            Assert.Collection(cycle.GetProperty("witnessEdges").EnumerateArray(),
                edge => AssertStep(edge, "C.End", "A.Start", true, "C/End.cs", 4),
                edge => AssertStep(edge, "A.Start", "B.Middle", false, "A/Start.cs", 3),
                edge => AssertStep(edge, "B.Middle", "C.End", false, "B/Middle.cs", 4));
        }
        var layerEdge = Assert.Single(root.GetProperty("layerEdges").EnumerateArray());
        Assert.Equal("C.End", layerEdge.GetProperty("fromType").GetString());
        Assert.Equal("A.Start", layerEdge.GetProperty("toType").GetString());
        AssertLocation(layerEdge, "C/End.cs", 4);
        Assert.Equal(result, await Compare(before, after));

        var text = await Compare(before, after, "--format", "text");
        Assert.Equal(0, text.Exit);
        Assert.Contains("C.End -> A.Start [new] at C/End.cs:4", text.Output);
        Assert.Contains("A.Start -> B.Middle [existing] at A/Start.cs:3", text.Output);
        Assert.Contains("B.Middle -> C.End [existing] at B/Middle.cs:4", text.Output);
        Assert.Contains("C -> A: C.End -> A.Start [new] at C/End.cs:4", text.Output);
        Assert.Contains("C -> A: C.End -> A.Start (new layer relationship) at C/End.cs:4", text.Output);
        Assert.Equal(text, await Compare(before, after, "--format", "text"));
    }

    [Fact]
    public async Task LocationUsesTheFirstEligiblePhysicalReferenceAcrossPartialParts()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        foreach (var tree in new[] { before, after })
        {
            tree.Write("codemetr.json", """{"exclude":["Parts/01.Excluded.cs"]}""");
            tree.Write("Store.cs", "namespace Data; class Store { public static int Read() => 0; }");
            tree.Write("Parts/00.Inactive.cs", """
                namespace Ui;
                partial class Screen {
                #if DISABLED
                    Data.Store Inactive() => new();
                #endif
                }
                """);
        }
        after.Write("Parts/01.Excluded.cs", "namespace Ui; partial class Screen { Data.Store Excluded() => new(); }");
        after.Write("Parts/30.Measured.cs", "namespace Ui; partial class Screen { Data.Store LaterFile() => new(); }");
        after.Write("Parts/20.Measured.cs", """
            using static Data.Store;
            namespace Ui;
            partial class Screen {
            #line 500 "mapped.cs"
                string Decoy() => "Data.Store";
                int RejectedCandidate() => Read(0);
                int First() => Read();
                Data.Store Second() => new();
            }
            """);

        var result = await Compare(before, after);
        Assert.Equal(0, result.Exit);
        using var json = JsonDocument.Parse(result.Output);
        var edge = Assert.Single(json.RootElement.GetProperty("layerEdges").EnumerateArray());
        Assert.Equal("Ui.Screen", edge.GetProperty("fromType").GetString());
        Assert.Equal("Data.Store", edge.GetProperty("toType").GetString());
        AssertLocation(edge, "Parts/20.Measured.cs", 7);
        Assert.Equal(result, await Compare(before, after));
    }

    [Fact]
    public async Task NamespaceWitnessComparesTheProjectedEdgeEvenWhenItsChosenTypeEdgeIsNew()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        foreach (var tree in new[] { before, after })
            tree.Write("Z/Second.cs", "namespace A; class Second { B.End Existing() => new(); }");
        before.Write("B.cs", "namespace B; class End { }");
        after.Write("B.cs", "namespace B; class End { A.First Back() => new(); }");
        after.Write("A/First.cs", "namespace A; class First { B.End Forward() => new(); }");

        var result = await Compare(before, after);
        Assert.Equal(0, result.Exit);
        using var json = JsonDocument.Parse(result.Output);
        var root = json.RootElement;
        var typeCycle = Assert.Single(root.GetProperty("typeCycles").EnumerateArray());
        var namespaceCycle = Assert.Single(root.GetProperty("namespaceCycles").EnumerateArray());
        AssertStep(typeCycle.GetProperty("witnessEdges")[0], "A.First", "B.End", true, "A/First.cs", 1);
        AssertStep(namespaceCycle.GetProperty("witnessEdges")[0], "A.First", "B.End", false, "A/First.cs", 1);
        AssertStep(namespaceCycle.GetProperty("witnessEdges")[1], "B.End", "A.First", true, "B.cs", 1);
    }

    static string?[] Witness(JsonElement cycle) =>
        cycle.GetProperty("cycle").GetProperty("witness").EnumerateArray().Select(node => node.GetString()).ToArray();

    static void AssertStep(JsonElement edge, string from, string to, bool isNew, string file, int line)
    {
        Assert.Equal(from, edge.GetProperty("fromType").GetString());
        Assert.Equal(to, edge.GetProperty("toType").GetString());
        Assert.Equal(isNew, edge.GetProperty("isNew").GetBoolean());
        AssertLocation(edge, file, line);
    }

    static void AssertLocation(JsonElement edge, string file, int line)
    {
        var location = edge.GetProperty("location");
        Assert.Equal(file, location.GetProperty("file").GetString());
        Assert.Equal(line, location.GetProperty("line").GetInt32());
    }

    [Fact]
    public async Task ExclusionOrderIsCanonicalButOverrideOrderRemainsSignificant()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        before.Write("Shop.cs", Before);
        after.Write("Shop.cs", Before);
        const string first = """{"type":"Screen","rules":{"maxTypeLines":5}}""";
        const string second = """{"type":"Screen","rules":{"maxTypeLines":10}}""";
        before.Write("codemetr.json", $$"""{"exclude":["obj/**","tests/**"],"overrides":[{{first}},{{second}}]}""");
        const string reorderedExclusions = "\"exclude\":[\"tests/**\",\"obj/**\"]";
        after.Write("codemetr.json", $$"""{ {{reorderedExclusions}},"overrides":[{{first}},{{second}}]}""");

        var forward = await Compare(before, after);
        var backward = await Compare(after, before);
        Assert.Equal(0, forward.Exit);
        Assert.Equal(forward, backward);

        after.Write("codemetr.json", $$"""{ {{reorderedExclusions}},"overrides":[{{second}},{{first}}]}""");
        var incompatible = await Compare(before, after);
        Assert.Equal(2, incompatible.Exit);
        Assert.Contains("not comparable", incompatible.Error);
    }

    static void AssertUncertain(JsonElement row, string status)
    {
        Assert.Equal("notComparable", row.GetProperty(status).GetString());
        Assert.Equal("Shop.Data.Store", Assert.Single(row.GetProperty("ambiguousTypes").EnumerateArray()).GetString());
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
