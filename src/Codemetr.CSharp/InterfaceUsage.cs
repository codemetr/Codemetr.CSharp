using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Codemetr.CSharp;

internal static class InterfaceUsage
{
    sealed record Use(ISymbol Member, SolidDeclaration Client, SolidEvidence Site);

    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations)
    {
        var uses = declarations.SelectMany(References).ToLookup(use => use.Member.ContainingType, SymbolEqualityComparer.Default);
        var interfaces = declarations.Where(item => item.Symbol.TypeKind == TypeKind.Interface)
            .GroupBy(item => item.Symbol.ToDisplayString(), StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal);
        var rows = new List<SolidObservation>();
        foreach (var iface in interfaces)
        {
            var symbol = iface.First().Symbol;
            var files = iface.Select(part => part.Syntax.SyntaxTree).ToHashSet();
            var members = symbol.GetMembers().Where(member => Eligible(member) && member.Locations.Any(site =>
                site.SourceTree is { } tree && files.Contains(tree))).ToHashSet(SymbolEqualityComparer.Default);
            var accesses = uses[symbol].Where(use => members.Contains(use.Member)).ToArray();
            if (iface.Any(part => part.Selected) || accesses.Any(use => use.Client.Selected))
                rows.Add(Matrix(iface.Key, members, accesses));
        }
        return rows;
    }

    static SolidObservation Matrix(string name, IEnumerable<ISymbol> members, Use[] accesses)
    {
        var clients = accesses.GroupBy(use => use.Client.Symbol.ToDisplayString(), StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new InterfaceConsumer(group.Key, Names(group.Select(use => use.Member)))).ToArray();
        var disjoint = clients.SelectMany((left, index) => clients.Skip(index + 1)
            .Select(right => !left.Members.Intersect(right.Members, StringComparer.Ordinal).Any())).Any(value => value);
        var status = clients.Length == 0 ? "unavailable" : disjoint ? "review" : "observed";
        return new(name, status, "Directly bound interface uses in measurable source; external and dynamic uses are unknown",
            accesses.Select(use => use.Site).Distinct().ToArray()) { InterfaceMembers = Names(members), Consumers = clients };
    }

    static string[] Names(IEnumerable<ISymbol> symbols) => symbols.Select(symbol => symbol.ToDisplayString())
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    static bool Eligible(ISymbol symbol) => !symbol.IsStatic && symbol.DeclaredAccessibility == Accessibility.Public
        && symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary } or IPropertySymbol or IEventSymbol;

    static IEnumerable<Use> References(SolidDeclaration client)
    {
        foreach (var node in client.Nodes().OfType<ExpressionSyntax>().Where(expression => expression is InvocationExpressionSyntax
            or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax or ElementAccessExpressionSyntax or ElementBindingExpressionSyntax or SimpleNameSyntax))
        {
            var operation = client.Model.GetOperation(node);
            var member = operation switch { IInvocationOperation call => call.TargetMethod, IMemberReferenceOperation access => access.Member, _ => null };
            if (member?.ContainingType?.TypeKind != TypeKind.Interface || !Eligible(member) || WithinNameof(operation)) continue;
            var definition = member.OriginalDefinition;
            yield return new(definition, client, SolidDeclaration.Evidence(node, client.Symbol.ToDisplayString() + " uses " + definition.ToDisplayString()));
        }
    }

    static bool WithinNameof(IOperation? operation)
    {
        for (var ancestor = operation; ancestor is not null; ancestor = ancestor.Parent)
            if (ancestor is INameOfOperation) return true;
        return false;
    }
}
