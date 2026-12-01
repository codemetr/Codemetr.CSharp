using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed class BoundaryEvidenceTests
{
    const string Rule = """{"dependencyBoundaries":[{"fromNamespace":"Domain","forbiddenNamespace":"Infra"}]}""";

    [Theory]
    [InlineData("Api.Forbidden(new())", "violation", 1)]
    [InlineData("Api.Forbidden(new Infra.Db())", "violation", 1)]
    [InlineData("Api.Allowed(new())", "observed", 0)]
    public async Task ConstructorBoundaryUsesTheBoundTarget(string expression, string status, int exit)
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", Rule);
        root.Write("Api.cs", "public static class Api { public static void Forbidden(Infra.Db value) {} public static void Allowed(object value) {} } namespace Infra { public class Db {} }");
        root.Write("Service.cs", $"namespace Domain; class Service {{ public void Call() => {expression}; }}");

        var run = await SolidCli.Run(root, "check", "--solid-principle", "D");
        Assert.Equal(exit, run.Exit);
        using var json = JsonDocument.Parse(run.Output);
        var row = json.RootElement.GetProperty("solid").GetProperty("d")[0];
        Assert.Equal(status, row.GetProperty("status").GetString());
        if (exit == 1) Assert.Equal("Service.cs", row.GetProperty("evidence")[0].GetProperty("file").GetString());
    }

    [Theory]
    [InlineData("int")]
    [InlineData("System.Int32")]
    public async Task BuiltInTypeSpellingUsesTheSameNamespace(string returnType)
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", Rule.Replace("Infra", "System", StringComparison.Ordinal));
        root.Write("Subject.cs", $"namespace Domain; class Service {{ public {returnType} Read() => 0; }}");
        Assert.Equal(1, (await SolidCli.Run(root, "check", "--solid-principle", "D")).Exit);
    }

    [Theory]
    [InlineData("Domain.Open", "Top.cs")]
    [InlineData("Domain.Repository.Open", "Nested.cs")]
    public async Task DelegateSignaturesHaveTheirOwnSelectableOwner(string owner, string file)
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", Rule);
        root.Write("Top.cs", "namespace Domain; public delegate Infra.Db Open();");
        root.Write("Nested.cs", "namespace Domain; public partial class Repository { public delegate void Open(Infra.Db db); }");
        root.Write("Partial.cs", "namespace Domain; public partial class Repository {}");
        root.Write("Db.cs", "namespace Infra; public class Db {}");

        var rows = await SolidCli.Section(root, "D", "--type", owner, file);
        var evidence = Assert.Single(rows[0].GetProperty("evidence").EnumerateArray());
        Assert.Equal(owner + " uses Infra.Db", evidence.GetProperty("description").GetString());
        Assert.Equal(file, evidence.GetProperty("file").GetString());
        var selectedFile = await SolidCli.Section(root, "D", file);
        Assert.Equal(owner + " uses Infra.Db", Assert.Single(selectedFile[0].GetProperty("evidence").EnumerateArray())
            .GetProperty("description").GetString());
        var justParent = await SolidCli.Section(root, "D", "Partial.cs", "--type", "Repository");
        Assert.Equal("observed", justParent[0].GetProperty("status").GetString());
        var miss = await SolidCli.Run(root, "analyze", "--solid-principle", "D", "--type", "NoSuchDelegate");
        Assert.Equal(2, miss.Exit);
    }

    [Theory]
    [InlineData("public delegate Infra.Db Open();", "violation", 1)]
    [InlineData("public delegate object Open();", "observed", 0)]
    public async Task NamespaceMayContainOnlyDelegates(string declaration, string expected, int exit)
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", Rule);
        root.Write("Contract.cs", "namespace Domain; " + declaration);
        root.Write("Db.cs", "namespace Infra; public class Db {}");
        var rows = await SolidCli.Section(root, "D");
        Assert.Equal(expected, rows[0].GetProperty("status").GetString());
        Assert.Contains("1 selected", rows[0].GetProperty("detail").GetString());
        Assert.Equal(exit, (await SolidCli.Run(root, "check", "--solid-principle", "D")).Exit);
    }

    [Fact]
    public async Task UnmatchedRuleIsInconclusiveForTheWholeRootAndHarmlessInADiff()
    {
        using var root = new TempDirectory();
        root.Write("codemetr.json", Rule.Replace("Domain", "Domian", StringComparison.Ordinal));
        root.Write("Subject.cs", "namespace Domain; class Service {}");
        var rows = await SolidCli.Section(root, "D");
        Assert.Equal("unavailable", rows[0].GetProperty("status").GetString());
        Assert.Contains("0 selected", rows[0].GetProperty("detail").GetString());
        Assert.Equal(2, (await SolidCli.Run(root, "check", "--solid-principle", "D")).Exit);
        Assert.Equal(2, (await SolidCli.Run(root, "check", ".", "--solid-principle", "D")).Exit);
        Assert.Equal(0, (await SolidCli.Run(root, "check", "Subject.cs", "--solid-principle", "D")).Exit);
        var list = root.Write("selected.txt", "Subject.cs");
        Assert.Equal(0, (await SolidCli.Run(root, "check", "--files-from", list, "--solid-principle", "D")).Exit);
    }
}
