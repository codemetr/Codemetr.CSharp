using System.Text.Json.Serialization;

namespace Codemetr.CSharp.Tool;

internal sealed record EdgeReference(string FromType, string ToType, ReferenceLocation Location)
{
    public static Dictionary<(string From, string To), EdgeReference> Index(DependencyGraph graph, IReadOnlyList<TypeMetrics> metrics)
    {
        var ambiguous = graph.AmbiguousTypes.ToHashSet(StringComparer.Ordinal);
        var locations = metrics.Where(type => !ambiguous.Contains(type.FullName))
            .ToDictionary(type => type.FullName, type => type.ReferenceLocations!, StringComparer.Ordinal);
        return graph.Types.SelectMany(node => node.Outgoing.Select(target => new EdgeReference(node.Type, target, locations[node.Type][target])))
            .ToDictionary(edge => (edge.FromType, edge.ToType));
    }
}

internal sealed record WitnessEdge(string From, string To, string FromType, string ToType,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] bool? IsNew, ReferenceLocation Location);

internal sealed record CycleEdges(IReadOnlySet<(string From, string To)> Previous,
    IReadOnlyDictionary<string, string[]> Current, IReadOnlyDictionary<(string From, string To), EdgeReference> References)
{
    public static CycleEdges ForTypes(ComparisonSource before, ComparisonSource after)
    {
        var previous = before.Graph.Types.SelectMany(node => node.Outgoing.Select(target => (node.Type, target))).ToHashSet();
        var current = after.Graph.Types.ToDictionary(node => node.Type, node => node.Outgoing.ToArray(), StringComparer.Ordinal);
        return new(previous, current, after.References);
    }

    public static CycleEdges ForNamespaces(ComparisonSource before, ComparisonSource after)
    {
        var previous = DependencyGraph.NamespaceEdges(before.Graph.Types)
            .SelectMany(pair => pair.Value.Select(target => (pair.Key, target))).ToHashSet();
        var namespaces = after.Graph.Types.ToDictionary(node => node.Type, node => node.Namespace, StringComparer.Ordinal);
        var references = after.References.Values.GroupBy(edge => (From: namespaces[edge.FromType], To: namespaces[edge.ToType]))
            .Where(group => group.Key.From != group.Key.To)
            .ToDictionary(group => group.Key, group => group.OrderBy(edge => edge.Location.File, StringComparer.Ordinal)
                .ThenBy(edge => edge.Location.Line).ThenBy(edge => edge.FromType, StringComparer.Ordinal)
                .ThenBy(edge => edge.ToType, StringComparer.Ordinal).First());
        return new(previous, DependencyGraph.NamespaceEdges(after.Graph.Types), references);
    }

    public IReadOnlyList<WitnessEdge> Evidence(IReadOnlyList<string> witness, bool comparable) =>
        witness.Zip(witness.Skip(1), (from, to) => Describe(from, to, comparable)).ToArray();

    WitnessEdge Describe(string from, string to, bool comparable)
    {
        var reference = References[(from, to)];
        return new(from, to, reference.FromType, reference.ToType, comparable ? !Previous.Contains((from, to)) : null, reference.Location);
    }
}
