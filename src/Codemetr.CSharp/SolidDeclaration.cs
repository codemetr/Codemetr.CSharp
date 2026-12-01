using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal sealed record SolidDeclaration(BaseTypeDeclarationSyntax Syntax, INamedTypeSymbol Symbol, SemanticModel Model, bool Selected)
{
    internal IEnumerable<SyntaxNode> Nodes() => Syntax.DescendantNodes(node => node == Syntax || node is not BaseTypeDeclarationSyntax);

    internal static SolidEvidence Evidence(SyntaxNode node, string description) =>
        new(description, node.SyntaxTree.FilePath, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1);

    internal static IReadOnlyList<SolidDeclaration> Collect(CSharpCompilation compilation, AnalysisResult result,
        IReadOnlyCollection<string> excluded, CancellationToken token)
    {
        var selected = result.WholeTypes.SelectMany(type => type.Declarations).Where(site => site.Measured)
            .Select(site => (site.File, site.StartOffset)).ToHashSet();
        if (selected.Count == 0) return [];
        return Collect(compilation, excluded, token).Select(item => item with
        {
            Selected = selected.Contains((item.Syntax.SyntaxTree.FilePath, item.Syntax.SpanStart))
        }).ToArray();
    }

    internal static IReadOnlyList<SolidDeclaration> Collect(CSharpCompilation compilation,
        IReadOnlyCollection<string> excluded, CancellationToken token)
    {
        var declarations = new List<SolidDeclaration>();
        foreach (var tree in compilation.SyntaxTrees.OrderBy(tree => tree.FilePath, StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            if (SourceCollector.IsInSkippedDirectory(tree.FilePath) || tree.GetDiagnostics(token).Any(d => d.Severity == DiagnosticSeverity.Error)) continue;
            if (SourceCollector.IsNeverMeasured(new SourceDocument(tree.FilePath, tree.GetText(token).ToString()), excluded)) continue;
            var model = compilation.GetSemanticModel(tree);
            foreach (var syntax in tree.GetRoot(token).DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
                if (syntax is not ExtensionBlockDeclarationSyntax && model.GetDeclaredSymbol(syntax, token) is { } symbol)
                    declarations.Add(new(syntax, symbol, model, false));
        }
        return declarations;
    }
}
