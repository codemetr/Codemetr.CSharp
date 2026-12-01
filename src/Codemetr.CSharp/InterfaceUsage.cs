using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Codemetr.CSharp;

internal static class InterfaceUsage
{
    sealed record Use(ISymbol Member, string Access, SolidDeclaration Client, SolidEvidence Site);
    sealed record ClientRole(InterfaceConsumer Consumer, HashSet<string> Operations);

    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations)
    {
        var uses = declarations.SelectMany(References).ToLookup(use => SolidSymbolIdentity.Type(use.Member.ContainingType), StringComparer.Ordinal);
        var interfaces = declarations.Where(item => item.Symbol.TypeKind == TypeKind.Interface)
            .GroupBy(item => SolidSymbolIdentity.Type(item.Symbol), StringComparer.Ordinal);
        var labels = SolidSymbolIdentity.TypeLabels(interfaces.Select(group => group.First().Symbol));
        var rows = new List<SolidObservation>();
        foreach (var iface in interfaces)
        {
            var members = iface.SelectMany(part => part.Symbol.GetMembers().Where(member => Eligible(member) && member.Locations
                .Any(site => site.SourceTree == part.Syntax.SyntaxTree))).DistinctBy(SolidSymbolIdentity.Member)
                .ToDictionary(SolidSymbolIdentity.Member, member => member.ToDisplayString(), StringComparer.Ordinal);
            var accesses = uses[iface.Key].Where(use => members.ContainsKey(SolidSymbolIdentity.Member(use.Member))).ToArray();
            if (iface.Any(part => part.Selected) || accesses.Any(use => use.Client.Selected))
                rows.Add(Matrix(labels[iface.Key], members, accesses));
        }
        return rows.OrderBy(row => row.Subject, StringComparer.Ordinal).ToArray();
    }

    static SolidObservation Matrix(string name, Dictionary<string, string> members, Use[] accesses)
    {
        var labels = SolidSymbolIdentity.TypeLabels(accesses.Select(use => use.Client.Symbol));
        var roles = accesses.GroupBy(use => SolidSymbolIdentity.Type(use.Client.Symbol), StringComparer.Ordinal)
            .Select(client => Role(labels[client.Key], client, members)).OrderBy(role => role.Consumer.Type, StringComparer.Ordinal).ToArray();
        var reason = ReviewReason(roles);
        var status = roles.Length == 0 ? "unavailable" : reason is null ? "observed" : "review";
        var detail = "Directly bound interface uses in measurable source; external and dynamic uses are unknown";
        return new(name, status, reason is null ? detail : reason + ". " + detail,
            accesses.Select(use => use.Site).Distinct().OrderBy(site => site.File, StringComparer.Ordinal).ThenBy(site => site.Line).ToArray())
        {
            InterfaceMembers = Names(members.Values), Consumers = roles.Select(role => role.Consumer).ToArray()
        };
    }

    static ClientRole Role(string label, IEnumerable<Use> uses, Dictionary<string, string> members)
    {
        var operations = uses.Select(use => (Key: SolidSymbolIdentity.Member(use.Member), use.Access)).Distinct().ToArray();
        var consumer = new InterfaceConsumer(label, Names(operations.Select(item => members[item.Key])))
        {
            Operations = Names(operations.Select(item => item.Access + members[item.Key]))
        };
        return new(consumer, operations.Select(item => item.Access + item.Key).ToHashSet(StringComparer.Ordinal));
    }

    static string? ReviewReason(ClientRole[] clients)
    {
        string? overlap = null;
        for (var index = 0; index < clients.Length; index++)
        {
            var left = clients[index];
            foreach (var right in clients.Skip(index + 1))
            {
                if (!left.Operations.Overlaps(right.Operations))
                    return $"{left.Consumer.Type} and {right.Consumer.Type} use disjoint operations";
                if (!left.Operations.IsSubsetOf(right.Operations) && !right.Operations.IsSubsetOf(left.Operations))
                    overlap ??= $"{left.Consumer.Type} and {right.Consumer.Type} share operations and each uses an operation the other does not";
            }
        }
        return overlap;
    }

    static string[] Names(IEnumerable<string> names) => names.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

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
            foreach (var access in AccessKinds(operation))
                yield return new(definition, access, client, client.At(node, SolidSymbolIdentity.Label(client.Symbol) + " uses " + access + definition.ToDisplayString()));
        }
    }

    static IEnumerable<string> AccessKinds(IOperation? operation)
    {
        if (operation is not IPropertyReferenceOperation property)
        {
            return [""];
        }
        if (property.Property.ReturnsByRef || property.Property.ReturnsByRefReadonly)
        {
            return ["get "];
        }

        while (operation.Parent is IParenthesizedOperation or ITupleOperation)
        {
            operation = operation.Parent;
        }
        if (operation.Parent is IIncrementOrDecrementOperation)
        {
            return ["get ", "set "];
        }
        if (operation.Parent is IAssignmentOperation assignment && assignment.Target == operation)
        {
            if (assignment is ICompoundAssignmentOperation or ICoalesceAssignmentOperation)
            {
                return ["get ", "set "];
            }
            return ["set "];
        }
        return ["get "];
    }

    static bool WithinNameof(IOperation? operation)
    {
        for (var ancestor = operation; ancestor is not null; ancestor = ancestor.Parent)
            if (ancestor is INameOfOperation) return true;
        return false;
    }
}
