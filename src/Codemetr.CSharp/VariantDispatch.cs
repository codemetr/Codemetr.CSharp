using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal static class VariantDispatch
{
    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations)
    {
        var sites = from declaration in declarations
                    from node in declaration.Nodes().Where(node => node is SwitchExpressionSyntax or SwitchStatementSyntax)
                    let key = Key(declaration.Model, node)
                    where key is not null
                    select (key, declaration.Selected, site: SolidDeclaration.Evidence(node, declaration.Symbol.ToDisplayString()));
        return sites.GroupBy(item => item.key!, StringComparer.Ordinal)
            .Where(group => group.Count() > 1 && group.Any(item => item.Selected)).OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new SolidObservation(group.Key, "review", "Repeated variant dispatch in measurable context",
                group.Select(item => item.site).ToArray())).ToArray();
    }

    static string? Key(SemanticModel model, SyntaxNode node)
    {
        var expression = node is SwitchExpressionSyntax value ? value.GoverningExpression : ((SwitchStatementSyntax)node).Expression;
        var input = model.GetTypeInfo(expression).Type;
        if (input?.TypeKind == TypeKind.Enum) return "enum " + input.ToDisplayString();
        var patterns = node is SwitchExpressionSyntax expr ? expr.Arms.Select(arm => arm.Pattern)
            : ((SwitchStatementSyntax)node).Sections.SelectMany(section => section.Labels).OfType<CasePatternSwitchLabelSyntax>().Select(label => label.Pattern);
        var names = patterns.Select(pattern => pattern switch
            {
                TypePatternSyntax typed => typed.Type,
                DeclarationPatternSyntax declared => declared.Type,
                _ => null,
            }).OfType<TypeSyntax>().Select(type => model.GetTypeInfo(type).Type).ToArray();
        if (names.Any(type => type is null || type.TypeKind == TypeKind.Error)) return null;
        var alternatives = names.Select(type => type!.ToDisplayString()).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return alternatives.Length >= 2 ? "types " + string.Join(", ", alternatives) : null;
    }
}
