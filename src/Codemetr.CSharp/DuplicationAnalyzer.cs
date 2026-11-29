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
    /// <param name="cancellationToken">Cancels parsing and matching.</param>
    public static DuplicationResult Analyze(IReadOnlyList<SourceDocument> documents, IEnumerable<string>? selectedFiles = null,
        int minimumTokens = DefaultMinimumTokens, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documents);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumTokens);
        cancellationToken.ThrowIfCancellationRequested();
        var selected = selectedFiles?.ToHashSet(StringComparer.Ordinal);
        var scope = selected is null ? "repository" : "selection";
        if (selected?.Count == 0) return new DuplicationResult(scope, minimumTokens, 0, [], [], [], []);

        var corpus = Read(documents, cancellationToken);
        var files = corpus.Sources.Where(source => selected is null || selected.Contains(source.Path)).Select(source => source.Path).ToArray();
        var groups = files.Length == 0 ? [] : CloneMatcher.Find(corpus.Sources, minimumTokens, selected, cancellationToken);
        var counts = groups.SelectMany(group => group.Occurrences).CountBy(occurrence => occurrence.File, StringComparer.Ordinal)
            .ToDictionary(StringComparer.Ordinal);
        return new DuplicationResult(scope, minimumTokens, corpus.Sources.Count,
            files.Select(file => new FileDuplication(file, counts.GetValueOrDefault(file))).ToArray(),
            groups, corpus.Unparsed, corpus.Inactive);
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
