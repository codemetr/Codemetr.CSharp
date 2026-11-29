using System.Text.Json;
using Codemetr.CSharp.Tool;

namespace Codemetr.CSharp.Tests;

public sealed class DuplicationLineTests
{
    const string FocusedCode = """
        using System;
        One(); // Same first call

        // Standalone comment inside the reported clone range
        #if HIDDEN
        Hidden();
        #endif
        Two();
        UniqueThird();
        UniqueFourth();
        """;

    const string Original = "One();\nTwo();";

    [Fact]
    public void CountsComparisonTokenLinesAndWeightsTheAggregate()
    {
        var result = DuplicationAnalyzer.Analyze(
            [new("A.cs", FocusedCode), new("B.cs", Original), new("Clean.cs", "Alone();")], minimumTokens: 8);

        Assert.Equal(200.0 / 3, result.FilePercentage!.Value, 8);
        Assert.Equal(["A.cs"], result.InactiveFiles);
        var report = JsonSerializer.SerializeToElement(result, CodemetrJson.Options);
        AssertLines(report, 7, 4, 400.0 / 7);
        AssertLines(report.GetProperty("files")[0], 4, 2, 50);
        AssertLines(report.GetProperty("files")[1], 2, 2, 100);
        AssertLines(report.GetProperty("files")[2], 1, 0, 0);
    }

    [Fact]
    public void OverlappingGroupsAndSameLineOccurrencesDoNotDoubleCount()
    {
        var result = DuplicationAnalyzer.Analyze(
            [new("A.cs", "One();\nTwo();\nThree();"), new("B.cs", Original), new("C.cs", "Two();\nThree();")],
            ["A.cs"], minimumTokens: 8);
        Assert.Equal(2, result.Groups.Count);
        Assert.Equal(2, Assert.Single(result.Files).OccurrenceCount);
        AssertLines(JsonSerializer.SerializeToElement(result, CodemetrJson.Options), 3, 3, 100);

        var sameLine = DuplicationAnalyzer.Analyze([new("Line.cs", "One(); Two(); Separate(); One(); Two();")], minimumTokens: 8);
        Assert.Equal(2, Assert.Single(sameLine.Files).OccurrenceCount);
        AssertLines(JsonSerializer.SerializeToElement(sameLine, CodemetrJson.Options), 1, 1, 100);
    }

    [Fact]
    public void MultilineTokensOccupyTheirPhysicalLinesAndSyntaxPruningSkipsAttributes()
    {
        const string literal = """"
            Say("""
                First

                Last
                """);
            """";
        var multiline = DuplicationAnalyzer.Analyze(
            [new("First.cs", literal), new("Second.cs", literal.Replace("First", "Other"))],
            ["First.cs"], minimumTokens: 5);
        Assert.Single(multiline.Groups);
        AssertLines(JsonSerializer.SerializeToElement(multiline, CodemetrJson.Options), 5, 5, 100);

        var clean = DuplicationAnalyzer.Analyze([new("Attr.cs", "[Obsolete]\nclass Sample\n{\n}")]);
        AssertLines(JsonSerializer.SerializeToElement(clean, CodemetrJson.Options), 3, 0, 0);
    }

    [Fact]
    public void UnavailablePercentageHasExplicitNullAndBothCountsAreZero()
    {
        SourceDocument[] documents = [new("Ignored.cs", "using System; // no comparison token"), new("Broken.cs", "class Broken {")];
        foreach (var selection in new[] { null, Array.Empty<string>(), new[] { "Broken.cs" } })
        {
            var result = DuplicationAnalyzer.Analyze(documents, selection);
            var report = JsonSerializer.SerializeToElement(result, CodemetrJson.Options);
            AssertLines(report, 0, 0, null);
            foreach (var file in report.GetProperty("files").EnumerateArray())
                AssertLines(file, 0, 0, null);
        }

        var legacy = new FileDuplication("Prior.cs", 1);
        Assert.Equal(("Prior.cs", 1), (legacy.File, legacy.OccurrenceCount));
        var priorReport = new DuplicationResult("repository", 50, 1, [legacy], [], [], []);
        Assert.Equal(100, priorReport.FilePercentage);
    }

    [Fact]
    public async Task CliShowsFocusedTotalsInBothFormatsAndPreservesTheOptOut()
    {
        using var directory = new TempDirectory();
        directory.Write("A.cs", FocusedCode);
        directory.Write("B.cs", Original);
        var args = new[] { "analyze", "--root", directory.Path, "--files-from", "-", "--duplication", "--duplication-min-tokens", "8" };
        var json = await Run("A.cs\n", args);
        using var output = JsonDocument.Parse(json);
        var duplication = output.RootElement.GetProperty("duplication");
        AssertLines(duplication, 4, 2, 50);
        AssertLines(Assert.Single(duplication.GetProperty("files").EnumerateArray()), 4, 2, 50);
        Assert.Equal("B.cs", duplication.GetProperty("groups")[0].GetProperty("occurrences")[1].GetProperty("file").GetString());
        Assert.Equal(json, await Run("A.cs\n", args));

        var text = await Run("A.cs\n", [.. args, "--format", "text"]);
        Assert.Contains("Duplicated code lines: 2/4 (50.00%)", text);
        Assert.Contains("A.cs: 1 occurrence(s), 2/4 duplicated code lines (50.00%)", text);
        var emptyText = await Run("", [.. args, "--format", "text"]);
        Assert.Contains("Duplicated code lines: 0/0 (unavailable)", emptyText);

        using var optOut = JsonDocument.Parse(await Run("", ["analyze", "--root", directory.Path]));
        Assert.False(optOut.RootElement.TryGetProperty("duplication", out _));
    }

    static void AssertLines(JsonElement parent, int eligible, int duplicated, double? percentage)
    {
        var lines = parent.GetProperty("lineDuplication");
        Assert.Equal(eligible, lines.GetProperty("eligibleLines").GetInt64());
        Assert.Equal(duplicated, lines.GetProperty("duplicatedLines").GetInt64());
        var value = lines.GetProperty("percentage");
        if (percentage is { } expected)
            Assert.Equal(expected, value.GetDouble(), 8);
        else
            Assert.Equal(JsonValueKind.Null, value.ValueKind);
    }

    static async Task<string> Run(string stdin, string[] args)
    {
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var exit = await Program.RunAsync(args, new StringReader(stdin), output, errors);
        Assert.True(exit == 0, errors.ToString());
        return output.ToString();
    }
}
