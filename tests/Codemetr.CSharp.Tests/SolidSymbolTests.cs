using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp.Tests;

public sealed class SolidSymbolTests
{
    [Fact]
    public async Task SwitchesOnFileLocalEnumsAndNullableVariantsKeepTheirOwners()
    {
        using var root = new TempDirectory();
        const string first = "file enum Mode { On } file class Use { int A(Mode? value) => value switch { Mode.On => 1, _ => 0 }; }";
        root.Write("Left.cs", first);
        root.Write("Right.cs", first.Replace("Mode?", "Mode"));
        Assert.Empty((await SolidCli.Section(root, "O")).EnumerateArray());
        root.Write("Left.cs", first.Replace("file class Use", "file class Peer { int B(Mode value) => value switch { Mode.On => 0, _ => 2 }; } file class Use"));
        var group = Assert.Single((await SolidCli.Section(root, "O")).EnumerateArray());
        Assert.Contains("Left.cs", group.GetProperty("subject").GetString());
        Assert.Equal(2, group.GetProperty("evidence").GetArrayLength());
        Assert.All(group.GetProperty("evidence").EnumerateArray(), site => Assert.Equal("Left.cs", site.GetProperty("file").GetString()));
    }

    [Fact]
    public async Task FileLocalClientsAndInterfacesBothKeepSeparateIdentities()
    {
        using var root = new TempDirectory();
        root.Write("Contract.cs", "interface IShared { void Read(); void Write(); }");
        const string client = "file interface ILocal { void Own(); } file class Client { void F(IShared x, ILocal y) { x.Read(); y.Own(); } }";
        root.Write("Left.cs", client);
        root.Write("Right.cs", client.Replace("x.Read()", "x.Write()"));
        var rows = (await SolidCli.Section(root, "I")).EnumerateArray().ToArray();
        Assert.Equal(3, rows.Length);
        var shared = Assert.Single(rows, row => row.GetProperty("subject").GetString() == "IShared");
        Assert.Equal("review", shared.GetProperty("status").GetString());
        var names = shared.GetProperty("consumers").EnumerateArray().Select(c => c.GetProperty("type").GetString()!).ToArray();
        Assert.Contains(names, name => name.Contains("Left.cs"));
        Assert.Contains(names, name => name.Contains("Right.cs"));
    }

    [Theory]
    [InlineData("int F(IRole r) { r.Read(); return r.Value; }", "void G(IRole r) { r.Write(); r.Value = 1; }", "review")]
    [InlineData("int F(IRole r) { r.Read(); return r.Value; }", "int G(IRole r) { r.Write(); return r.Value; }", "review")]
    [InlineData("int F(IRole r) { r.Read(); return r.Value; }", "int G(IRole r) => r.Value;", "observed")]
    [InlineData("int F(IRole r) => r.Value;", "void G(IRole r) { r.Value = 1; }", "review")]
    [InlineData("void F(IRole r) { r.Value++; }", "void G(IRole r) { r.Value = 1; }", "observed")]
    public async Task RoleEvidenceDistinguishesPropertyAccessAndSharedOperations(string first, string second, string status)
    {
        using var root = new TempDirectory();
        root.Write("Roles.cs", $"interface IRole {{ int Value {{ get; set; }} void Read(); void Write(); }} class A {{ {first} }} class B {{ {second} }}");
        var row = Assert.Single((await SolidCli.Section(root, "I")).EnumerateArray());
        Assert.Equal(status, row.GetProperty("status").GetString());
        var client = row.GetProperty("consumers")[0];
        Assert.Contains(client.GetProperty("operations").EnumerateArray(), item => item.GetString() == "get IRole.Value");
        Assert.Contains(client.GetProperty("members").EnumerateArray(), item => item.GetString() == "IRole.Value");
    }

    [Fact]
    public async Task InterfaceIntroducedOnChildFindsTheInheritedRejectingBodyOnce()
    {
        using var root = new TempDirectory();
        root.Write("Base.cs", "class Base { public int Read() => throw new System.NotSupportedException(); } interface I { int Read(); }");
        root.Write("Child.cs", "partial class Child : Base, I {} class Grandchild : Child {} class Working : Base, I { public new int Read() => 1; }");
        root.Write("A-Part.cs", "partial class Child {}");
        var row = Assert.Single((await SolidCli.Section(root, "L", "Child.cs")).EnumerateArray());
        Assert.Contains("Child", row.GetProperty("subject").GetString());
        Assert.Contains(row.GetProperty("evidence").EnumerateArray(), site => site.GetProperty("file").GetString() == "Base.cs");
        Assert.Contains(row.GetProperty("evidence").EnumerateArray(), site => site.GetProperty("file").GetString() == "Child.cs" && site.GetProperty("description").GetString()!.Contains("I.Read()"));
        Assert.Single((await SolidCli.Section(root, "L")).EnumerateArray());
        Assert.Empty((await SolidCli.Section(root, "L", "--type", "Working")).EnumerateArray());
    }

    [Fact]
    public void MetadataCallsJoinOnlyTheMatchingSourceInterfaceAssembly()
    {
        var contracts = Compile("Contracts", "Contracts.cs", "namespace Lib; public interface IRole<T> { void Put(T value); T Get(); }");
        using var stream = new MemoryStream();
        Assert.True(contracts.Emit(stream).Success);
        var reference = MetadataReference.CreateFromImage(stream.ToArray());
        var first = Compile("Readers", "Read.cs", "class Reader { int F(Lib.IRole<int> r) => r.Get(); }", reference);
        var second = Compile("Writers", "Write.cs", "class Writer { void G(Lib.IRole<int> r) => r.Put(1); }", reference);
        var other = Compile("Other", "Foreign.cs", "namespace Lib; public interface IRole<T> { void Put(T value); T Get(); }");
        var declarations = new[] { contracts, first, second, other }.SelectMany(p => SolidDeclaration.Collect(p, [], default))
            .Select(d => d with { Selected = true }).ToArray();
        var rows = InterfaceUsage.Measure(declarations);
        Assert.Equal(2, rows.Count);
        Assert.Equal(2, Assert.Single(rows, row => row.Status == "review").Consumers!.Count);
        Assert.Empty(Assert.Single(rows, row => row.Status == "unavailable").Consumers!);
        Assert.NotEqual(rows[0].Subject, rows[1].Subject);
    }

