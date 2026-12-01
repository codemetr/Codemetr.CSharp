using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal sealed record SolidDeclaration(MemberDeclarationSyntax Syntax, INamedTypeSymbol Symbol, SemanticModel Model, bool Selected)
{
    internal string? Context { get; init; }

    internal IEnumerable<SyntaxNode> Nodes() =>
        Syntax.DescendantNodes(node => node == Syntax || node is not (BaseTypeDeclarationSyntax or DelegateDeclarationSyntax));

    internal SolidEvidence At(SyntaxNode node, string description) =>
        Evidence(node, description) with { Context = Context };

    internal static SolidEvidence Evidence(SyntaxNode node, string description) =>
        new(description, node.SyntaxTree.FilePath, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1);

    internal static IReadOnlyList<SolidDeclaration> Collect(CSharpCompilation compilation, AnalysisResult result,
        IReadOnlyCollection<string> excluded, CancellationToken token, IReadOnlyList<SourceDocument>? documents = null, string? typeQuery = null)
    {
        var selected = result.WholeTypes.SelectMany(type => type.Declarations).Where(site => site.Measured)
            .Select(site => (site.File, site.StartOffset)).ToHashSet();
        var files = documents?.Select(document => document.Path).ToHashSet(StringComparer.Ordinal);
        return Collect(compilation, excluded, token).Select(item => item with
        {
            Selected = item.Syntax is DelegateDeclarationSyntax
                ? files?.Contains(item.Syntax.SyntaxTree.FilePath) == true
                    && (typeQuery is null || TypeName.Matches(item.Symbol.Name, item.Symbol.ToDisplayString(), typeQuery, true))
                : selected.Contains((item.Syntax.SyntaxTree.FilePath, item.Syntax.SpanStart))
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
            foreach (var syntax in tree.GetRoot(token).DescendantNodes().OfType<MemberDeclarationSyntax>())
                if (syntax is (BaseTypeDeclarationSyntax and not ExtensionBlockDeclarationSyntax) or DelegateDeclarationSyntax
                    && model.GetDeclaredSymbol(syntax, token) is INamedTypeSymbol symbol)
                    declarations.Add(new(syntax, symbol, model, false));
        }
        return declarations;
    }
}
