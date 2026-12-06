using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp;

/// <summary>Measures syntax-based code duplication without compiling the comparison corpus.</summary>
public static class DuplicationAnalyzer
{
    /// <summary>Minimum length of a clone when no override is supplied.</summary>
    public const int DefaultMinimumTokens = 50;

    /// <summary>Reports clones in the supplied corpus, optionally focused on a subset of its paths.</summary>
    /// <param name="documents">Eligible C# source documents. The first document for each ordinal path is used.</param>
    /// <param name="selectedFiles">Paths to report, or null for every supplied document. Counterparts anywhere in the corpus participate.</param>
    /// <param name="minimumTokens">The positive minimum normalized token count for a block.</param>
    /// <param name="cancellationToken">Cancels parsing, matching and line counting.</param>
    public static DuplicationResult Analyze(IReadOnlyList<SourceDocument> documents, IEnumerable<string>? selectedFiles = null,
        int minimumTokens = DefaultMinimumTokens, CancellationToken cancellationToken = default) =>
        AnalyzeCore(documents, selectedFiles, minimumTokens, cancellationToken);

    /// <summary>Compares duplicate line positions across two complete corpora at their ordinal relative paths.</summary>
    public static DuplicationComparison Compare(IReadOnlyList<SourceDocument> before, IReadOnlyList<SourceDocument> after,
        int minimumTokens = DefaultMinimumTokens, CancellationToken cancellationToken = default)
    {
        var prior = Capture(before, minimumTokens, cancellationToken);
        var current = Capture(after, minimumTokens, cancellationToken);
        return DuplicationLineComparison.Measure(prior, current, cancellationToken);
    }

    static DuplicationSnapshot Capture(IReadOnlyList<SourceDocument> documents, int minimumTokens, CancellationToken cancellationToken)
    {
        var lines = new Dictionary<string, DuplicatedSourceLines>(StringComparer.Ordinal);
        var result = AnalyzeCore(documents, null, minimumTokens, cancellationToken, lines);
        return new DuplicationSnapshot(result.LineDuplication, result.UnparsedFiles, lines);
    }

    static DuplicationResult AnalyzeCore(IReadOnlyList<SourceDocument> documents, IEnumerable<string>? selectedFiles,
        int minimumTokens, CancellationToken cancellationToken, Dictionary<string, DuplicatedSourceLines>? capture = null)
    {
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumTokens);
        cancellationToken.ThrowIfCancellationRequested();
        var selected = selectedFiles?.ToHashSet(StringComparer.Ordinal);
        var scope = selected is null ? "repository" : "selection";
        if (selected?.Count == 0) return new DuplicationResult(scope, minimumTokens, 0, [], [], [], []);

        var corpus = Read(documents, cancellationToken);
        var files = Enumerable.Range(0, corpus.Sources.Count)
            .Where(index => selected is null || selected.Contains(corpus.Sources[index].Path)).ToArray();
        var matches = files.Length == 0 ? [] : CloneMatcher.Find(corpus.Sources, minimumTokens, selected, cancellationToken);
        var intervals = matches.SelectMany(match => match.Positions.Select(position => (position.File, position.Start, match.TokenCount)))
            .ToLookup(position => position.File, position => (position.Start, position.TokenCount));
        var rows = files.Select(index => MeasureFile(corpus.Sources[index], intervals[index], cancellationToken, capture)).ToArray();
        return new DuplicationResult(scope, minimumTokens, corpus.Sources.Count, rows,
            matches.Select(match => match.Locate(corpus.Sources)).ToArray(), corpus.Unparsed, corpus.Inactive)
        {
            LineDuplication = new DuplicationLineMetrics(rows.Sum(row => row.LineDuplication.EligibleLines),
                rows.Sum(row => row.LineDuplication.DuplicatedLines)),
        };
    }

    static FileDuplication MeasureFile(DuplicationSource source, IEnumerable<(int Start, int TokenCount)> matches,
        CancellationToken cancellationToken, Dictionary<string, DuplicatedSourceLines>? capture)
    {
        List<int>? positions = capture is null ? null : [];
        var measurement = DuplicationLineCounter.Measure(source, matches, cancellationToken, positions);
        if (positions is { Count: > 0 })
            capture!.Add(source.Path, new DuplicatedSourceLines(source.Lines, positions));
        return measurement;
    }

    static Corpus Read(IReadOnlyList<SourceDocument> documents, CancellationToken cancellationToken)
    {
        var corpus = new Corpus();
        var vocabulary = new Dictionary<(int Kind, string? Text), int>();
        foreach (var document in documents.DistinctBy(document => document.Path, StringComparer.Ordinal).OrderBy(document => document.Path, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tree = CodeAnalyzer.Parse(document, cancellationToken);
            if (tree.GetRoot(cancellationToken).DescendantTrivia().Any(trivia => trivia.IsKind(SyntaxKind.DisabledTextTrivia)
                && !string.IsNullOrWhiteSpace(trivia.ToString())))
                corpus.Inactive.Add(document.Path);
            if (tree.GetDiagnostics(cancellationToken).Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
                corpus.Unparsed.Add(document.Path);
            else
                corpus.Sources.Add(DuplicationSource.Read(tree, vocabulary, cancellationToken));
        }

        return corpus;
    }

    sealed class Corpus
    {
        internal List<DuplicationSource> Sources { get; } = [];
        internal List<string> Unparsed { get; } = [];
        internal List<string> Inactive { get; } = [];
    }
}
