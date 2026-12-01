using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp;

internal static class VariantDispatch
{
    internal sealed record Site(string? Identity, string Label, bool Selected, int Offset, SolidEvidence Evidence);

    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations, CancellationToken token) =>
        Summarize(Inspect(declarations, token));

    internal static IEnumerable<Site> Inspect(IEnumerable<SolidDeclaration> declarations, CancellationToken token)
    {
        foreach (var tree in declarations.GroupBy(item => item.Model))
        {
            token.ThrowIfCancellationRequested();
            var errors = new Lazy<TextSpan[]>(() => tree.Key.GetDiagnostics(cancellationToken: token)
                .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
                .Select(diagnostic => diagnostic.Location.SourceSpan).ToArray());
            foreach (var declaration in tree)
            {
                foreach (var node in declaration.Nodes().Where(node => node is SwitchExpressionSyntax or SwitchStatementSyntax))
                    if (InspectSwitch(declaration, node, errors) is { } site) yield return site;
            }
        }
    }

    internal static IReadOnlyList<SolidObservation> Summarize(IEnumerable<Site> sites)
    {
        var groups = sites.GroupBy(item => item.Identity, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal);
        var rows = new List<SolidObservation>();
        foreach (var group in groups)
        {
            var physical = group.GroupBy(site => (site.Evidence.File, site.Offset))
                .Select(same => same.OrderByDescending(site => site.Selected).First())
                .OrderBy(site => site.Evidence.File, StringComparer.Ordinal).ThenBy(site => site.Offset).ToArray();
            var selected = physical.Where(item => item.Selected).ToArray();
            if (selected.Length == 0) continue;
            if (group.Key is null)
                rows.Add(new("Unresolved switch sites", "unavailable", "Governing expression or case pattern could not be bound",
                    selected.Select(item => item.Evidence).ToArray()));
            else if (physical.Length > 1)
                rows.Add(new(group.First().Label, "review", "Repeated variant dispatch in measurable context",
                    physical.Select(item => item.Evidence).ToArray()));
        }
        return rows;
    }

    static Site? InspectSwitch(SolidDeclaration declaration, SyntaxNode node, Lazy<TextSpan[]> errors)
    {
        var model = declaration.Model;
        var expression = node is SwitchExpressionSyntax value ? value.GoverningExpression : ((SwitchStatementSyntax)node).Expression;
        var input = model.GetTypeInfo(expression).Type;
        var evidence = SolidDeclaration.Evidence(node, declaration.Symbol.ToDisplayString());
        var patterns = Labels(node).ToArray();
        if (input is null || input.TypeKind == TypeKind.Error || HasErrors(errors, expression) || patterns.Any(label => HasErrors(errors, label)))
            return new(null, "", declaration.Selected, node.SpanStart, evidence);
        if (input.TypeKind == TypeKind.Enum)
            return new("enum " + Identity(input), "enum " + input.ToDisplayString(), declaration.Selected, node.SpanStart, evidence);

        var types = patterns.Select(pattern => pattern switch
        {
            TypePatternSyntax typed => typed.Type,
            DeclarationPatternSyntax declared => declared.Type,
            _ => null,
        }).OfType<TypeSyntax>().Select(type => model.GetTypeInfo(type).Type).ToArray();
        if (types.Any(type => type is null || type.TypeKind == TypeKind.Error)) return new(null, "", declaration.Selected, node.SpanStart, evidence);
        var distinct = types.OfType<ITypeSymbol>().Distinct<ITypeSymbol>(SymbolEqualityComparer.Default).OrderBy(Identity, StringComparer.Ordinal).ToArray();
        return distinct.Length < 2 ? null : new("types " + string.Join("|", distinct.Select(Identity)),
            "types " + string.Join(", ", distinct.Select(type => type.ToDisplayString()).Order(StringComparer.Ordinal)), declaration.Selected, node.SpanStart, evidence);
    }

    static string Identity(ITypeSymbol type) => type.ContainingAssembly?.Identity + ":" + type.ToDisplayString();

    static bool HasErrors(Lazy<TextSpan[]> errors, SyntaxNode syntax) =>
        errors.Value.Any(span => syntax.Span.IntersectsWith(span));

    static IEnumerable<SyntaxNode> Labels(SyntaxNode node) => node is SwitchExpressionSyntax expression
        ? expression.Arms.Select(arm => arm.Pattern)
        : ((SwitchStatementSyntax)node).Sections.SelectMany(section => section.Labels).Select(label => label switch
        {
            CaseSwitchLabelSyntax constant => (SyntaxNode)constant.Value,
            CasePatternSwitchLabelSyntax pattern => pattern.Pattern,
            _ => null,
        }).OfType<SyntaxNode>();
}
