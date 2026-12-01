using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal static class RejectedContract
{
    sealed record Rejection(SolidDeclaration Owner, IMethodSymbol Method, ExpressionSyntax Throw);

    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations)
    {
        var bodies = declarations.SelectMany(RejectingBodies).ToArray();
        var rows = new List<SolidObservation>();
        foreach (var body in bodies.Where(item => item.Owner.Selected))
        {
            var contracts = Contracts(body.Method).ToArray();
            var isDefault = contracts.Length == 0 && body.Method.IsVirtual && !body.Method.IsStatic && !body.Method.IsSealed;
            if (contracts.Length == 0 && !isDefault) continue;
            var evidence = (isDefault ? new[] { body.Method } : contracts)
                .Select(symbol => SolidSymbolIdentity.Label(symbol.AssociatedSymbol ?? symbol)).Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal).Select(name => body.Owner.At(body.Throw, name)).ToArray();
            var detail = isDefault ? "Inheritable default always throws System.NotSupportedException; check the stated behavioral contract"
                : "Always throws System.NotSupportedException; check the stated behavioral contract";
            rows.Add(new(SolidSymbolIdentity.Label(body.Method), "review", detail, evidence));
        }
        rows.AddRange(InheritedRejections(declarations, bodies));
        return rows;
    }

    static IEnumerable<Rejection> RejectingBodies(SolidDeclaration declaration)
    {
        foreach (var node in declaration.Nodes())
        {
            var value = ThrownValue(node);
            if (value is not null && IsUnsupported(declaration.Model, value) && Operation(declaration.Model, node) is { } method)
                yield return new(declaration, method, value);
        }
    }

    static IEnumerable<SolidObservation> InheritedRejections(IReadOnlyList<SolidDeclaration> declarations, Rejection[] bodies)
    {
        var inherited = bodies.Where(body => body.Method is { IsStatic: false, IsVirtual: false, IsOverride: false }).ToArray();
        if (inherited.Length == 0) yield break;
        var owners = inherited.Select(body => SolidSymbolIdentity.Type(body.Method.ContainingType.OriginalDefinition)).ToHashSet(StringComparer.Ordinal);
        var byMethod = inherited.ToLookup(body => SolidSymbolIdentity.Member(body.Method), StringComparer.Ordinal);
        foreach (var parts in declarations.Where(item => item.Selected).GroupBy(item => item.Symbol, SymbolEqualityComparer.Default))
        {
            var owner = parts.First().Symbol;
            if (!HasRejectingBase(owner.BaseType, owners)) continue;
            foreach (var (iface, part, site) in NewInterfaces(parts, owner.BaseType!))
            {
                foreach (var contract in iface.GetMembers().OfType<IMethodSymbol>())
                {
                    if (owner.FindImplementationForInterfaceMember(contract) is not IMethodSymbol implementation) continue;
                    if (SymbolEqualityComparer.Default.Equals(implementation.ContainingType, owner)) continue;
                    var name = SolidSymbolIdentity.Label(contract.AssociatedSymbol ?? contract);
                    foreach (var body in BoundBodies(byMethod, implementation))
                        yield return new(SolidSymbolIdentity.Label(owner) + " implements " + name, "review",
                            "Inherited implementation always throws System.NotSupportedException; check the stated behavioral contract",
                            [part.At(site, name), body.Owner.At(body.Throw, SolidSymbolIdentity.Label(body.Method))]);
                }
            }
        }
    }

    static IEnumerable<(INamedTypeSymbol Interface, SolidDeclaration Part, BaseTypeSyntax Site)> NewInterfaces(
        IEnumerable<SolidDeclaration> parts, INamedTypeSymbol parent)
    {
        var seen = parent.AllInterfaces.ToHashSet(SymbolEqualityComparer.Default);
        foreach (var part in parts)
        {
            if (part.Syntax is not TypeDeclarationSyntax { BaseList: { } bases }) continue;
            foreach (var site in bases.Types)
            {
                if (part.Model.GetTypeInfo(site.Type).Type is not INamedTypeSymbol { TypeKind: TypeKind.Interface } direct) continue;
                foreach (var iface in direct.AllInterfaces.Prepend(direct))
                    if (seen.Add(iface)) yield return (iface, part, site);
            }
        }
    }

    static IEnumerable<Rejection> BoundBodies(ILookup<string, Rejection> bodies, IMethodSymbol implementation)
    {
        var trees = implementation.OriginalDefinition.DeclaringSyntaxReferences.Select(site => site.SyntaxTree).ToHashSet();
        return bodies[SolidSymbolIdentity.Member(implementation)].Where(body => trees.Count == 0 || trees.Contains(body.Throw.SyntaxTree))
            .DistinctBy(body => (body.Throw.SyntaxTree.FilePath, body.Throw.SpanStart));
    }

    static bool HasRejectingBase(INamedTypeSymbol? parent, HashSet<string> owners)
    {
        for (; parent is not null; parent = parent.BaseType)
            if (owners.Contains(SolidSymbolIdentity.Type(parent.OriginalDefinition))) return true;
        return false;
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
