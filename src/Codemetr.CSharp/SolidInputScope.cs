using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

/// <summary>Declarations selected within a binding context and evidence about its coverage.</summary>
internal sealed record SolidInputScope(IReadOnlyList<SolidDeclaration> Declarations, SolidCoverage Coverage)
{
    internal string[] ConflictingAssemblies { get; init; } = [];

    static StringComparer Paths => OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    internal static SolidInputScope Source(CSharpCompilation compilation, IReadOnlyList<SourceDocument> documents, AnalysisResult result,
        IReadOnlyCollection<string> excluded, string? query, CancellationToken token)
    {
        var declarations = SolidDeclaration.Collect(compilation, result, excluded, token, documents, query);
        var selectedTypes = declarations.Where(item => item.Selected).Select(item => item.Symbol)
            .Distinct(SymbolEqualityComparer.Default).Count();
        var missing = result.ParseErrors.Select(error => error.File).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        var completeness = result.Completeness!;
        var coverage = new SolidCoverage("source", [], documents.Count, documents.Count - missing.Length,
            missing.Length == 0 ? selectedTypes : null, selectedTypes, completeness.CompilationErrorCount, missing,
            completeness.UnmeasuredPartialDeclarations.Select(site => site.File).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
            completeness.ContextFilesWithLimits.Where(limit => limit.HasInactiveCode).Select(limit => limit.File).ToArray(),
            ["The source compilation uses platform references and synthetic global usings."])
        {
            UnparsedFiles = missing.Concat(completeness.ContextFilesWithLimits.Where(limit => limit.HasSyntaxErrors)
                .Select(limit => limit.File)).Distinct(Paths).Order(StringComparer.Ordinal).ToArray()
        };
        return new(declarations, coverage);
    }

    internal static SolidInputScope Projects(IEnumerable<SolidProjectInput> projects, IReadOnlyList<SourceDocument> documents,
        IReadOnlyCollection<string> excluded, string? query, CancellationToken token)
    {
        var paths = documents.Select(doc => doc.Path).ToHashSet(Paths);
        var covered = new HashSet<string>(Paths);
        var inputs = new List<string>();
        var declarations = new List<SolidDeclaration>();
        var partials = new SortedSet<string>(StringComparer.Ordinal);
        var unparsed = new SortedSet<string>(StringComparer.Ordinal);
        var errors = 0;
        var types = 0;
        var builds = projects.DistinctBy(input => input.Compilation).ToArray();
        foreach (var (name, project) in builds)
        {
            inputs.Add(name);
            errors += project.GetDiagnostics(token).Count(d => d.Severity == DiagnosticSeverity.Error);
            var failed = project.SyntaxTrees.Where(tree => tree.GetDiagnostics(token).Any(d => d.Severity == DiagnosticSeverity.Error))
                .Select(tree => tree.FilePath).ToHashSet(Paths);
            unparsed.UnionWith(failed);
            covered.UnionWith(project.SyntaxTrees.Select(tree => tree.FilePath).Where(paths.Contains).Except(failed, Paths));
            var parts = Select(project, name, paths, excluded, query, token);
            declarations.AddRange(parts);
            var selected = parts.Where(item => item.Selected).ToArray();
            types += selected.Select(item => item.Symbol).Distinct(SymbolEqualityComparer.Default).Count();
            partials.UnionWith(UnmeasuredParts(selected));
        }
        var missing = paths.Except(covered, Paths).Order(StringComparer.Ordinal).ToArray();
        return new(declarations, new("project", inputs, paths.Count, covered.Count, missing.Length == 0 ? types : null,
            types, errors, missing, partials.ToArray(), [],
            ["Covers the supplied compiler configurations; external projects, other targets and in-memory generator output may be absent."]) { UnparsedFiles = unparsed.ToArray() })
        {
            ConflictingAssemblies = builds.GroupBy(input => input.Compilation.Assembly.Identity)
                .Where(group => group.Count() > 1).Select(group => group.Key.ToString()).Order(StringComparer.Ordinal).ToArray()
        };
    }

    static SolidDeclaration[] Select(CSharpCompilation project, string name, HashSet<string> paths,
        IReadOnlyCollection<string> excluded, string? query, CancellationToken token)
    {
        var declarations = SolidDeclaration.Collect(project, excluded, token)
            .Where(item => paths.Contains(item.Syntax.SyntaxTree.FilePath)
                || !item.Syntax.SyntaxTree.FilePath.StartsWith("../", StringComparison.Ordinal)).ToArray();
        var symbols = declarations.Where(item => paths.Contains(item.Syntax.SyntaxTree.FilePath)
                && (query is null || TypeName.Matches(item.Symbol.Name, item.Symbol.ToDisplayString(), query, true)))
            .Select(item => item.Symbol).ToHashSet(SymbolEqualityComparer.Default);
        return declarations.Select(item => item with { Selected = symbols.Contains(item.Symbol), Context = name }).ToArray();
    }

    static IEnumerable<string> UnmeasuredParts(SolidDeclaration[] selected)
    {
        var measured = selected.Select(item => (item.Syntax.SyntaxTree, item.Syntax.Span)).ToHashSet();
        return selected.Select(item => item.Symbol).Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
            .SelectMany(symbol => symbol.DeclaringSyntaxReferences)
            .Where(site => !measured.Contains((site.SyntaxTree, site.Span))).Select(site => site.SyntaxTree.FilePath);
    }
}
