using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal static class RejectedContract
{
    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations)
    {
        var rows = new List<SolidObservation>();
        foreach (var declaration in declarations.Where(item => item.Selected))
        {
            foreach (var node in declaration.Nodes())
            {
                var value = ThrownValue(node);
                if (value is null || !IsUnsupported(declaration.Model, value)) continue;
                if (Operation(declaration.Model, node) is not { } method) continue;
                var contracts = Contracts(method).ToArray();
                var isDefault = contracts.Length == 0 && method.IsVirtual && !method.IsStatic && !method.IsSealed;
                if (contracts.Length == 0 && !isDefault) continue;
                var evidence = (isDefault ? new[] { method } : contracts)
                    .Select(symbol => (symbol.AssociatedSymbol ?? symbol).ToDisplayString()).Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal).Select(name => SolidDeclaration.Evidence(value, name)).ToArray();
                var detail = isDefault ? "Inheritable default always throws System.NotSupportedException; check the stated behavioral contract"
                    : "Always throws System.NotSupportedException; check the stated behavioral contract";
                rows.Add(new(method.ToDisplayString(), "review", detail, evidence));
            }
        }
        return rows;
    }

    static ExpressionSyntax? ThrownValue(SyntaxNode node) => node switch
    {
        MethodDeclarationSyntax method => DirectThrow(method.Body, method.ExpressionBody),
        AccessorDeclarationSyntax accessor => DirectThrow(accessor.Body, accessor.ExpressionBody),
        PropertyDeclarationSyntax property => DirectThrow(null, property.ExpressionBody),
        IndexerDeclarationSyntax indexer => DirectThrow(null, indexer.ExpressionBody),
        _ => null,
    };

    static ExpressionSyntax? DirectThrow(BlockSyntax? body, ArrowExpressionClauseSyntax? arrow) =>
        body?.Statements is [ThrowStatementSyntax statement] ? statement.Expression
            : (arrow?.Expression as ThrowExpressionSyntax)?.Expression;

    static bool IsUnsupported(SemanticModel model, ExpressionSyntax value) =>
        value is BaseObjectCreationExpressionSyntax && model.GetTypeInfo(value).Type is { } type
        && type.ToDisplayString() == "System.NotSupportedException" && !type.Locations.Any(site => site.IsInSource);

    static IMethodSymbol? Operation(SemanticModel model, SyntaxNode node) => model.GetDeclaredSymbol(node) switch
    {
        IPropertySymbol property => property.GetMethod,
        IMethodSymbol method => method,
        _ => null,
    };

    static IEnumerable<IMethodSymbol> Contracts(IMethodSymbol method)
    {
        if (method.OverriddenMethod is { } parent) yield return parent;
        foreach (var iface in method.ContainingType.AllInterfaces)
            foreach (var member in iface.GetMembers().OfType<IMethodSymbol>())
                if (SymbolEqualityComparer.Default.Equals(method, method.ContainingType.FindImplementationForInterfaceMember(member)))
                    yield return member;
    }
}
