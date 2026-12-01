using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp;

/// <summary>Group dispatch sites across evaluated compilations using their assembly identities.</summary>
internal static class ProjectDispatch
{
    internal static IReadOnlyList<SolidObservation> Measure(IEnumerable<CSharpCompilation> projects, IReadOnlyList<SourceDocument> documents,
        string? query, IReadOnlyCollection<string> excluded, AnalysisResult sourceResult, CancellationToken token)
    {
        var paths = documents.Select(doc => doc.Path).ToHashSet(StringComparer.Ordinal);
        var sites = new List<VariantDispatch.Site>();
        var matched = sourceResult.Types.Count > 0;
        foreach (var project in projects)
        {
            var declarations = SolidDeclaration.Collect(project, excluded, token)
                .Where(item => !item.Syntax.SyntaxTree.FilePath.StartsWith("../", StringComparison.Ordinal)).ToArray();
            var symbols = declarations.Where(item => paths.Contains(item.Syntax.SyntaxTree.FilePath)
                    && (query is null || TypeName.Matches(item.Symbol.Name, item.Symbol.ToDisplayString(), query, true)))
                .Select(item => item.Symbol).ToHashSet(SymbolEqualityComparer.Default);
            matched |= symbols.Count > 0;
            sites.AddRange(VariantDispatch.Inspect(declarations.Select(item => item with { Selected = symbols.Contains(item.Symbol) }), token));
        }
        if (query is not null && !matched && paths.Count > 0 && sourceResult.ParseErrors.Count == 0)
            throw new InvalidDataException($"No analysed type matches '{query}'");
        return VariantDispatch.Summarize(sites);
    }
}
