using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed partial class ArchitectureCompareCliTests
{
    [Fact]
    public async Task ExcludedNamesakeDoesNotCreateAMeasuredEdgeOrCycle()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        WriteFileLocalFixture(before, contextCall: "0", measuredCall: "0");
        WriteFileLocalFixture(after, contextCall: "Data.Store.Read()", measuredCall: "0");

        using var result = await CompareJson(before, after);
        Assert.Empty(result.RootElement.GetProperty("layerEdges").EnumerateArray());
        Assert.Empty(result.RootElement.GetProperty("typeCycles").EnumerateArray());
    }

    [Fact]
    public async Task ARealFileLocalReferenceIsNewDespiteEarlierReferencesToAnExcludedNamesake()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        WriteFileLocalFixture(before, contextCall: "Data.Store.Read()", measuredCall: "0");
        WriteFileLocalFixture(after, contextCall: "Data.Store.Read()", measuredCall: "Data.Store.Read()");

        using var result = await CompareJson(before, after);
        var root = result.RootElement;
        var edge = Assert.Single(root.GetProperty("layerEdges").EnumerateArray());
        Assert.Equal("Client.Use", edge.GetProperty("fromType").GetString());
        Assert.Equal("Data.Store", edge.GetProperty("toType").GetString());
        AssertLocation(edge, "Z.cs", 2);
        foreach (var field in new[] { "typeCycles", "namespaceCycles" })
        {
            var cycle = Assert.Single(root.GetProperty(field).EnumerateArray());
            Assert.Equal("new", cycle.GetProperty("change").GetString());
            var step = Assert.Single(cycle.GetProperty("witnessEdges").EnumerateArray(), step => step.GetProperty("isNew").GetBoolean());
            AssertStep(step, "Client.Use", "Data.Store", true, "Z.cs", 2);
        }
    }

    static void WriteFileLocalFixture(TempDirectory tree, string contextCall, string measuredCall)
    {
        tree.Write("codemetr.json", """{"exclude":["00.Context.cs"]}""");
        tree.Write("00.Context.cs", "namespace Data; class Store { public static int Read() => 2; }");
        tree.Write("A.cs", $"namespace Client; partial class Use {{ public int Context() => {contextCall}; }}");
        tree.Write("Z.cs", $$"""
            namespace Data { file class Store { public static int Read() => 1; public Client.Use Back() => new(); } }
            namespace Client { partial class Use { public int Local() => {{measuredCall}}; } }
            """);
    }

    [Fact]
    public async Task InferenceFromPlatformNamesakeDoesNotEstablishALocalEdge()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        foreach (var tree in new[] { before, after })
            tree.Write("Fake.cs", "namespace System.IO; class DirectoryInfo { }");
        before.Write("Use.cs", "namespace Client; class Use { }");
        after.Write("Use.cs", """
            namespace Client;
            class Use {
                object M() { var directory = System.IO.Directory.GetParent("."); return directory; }
            }
            """);

        using var result = await CompareJson(before, after);
        Assert.Empty(result.RootElement.GetProperty("layerEdges").EnumerateArray());
    }

    [Theory]
    [InlineData("Read(42, 43)", "CS1501")]
    [InlineData("Read(null)", "CS0121")]
    [InlineData("Read(42, 43) ?? Read(44, 45)", "CS1501")]
    public async Task FailedInferenceAloneDoesNotEstablishAnEdge(string call, string diagnostic)
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        const string store = "namespace Data; class Store { public static Store Read(string x) => new(); public static Store Read(int[] x) => new(); }";
        foreach (var tree in new[] { before, after })
            tree.Write("Store.cs", store);
        after.Write("Use.cs", $"using static Data.Store; namespace Front; class Use {{ object M() {{ var x = {call}; return x; }} }}");

        using var result = await CompareJson(before, after);
        Assert.Empty(result.RootElement.GetProperty("layerEdges").EnumerateArray());
        Assert.Contains(result.RootElement.GetProperty("after").GetProperty("completeness").GetProperty("compilationErrorIds")
            .EnumerateArray(), id => id.GetString() == diagnostic);
    }

    [Fact]
    public async Task RecoveredInferenceDoesNotPreemptALaterBoundReference()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        foreach (var tree in new[] { before, after })
            tree.Write("Store.cs", "namespace Data; class Store { public static Store Read() => new(); }");
        after.Write("Use.cs", """
            using static Data.Store;
            namespace Front;
            class Use {
                object Bad() { var x = Read(42); return x; }
                object Good() => Read();
            }
            """);

        using var result = await CompareJson(before, after);
        AssertLocation(Assert.Single(result.RootElement.GetProperty("layerEdges").EnumerateArray()), "Use.cs", 5);
    }

    [Theory]
    [InlineData("public static int var() => 3;", "var()")]
    [InlineData("public static int var => 3;", "var")]
    public async Task BoundMemberNamedVarEstablishesAnEdge(string member, string expression)
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        foreach (var tree in new[] { before, after })
            tree.Write("Store.cs", $"namespace Data; class Store {{ {member} }}");
        before.Write("Use.cs", "using static Data.Store;\nnamespace Client;\nclass Use { int Run() => 0; }");
        after.Write("Use.cs", $"using static Data.Store;\nnamespace Client;\nclass Use {{ int Run() => {expression}; }}");

        await AssertVarReference(before, after, "Data.Store");
    }

    [Theory]
    [InlineData("", "Data.var", "var")]
    [InlineData("using var = Data.Store;", "var", "Store")]
    public async Task ExplicitVarTypeEstablishesAnEdge(string import, string type, string targetName)
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        after.Write("Store.cs", $"namespace Data; class {targetName} {{ }}");
        after.Write("Use.cs", $"{import}\nnamespace Client;\nclass Use {{ object Run() {{ {type} value = new(); return value; }} }}");

        await AssertVarReference(before, after, $"Data.{targetName}");
    }

    static async Task AssertVarReference(TempDirectory before, TempDirectory after, string target)
    {
        using var result = await CompareJson(before, after);
        foreach (var side in new[] { "before", "after" })
            Assert.Equal(0, result.RootElement.GetProperty(side).GetProperty("completeness").GetProperty("compilationErrorCount").GetInt32());
        var edge = Assert.Single(result.RootElement.GetProperty("layerEdges").EnumerateArray());
        Assert.True(Targets(edge, "Client.Use", target));
        Assert.True(edge.GetProperty("newRelationship").GetBoolean());
        AssertLocation(edge, "Use.cs", 3);
    }

    [Theory]
    [InlineData("ref var result = ref GetRef(); return result;", true)]
    [InlineData("ref var result = ref GetRef(42); return result;", false)]
    [InlineData("scoped ref var result = ref GetRef(); return result;", true)]
    [InlineData("scoped ref var result = ref GetRef(42); return result;", false)]
    [InlineData("ref readonly var result = ref GetRef(); return result;", true)]
    [InlineData("ref readonly var result = ref GetRef(42); return result;", false)]
    [InlineData("foreach (ref var result in GetSpan()) return result; return new object();", true)]
    [InlineData("foreach (ref var result in GetSpan(42)) return result; return new object();", false)]
    public async Task WrappedImplicitTypeRequiresABoundInferenceSource(string body, bool valid)
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        WriteWrappedVarFixture(before, "return new object();");
        WriteWrappedVarFixture(after, body);

        using var result = await CompareJson(before, after);
        var root = result.RootElement;
        var errors = CompilationErrorIds(root);
        if (valid)
        {
            Assert.Empty(errors);
            AssertWrappedVarEdge(root);
        }
        else
        {
            Assert.Contains(errors, id => id.GetString() == "CS1501");
            Assert.Empty(root.GetProperty("layerEdges").EnumerateArray());
        }
    }

    [Fact]
    public async Task WrappedExplicitVarAliasSuppliesEvidenceWithAFailedInitializer()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        WriteWrappedVarFixture(before, "return new object();");
        WriteWrappedVarFixture(after, "ref var result = ref GetRef(42); return result;", "using var = Data.Store;");

        using var result = await CompareJson(before, after);
        var root = result.RootElement;
        Assert.Contains(CompilationErrorIds(root), id => id.GetString() == "CS1501");
        AssertWrappedVarEdge(root);
    }

    static void WriteWrappedVarFixture(TempDirectory tree, string body, string alias = "")
    {
        tree.Write("codemetr.json", """{"exclude":["Support/Factory.cs"]}""");
        tree.Write("Store.cs", "namespace Data; class Store { }");
        tree.Write("Support/Factory.cs", """
            namespace Support;
            static class Factory
            {
                static Data.Store store = new();
                static Data.Store[] items = [store];
                public static ref Data.Store GetRef() => ref store;
                public static System.Span<Data.Store> GetSpan() => items;
            }
            """);
        tree.Write("Use.cs", $$"""
            using static Support.Factory; {{alias}}
            namespace Client;
            class Use { object Run() {
                {{body}}
            } }
            """);
    }

    static JsonElement.ArrayEnumerator CompilationErrorIds(JsonElement result) =>
        result.GetProperty("after").GetProperty("completeness").GetProperty("compilationErrorIds").EnumerateArray();

    static void AssertWrappedVarEdge(JsonElement result)
    {
        var edge = Assert.Single(result.GetProperty("layerEdges").EnumerateArray());
        Assert.True(Targets(edge, "Client.Use", "Data.Store"));
        Assert.True(edge.GetProperty("newRelationship").GetBoolean());
        AssertLocation(edge, "Use.cs", 4);
    }

    [Fact]
    public async Task ValidImplicitTypeCanBeTheOnlyReferenceToTheTarget()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        foreach (var tree in new[] { before, after })
        {
            tree.Write("Target.cs", "namespace Data; class Target { }");
            tree.Write("Provider.cs", "namespace Front; static class Provider { public static Data.Target Get() => new(); }");
        }
        after.Write("Use.cs", """
            using static Front.Provider;
            namespace Front;
            class Use {
                object GetInferred() { var x = Get(); return x; }
            }
            """);

        using var result = await CompareJson(before, after);
        var edge = Assert.Single(result.RootElement.GetProperty("layerEdges").EnumerateArray());
        Assert.Equal("Data.Target", edge.GetProperty("toType").GetString());
        AssertLocation(edge, "Use.cs", 4);
    }

    [Theory]
    [InlineData("foreach (var value in Many()) return value; return new object();", true)]
    [InlineData("foreach (var value in Many(42)) return value; return new object();", false)]
    [InlineData("Fill(out var value); return value;", true)]
    [InlineData("Fill(out var value, 42); return value;", false)]
    public async Task ImplicitBindingChecksTheForeachSourceAndOutCall(string body, bool valid)
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        foreach (var tree in new[] { before, after })
        {
            tree.Write("Target.cs", "namespace Data; class Target { }");
            tree.Write("Provider.cs", """
                namespace Front; static class Provider {
                    public static Data.Target[] Many() => [];
                    public static void Fill(out Data.Target value) => value = new();
                }
                """);
        }
        after.Write("Use.cs", $"using static Front.Provider; namespace Front; class Use {{ object M() {{ {body} }} }}");

        using var result = await CompareJson(before, after);
        var edges = result.RootElement.GetProperty("layerEdges").EnumerateArray();
        if (valid)
            AssertLocation(Assert.Single(edges), "Use.cs", 1);
        else
            Assert.Empty(edges);
    }

    [Fact]
    public async Task BoundEdgesPreserveGenericBaseTypesReceiversAndReducedExtensions()
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        after.Write("Data.cs", """
            namespace Data;
            class Parent<T> { public int Get() => 0; }
            class Child : Parent<int> { }
            """);
        after.Write("Extra.cs", "namespace Extra; static class IntExtensions { public static int Twice(this int value) => value * 2; }");
        after.Write("Front.cs", """
            using Extra;
            namespace Front;
            static class Provider { public static Data.Child Make() => new(); }
            class Subclass : Data.Parent<int> { }
            class Use {
                int M() => Provider.Make().Get().Twice();
            }
            """);

        using var result = await CompareJson(before, after);
        var edges = result.RootElement.GetProperty("layerEdges").EnumerateArray().ToArray();
        AssertLocation(Assert.Single(edges, edge => Targets(edge, "Front.Subclass", "Data.Parent<T>")), "Front.cs", 4);
        AssertLocation(Assert.Single(edges, edge => Targets(edge, "Front.Use", "Data.Child")), "Front.cs", 6);
        AssertLocation(Assert.Single(edges, edge => Targets(edge, "Front.Use", "Extra.IntExtensions")), "Front.cs", 6);
        Assert.DoesNotContain(edges, edge => Targets(edge, "Front.Use", "Data.Parent<T>"));
    }

    static bool Targets(JsonElement edge, string from, string to) =>
        edge.GetProperty("fromType").GetString() == from && edge.GetProperty("toType").GetString() == to;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MergedWitnessConnectsBothPriorGroups(bool throughArticulation)
    {
        using var before = new TempDirectory();
        using var after = new TempDirectory();
        WriteGraph(before, "AB", "BA", "CD", "DC");
        if (throughArticulation)
            WriteGraph(after, "AB", "BA", "CD", "DC", "AE", "EA", "CE", "EC");
        else
            WriteGraph(after, "AB", "BA", "CD", "DC", "BC", "DA", "AE", "EA");

        using var result = await CompareJson(before, after);
        foreach (var field in new[] { "typeCycles", "namespaceCycles" })
            AssertMergedWitness(Assert.Single(result.RootElement.GetProperty(field).EnumerateArray()), throughArticulation);
        var text = await Compare(before, after, "--format", "text");
        Assert.Equal(0, text.Exit);
        Assert.Contains(throughArticulation ? "E.T -> C.T [new] at E.cs:2" : "B.T -> C.T [new] at B.cs:2", text.Output);
        Assert.Equal(text, await Compare(before, after, "--format", "text"));
        Assert.Equal(await Compare(before, after), await Compare(before, after));
    }

    static void WriteGraph(TempDirectory tree, params string[] edges)
    {
        foreach (var group in edges.GroupBy(edge => edge[0]))
            tree.Write($"{group.Key}.cs", $"namespace {group.Key};\nclass T {{ {string.Join(" ", group.Select(edge => $"{edge[1]}.T To{edge[1]}() => new();"))} }}");
    }

    static void AssertMergedWitness(JsonElement cycle, bool throughArticulation)
    {
        Assert.Equal("merged", cycle.GetProperty("change").GetString());
        var witness = Witness(cycle);
        Assert.Equal(witness[0], witness[^1]);
        Assert.Contains(witness, node => node is "A" or "B" or "A.T" or "B.T");
        Assert.Contains(witness, node => node is "C" or "D" or "C.T" or "D.T");
        if (throughArticulation)
            Assert.Equal(2, witness[..^1].Count(node => node is "E" or "E.T"));

        var steps = cycle.GetProperty("witnessEdges").EnumerateArray().ToArray();
        Assert.Equal(witness.Length - 1, steps.Length);
        for (var index = 0; index < steps.Length; index++)
        {
            var from = witness[index]![0];
            var to = witness[index + 1]![0];
            var original = (from, to) is ('A', 'B') or ('B', 'A') or ('C', 'D') or ('D', 'C');
            AssertStep(steps[index], $"{from}.T", $"{to}.T", !original, $"{from}.cs", 2);
        }
        Assert.Contains(steps, step => step.GetProperty("isNew").GetBoolean());
    }

    static async Task<JsonDocument> CompareJson(TempDirectory before, TempDirectory after)
    {
        var result = await Compare(before, after);
        Assert.True(result.Exit == 0, result.Error);
        return JsonDocument.Parse(result.Output);
    }
}
