namespace Codemetr.CSharp.Tests;

public sealed class DuplicationComparisonTests
{
    const string Calls = "One();\nTwo();";

    [Fact]
    public void InsertingLinesBeforeAndWithinACloneDoesNotCreateDuplicateLineChanges()
    {
        SourceDocument[] before = [new("A.cs", Calls + "\nOther();"), new("B.cs", Calls)];
        SourceDocument[] after = [new("A.cs", "// Header\r\nOne();\r\n\r\n// Inside\r\nTwo();\r\nOther();"), new("B.cs", Calls)];

        var result = DuplicationAnalyzer.Compare(before, after, minimumTokens: 8);

        Assert.Equal(4, result.Before.DuplicatedLines);
        Assert.Equal(result.Before, result.After);
        Assert.Empty(result.Files);
        Assert.Empty(result.UncomparedFiles);
    }

    [Fact]
    public void ANewCounterpartMarksUnchangedCodeAndSkipsHolesInsideCloneRanges()
    {
        var original = new SourceDocument("A.cs", "using System;\nOne();\n\n// Inside\nTwo();\nOther();");

        var result = DuplicationAnalyzer.Compare([original], [new("B.cs", Calls), original], minimumTokens: 8);

        Assert.Equal(0, result.Before.DuplicatedLines);
        Assert.Equal(4, result.After.DuplicatedLines);
        Assert.Collection(result.Files,
            originalFile => AssertChange(originalFile, "A.cs", [2, 5], []),
            counterpart => AssertChange(counterpart, "B.cs", [1, 2], []));
    }

    [Fact]
    public void ReportsChangedAndRemovedCloneLinesEvenWhenOverallCountsStayEqual()
    {
        var replacement = new SourceDocument("C.cs", "Four();\nFive();");
        SourceDocument[] before = [new("A.cs", Calls + "\nThree();"), new("B.cs", Calls), replacement];
        SourceDocument[] after = [new("A.cs", "One();\nFour();\nFive();"), replacement];

        var result = DuplicationAnalyzer.Compare(before, after, minimumTokens: 8);

        Assert.Equal(4, result.Before.DuplicatedLines);
        Assert.Equal(4, result.After.DuplicatedLines);
        Assert.Collection(result.Files,
            changed => AssertChange(changed, "A.cs", [2, 3], [1, 2]),
            removed => AssertChange(removed, "B.cs", [], [1, 2]),
            propagated => AssertChange(propagated, "C.cs", [1, 2], []));
    }

    [Fact]
    public void LargeChangedFilesWithUnknownCorrespondenceAreExplicitlyUncompared()
    {
        var unchanged = new SourceDocument("B.cs", Calls);
        var before = "Before();\n" + CommentLines("Before") + Calls + "\nOld();";
        var after = "After();\n" + CommentLines("After") + Calls + "\nNew();";

        var result = DuplicationAnalyzer.Compare([new("A.cs", before), unchanged],
            [new("A.cs", after), unchanged], minimumTokens: 8);

        Assert.Equal(4, result.Before.DuplicatedLines);
        Assert.Equal(result.Before, result.After);
        Assert.Empty(result.Files);
        Assert.Equal(["A.cs"], result.UncomparedFiles);
    }

    [Fact]
    public void AFileWithInvalidSyntaxDoesNotShowItsPriorLinesAsRemoved()
    {
        var result = DuplicationAnalyzer.Compare([new("A.cs", Calls), new("B.cs", Calls)],
            [new("A.cs", "class Broken {"), new("B.cs", Calls)], minimumTokens: 8);

        Assert.Equal(["A.cs"], result.UncomparedFiles);
        Assert.DoesNotContain(result.Files, file => file.File == "A.cs");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepeatedLineIsUncomparedWhenItsDuplicateStatusDependsOnAlignment(bool reverse)
    {
        SourceDocument[] original = [new("A.cs", Calls), new("B.cs", Calls)];
        SourceDocument[] inserted = [new("A.cs", "One();\n" + Calls), original[1]];

        var result = DuplicationAnalyzer.Compare(reverse ? inserted : original, reverse ? original : inserted, minimumTokens: 8);

        Assert.Equal(4, result.Before.DuplicatedLines);
        Assert.Equal(4, result.After.DuplicatedLines);
        Assert.Empty(result.Files);
        Assert.Equal(["A.cs"], result.UncomparedFiles);
    }

    [Fact]
    public void RepeatedContextDoesNotHideCertainDuplicateChanges()
    {
        var counterpart = new SourceDocument("B.cs", Calls);
        SourceDocument[] before = [new("A.cs", "// Repeat\n" + Calls + "\nOld();"), counterpart];
        SourceDocument[] after = [new("A.cs", "// Repeat\n// Repeat\n" + Calls + "\nNew();\nNext();\nLast();"),
            counterpart, new("C.cs", "Next();\nLast();")];

        var result = DuplicationAnalyzer.Compare(before, after, minimumTokens: 8);

        Assert.Empty(result.UncomparedFiles);
        Assert.Collection(result.Files,
            changed => AssertChange(changed, "A.cs", [6, 7], []),
            inserted => AssertChange(inserted, "C.cs", [1, 2], []));
    }

    [Fact]
    public void TextIdenticalFilesKeepExactPositionsWhenCloneCounterpartsChange()
    {
        var unchanged = new SourceDocument("A.cs", "One();\nTwo();\nFour();\nFive();");
        SourceDocument[] before = [unchanged, new("B.cs", Calls)];
        SourceDocument[] after = [unchanged, new("C.cs", "Four();\nFive();")];

        var result = DuplicationAnalyzer.Compare(before, after, minimumTokens: 8);

        Assert.Empty(result.UncomparedFiles);
        Assert.Collection(result.Files,
            changed => AssertChange(changed, "A.cs", [3, 4], [1, 2]),
            removed => AssertChange(removed, "B.cs", [], [1, 2]),
            inserted => AssertChange(inserted, "C.cs", [1, 2], []));
    }

    static string CommentLines(string prefix) => string.Concat(Enumerable.Range(0, 1200).Select(index => $"// {prefix} {index}\n"));

    static void AssertChange(DuplicationFileChange change, string file, int[] added, int[] removed)
    {
        Assert.Equal(file, change.File);
        Assert.Equal(added, change.AddedLines);
        Assert.Equal(removed, change.RemovedLines);
    }
}
