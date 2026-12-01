using System.Text.Json;
using Codemetr.CSharp.Tool;

namespace Codemetr.CSharp.Tests;

public sealed class ExampleTests
{
    [Fact]
    public async Task MemberSizeExampleMatchesDocumentedCountsAndOptInVerdict()
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(["check", "--root", ExampleRoot("member-size"),
            "--include-metrics"], new StringReader(""), output, error);
        Assert.Equal(1, exit);
        using var json = JsonDocument.Parse(output.ToString());
        var row = json.RootElement.GetProperty("memberHotspots")[0];
        Assert.Equal("Accumulate(int)", row.GetProperty("member").GetString());
        Assert.Equal(9, row.GetProperty("codeLines").GetInt32());
        Assert.Equal(9, row.GetProperty("statementCount").GetInt32());
        Assert.Equal(1, row.GetProperty("cyclomaticComplexity").GetInt32());
        Assert.Equal(new[] { "memberCodeLines", "memberStatements" },
            json.RootElement.GetProperty("violations").EnumerateArray().Select(v => v.GetProperty("rule").GetString()));
    }

    [Theory]
    [InlineData(null, 30, 22)]
    [InlineData("Copy.cs", 13, 11)]
    public async Task DuplicationExampleMatchesDocumentedScopeAndCounts(string? selected, int eligible, int duplicated)
    {
        var root = ExampleRoot("duplication");
        string[] selection = selected is null ? [] : ["--files-from", "-"];
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await Program.RunAsync(
            ["analyze", "--root", root, "--duplication", .. selection],
            new StringReader(selected ?? ""), output, error);
        Assert.Equal(0, exit);
        using var json = JsonDocument.Parse(output.ToString());
        var report = json.RootElement.GetProperty("duplication");
        var counts = report.GetProperty("lineDuplication");
        Assert.Equal(eligible, counts.GetProperty("eligibleLines").GetInt32());
        Assert.Equal(duplicated, counts.GetProperty("duplicatedLines").GetInt32());
        var group = Assert.Single(report.GetProperty("groups").EnumerateArray());
        Assert.Equal(60, group.GetProperty("tokenCount").GetInt32());
        Assert.Equal(new[] { "Copy.cs", "Original.cs" }, group.GetProperty("occurrences").EnumerateArray()
            .Select(occurrence => occurrence.GetProperty("file").GetString()));
    }

    private static string ExampleRoot(string example)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Codemetr.CSharp.slnx"))) root = root.Parent;
        Assert.NotNull(root);
        return Path.Combine(root.FullName, "examples", example);
    }
}