    [Fact]
    public async Task UnrelatedMethodTypeParametersDoNotDefineOneDispatchSet()
    {
        using var root = new TempDirectory();
        const string expression = "x switch { T t => 1, string s => 2, _ => 0 }";
        root.Write("Generic.cs", $"class C {{ int F<T>(object x) => {expression}; int G<T>(object x) => {expression}; }}");
        Assert.Empty((await SolidCli.Section(root, "O")).EnumerateArray());
    }

    [Fact]
    public void HomonymousEnumReviewGroupsIdentifyBothAssemblies()
    {
        const string example = "public enum Mode { On } class Use { int A(Mode m) => m switch { Mode.On => 1, _ => 0 }; int B(Mode m) => m switch { Mode.On => 1, _ => 0 }; }";
        var declarations = new[] { Compile("One", "A.cs", example), Compile("Two", "B.cs", example) }
            .SelectMany(project => SolidDeclaration.Collect(project, [], default)).Select(item => item with { Selected = true }).ToArray();
        var rows = VariantDispatch.Measure(declarations, default);
        Assert.Equal(2, rows.Count);
        Assert.NotEqual(rows[0].Subject, rows[1].Subject);
        Assert.Contains(rows, item => item.Subject.Contains("One") && item.Evidence.All(site => site.File == "A.cs"));
        Assert.Contains(rows, item => item.Subject.Contains("Two") && item.Evidence.All(site => site.File == "B.cs"));
    }

    [Fact]
    public void ConflictingBuildsDoNotInventCrossConfigurationEvidence()
    {
        const string prefix = "public enum Mode { On } public interface I { int Get(); void Put(); } public class Base { public int Get() => ";
        var a = Compile("Same", "Left.cs", prefix + "throw new System.NotSupportedException(); } class Reject { public virtual int AlwaysFails() => throw new System.NotSupportedException(); } class Reader { int F(I i, Mode m) => m switch { Mode.On => i.Get(), _ => 0 }; }");
        var b = Compile("Same", "Right.cs", prefix + "1; } class Writer { void F(I i, Mode m) { switch(m) { case Mode.On: i.Put(); break; } } } enum Local { On } class LocalUse { int A(Local m) => m switch { Local.On => 1, _ => 0 }; int B(Local m) => m switch { Local.On => 1, _ => 0 }; }");
        using var stream = new MemoryStream();
        Assert.True(b.Emit(stream).Success);
        var consumer = Compile("Consumer", "Use.cs", "public class Child : Base, I { public void Put() {} }", MetadataReference.CreateFromImage(stream.ToArray()));
        var projects = new[] { a, b, consumer }.Select(project => new SolidProjectInput(project.SyntaxTrees.Single().FilePath, project)).ToArray();
        var documents = projects.Select(input => new SourceDocument(input.Name, input.Compilation.SyntaxTrees.Single().GetText().ToString())).ToArray();
        var measurement = SolidAnalysis.AnalyzeDetailed(documents, [], null, new(), "OLI", new SolidContextOptions(projects));
        var localDispatch = Assert.Single(measurement.Solid!["o"]);
        Assert.Equal("enum Local", localDispatch.Subject);
        Assert.Equal("Right.cs", localDispatch.Context);
        var localRejection = Assert.Single(measurement.Solid["l"]);
        Assert.Contains("Reject.AlwaysFails()", localRejection.Subject);
        Assert.Equal("Left.cs", localRejection.Context);
        Assert.All(measurement.Solid["i"], row =>
        {
            Assert.Equal("observed", row.Status);
            Assert.Contains(row.Context, new[] { "Left.cs", "Right.cs" });
        });
        Assert.Equal(2, measurement.Solid["i"].Count);
        Assert.All(measurement.Coverage!.Values, coverage => Assert.False(coverage.BindingComplete));
    }

    [Fact]
    public void UniqueCapturedBaseAssemblyProvidesTheInheritedImplementation()
    {
        var contracts = Compile("Contracts", "Base.cs", "public class Base<T> { public T Get() => throw new System.NotSupportedException(); }");
        using var stream = new MemoryStream();
        Assert.True(contracts.Emit(stream).Success);
        var consumer = Compile("App", "Child.cs", "interface I { int Get(); } class Child : Base<int>, I {}", MetadataReference.CreateFromImage(stream.ToArray()));
        var declarations = new[] { contracts, consumer }.SelectMany(p => SolidDeclaration.Collect(p, [], default))
            .Select(d => d with { Selected = d.Symbol.Name == "Child" }).ToArray();
        var row = Assert.Single(RejectedContract.Measure(declarations));
        Assert.Equal("review", row.Status);
        Assert.Contains(row.Evidence, e => e.File == "Child.cs" && e.Description.Contains("I.Get()"));
        Assert.Contains(row.Evidence, e => e.File == "Base.cs" && e.Description.Contains("Base<T>.Get()"));
    }

    static CSharpCompilation Compile(string assembly, string path, string code, params MetadataReference[] references) =>
        CSharpCompilation.Create(assembly, [CSharpSyntaxTree.ParseText(code, path: path)], PlatformReferences.All.Concat(references),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
}
