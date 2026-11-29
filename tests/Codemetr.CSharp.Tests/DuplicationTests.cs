using System.Text.Json;

namespace Codemetr.CSharp.Tests;

public sealed class DuplicationTests
{
    [Fact]
    public void SameFileCopiesOnOneLineKeepDistinctCoordinates()
    {
        var body = string.Concat(Enumerable.Range(0, 13).Select(index => $"Call{index}();"));
        var source = $"class C {{ void First() {{ {body} }} void Second() {{ {body} }} }}";
        var result = DuplicationAnalyzer.Analyze([new SourceDocument("A.cs", source)]);

        var group = Assert.Single(result.Groups);
        var (first, second) = (group.Occurrences[0], group.Occurrences[1]);
        Assert.Equal(2, group.Occurrences.Count);
        Assert.Equal(2, Assert.Single(result.Files).OccurrenceCount);
        Assert.Equal(1, first.StartLine);
        Assert.Equal(1, second.StartLine);
        Assert.Equal(source.IndexOf("First(", StringComparison.Ordinal) + "First".Length + 1, first.StartColumn);
        Assert.Equal(source.IndexOf("Second(", StringComparison.Ordinal) + "Second".Length + 1, second.StartColumn);
        Assert.True(first.EndColumn < second.StartColumn);
    }

    [Fact]
    public void OverlappingAndCrossFileBoundaryWindowsDoNotCount()
    {
        var source = new SourceDocument("A.cs", $"class A {{ void Run() {{ {string.Concat(Enumerable.Repeat("Tick();", 15))} }} }}");
        Assert.Empty(DuplicationAnalyzer.Analyze([source]).Groups);
        Assert.Empty(DuplicationAnalyzer.Analyze([source], minimumTokens: int.MaxValue).Groups);

        SourceDocument[] separateFiles = Enumerable.Range(0, 4)
            .Select(index => new SourceDocument($"{index}.cs", "M(); N(); O();")).ToArray();
        Assert.Empty(DuplicationAnalyzer.Analyze(separateFiles, minimumTokens: 13).Groups);
    }

    [Fact]
    public void LiteralValuesAreIgnoredButIdentifiersOperatorsAndLiteralKindsArePreserved()
    {
        const string source = """Print("hello", 'a', 1 + 2);""";
        const string copy = """Print("world", 'z', 3 + 4);""";
        const string renamed = """Write("hello", 'a', 1 + 2);""";
        const string otherOperation = """Print("hello", 'a', 1 - 2);""";
        const string otherKind = """Print("hello", "alpha", 1 + 2);""";
        SourceDocument[] documents = [new("A.cs", source), new("B.cs", copy), new("C.cs", renamed),
            new("D.cs", otherOperation), new("E.cs", otherKind)];
        var result = DuplicationAnalyzer.Analyze(documents, minimumTokens: 11);
        var group = Assert.Single(result.Groups);
        Assert.Equal(11, group.TokenCount);
        Assert.Equal(["A.cs", "B.cs"], group.Occurrences.Select(item => item.File));
    }

    [Fact]
    public void CorpusOrderAndRepeatedPathsDoNotChangeTheResult()
    {
        var documents = new[] { new SourceDocument("Z.cs", "One(); Two();"),
            new SourceDocument("A.cs", "One(); Two();"), new SourceDocument("M.cs", "Three();") };
        var ordered = DuplicationAnalyzer.Analyze(documents, minimumTokens: 8);
        var reordered = DuplicationAnalyzer.Analyze([.. documents.Reverse(), documents[0]], minimumTokens: 8);
        Assert.Equal(JsonSerializer.Serialize(ordered), JsonSerializer.Serialize(reordered));

        var focused = DuplicationAnalyzer.Analyze(documents, ["a.cs"], minimumTokens: 8);
        Assert.Empty(focused.Files);
        Assert.Empty(focused.Groups);
        Assert.Null(focused.FilePercentage);
    }

    [Fact]
    public void CancellationAndInvalidThresholdAreSurfaced()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        Assert.Throws<OperationCanceledException>(() => DuplicationAnalyzer.Analyze([], cancellationToken: cancel.Token));
        Assert.Throws<ArgumentOutOfRangeException>(() => DuplicationAnalyzer.Analyze([], minimumTokens: -1));
    }
}
