using System.Text.Json.Serialization;

namespace Codemetr.CSharp.Tool;

internal sealed record EdgeReference(string FromType, string ToType, ReferenceLocation Location)
{
    public static Dictionary<(string From, string To), EdgeReference> Index(
        IReadOnlyDictionary<string, Dictionary<string, ReferenceLocation>> locations) =>
        locations.SelectMany(source => source.Value.Select(target => new EdgeReference(source.Key, target.Key, target.Value)))
            .ToDictionary(edge => (edge.FromType, edge.ToType));
}

internal sealed record WitnessEdge(string From, string To, string FromType, string ToType,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] bool? IsNew, ReferenceLocation Location, ReferenceOrigin Origin, string? NamespaceOrigin = null);

internal sealed record CycleEdges(IReadOnlySet<(string From, string To)> Previous,
    IReadOnlyDictionary<string, string[]> Current, IReadOnlyDictionary<(string From, string To), EdgeReference> References, ComparisonOrigins Origins,
    IReadOnlyDictionary<(string From, string To), EdgeReference[]>? NamespaceSupport = null)
{
    public static CycleEdges ForTypes(ComparisonSource before, ComparisonSource after, ComparisonOrigins origins)
    {
        var previous = before.Graph.Types.SelectMany(node => node.Outgoing.Select(target => (node.Type, target))).ToHashSet();
        var current = after.Graph.Types.ToDictionary(node => node.Type, node => node.Outgoing.ToArray(), StringComparer.Ordinal);
        return new(previous, current, after.References, origins);
    }

    public static CycleEdges ForNamespaces(ComparisonSource before, ComparisonSource after, ComparisonOrigins origins)
    {
        var previous = DependencyGraph.NamespaceEdges(before.Graph.Types)
            .SelectMany(pair => pair.Value.Select(target => (pair.Key, target))).ToHashSet();
        var namespaces = after.Graph.Types.ToDictionary(node => node.Type, node => node.Namespace, StringComparer.Ordinal);
        var support = after.References.Values.GroupBy(edge => (From: namespaces[edge.FromType], To: namespaces[edge.ToType]))
            .Where(group => group.Key.From != group.Key.To)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var representatives = support.ToDictionary(pair => pair.Key, pair =>
            pair.Value.OrderBy(edge => edge.Location.File, StringComparer.Ordinal)
                .ThenBy(edge => edge.Location.Line).ThenBy(edge => edge.FromType, StringComparer.Ordinal)
                .ThenBy(edge => edge.ToType, StringComparer.Ordinal).First());
        return new(previous, DependencyGraph.NamespaceEdges(after.Graph.Types), representatives, origins, support);
    }

    public IReadOnlyList<WitnessEdge> Evidence(IReadOnlyList<string> witness, bool comparable) =>
        witness.Zip(witness.Skip(1), (from, to) => Describe(from, to, comparable)).ToArray();

    WitnessEdge Describe(string from, string to, bool comparable)
    {
        var reference = References[(from, to)];
        bool? isNew = comparable ? !Previous.Contains((from, to)) : null;
        var origin = Origins.Explain(reference.FromType, reference.ToType, comparable);
        var namespaceOrigin = NamespaceSupport is null ? null : DescribeNamespace(NamespaceSupport[(from, to)], isNew);
        return new(from, to, reference.FromType, reference.ToType, isNew, reference.Location, origin, namespaceOrigin);
    }

    string DescribeNamespace(IEnumerable<EdgeReference> support, bool? isNew) => isNew switch
    {
        null => ReferenceOrigin.NotComparable,
        false => ReferenceOrigin.Existing,
        true => ReferenceOrigin.Summarize(support.Select(edge => Origins.Explain(edge.FromType, edge.ToType, comparable: true).Kind)),
    };
}
