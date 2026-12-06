namespace Codemetr.CSharp.Tool;

internal sealed record CycleChange(string Change, DependencyCycle Cycle, IReadOnlyList<IReadOnlyList<string>> PreviousGroups,
    IReadOnlyList<string> AddedMembers);

internal sealed record LayerEdge(string FromLayer, string ToLayer, string FromType, string ToType);

internal sealed record LayerEdgeChange(string FromLayer, string ToLayer, string FromType, string ToType, bool NewRelationship);

internal static class ArchitectureChanges
{
    public static IReadOnlyList<CycleChange> Cycles(IReadOnlyList<DependencyCycle> before, IReadOnlyList<DependencyCycle> after)
    {
        // Each type belongs to at most one strongly connected group on either side.
        var formerGroups = before.SelectMany((group, index) => group.Nodes.Select(node => (node, index)))
            .ToDictionary(item => item.node, item => item.index, StringComparer.Ordinal);
        return after.Select(group => CompareCycle(group, before, formerGroups)).OfType<CycleChange>().ToArray();
    }

    static CycleChange? CompareCycle(DependencyCycle current, IReadOnlyList<DependencyCycle> before, Dictionary<string, int> formerGroups)
    {
        // One shared member cannot establish a previously cyclic relationship among current members.
        var related = current.Nodes.Where(formerGroups.ContainsKey).GroupBy(node => formerGroups[node])
            .Where(overlap => overlap.Count() > 1).OrderBy(overlap => overlap.Key).ToArray();
        if (related.Length == 1 && related[0].Count() == current.Nodes.Count) return null;

        var previous = related.Select(overlap => before[overlap.Key].Nodes).ToArray();
        var change = previous.Length switch
        {
            0 => "new",
            > 1 => "merged",
            _ => related[0].Count() == previous[0].Count ? "grown" : "reshaped",
        };
        var known = previous.SelectMany(nodes => nodes).ToHashSet(StringComparer.Ordinal);
        return new(change, current, previous, current.Nodes.Where(node => !known.Contains(node)).ToArray());
    }

    public static IReadOnlyList<LayerEdgeChange> LayerEdges(DependencyGraph before, DependencyGraph after, IReadOnlyList<LayerMapping> mappings)
    {
        var previous = Edges(before, mappings).ToHashSet();
        var relationships = previous.Select(edge => (edge.FromLayer, edge.ToLayer)).ToHashSet();
        return Edges(after, mappings).Where(edge => !previous.Contains(edge)).Select(edge =>
            new LayerEdgeChange(edge.FromLayer, edge.ToLayer, edge.FromType, edge.ToType,
                !relationships.Contains((edge.FromLayer, edge.ToLayer))))
            .OrderBy(edge => edge.FromLayer, StringComparer.Ordinal).ThenBy(edge => edge.ToLayer, StringComparer.Ordinal)
            .ThenBy(edge => edge.FromType, StringComparer.Ordinal).ThenBy(edge => edge.ToType, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<string> Unassigned(DependencyGraph graph, IReadOnlyList<LayerMapping> mappings) => mappings.Count == 0 ? []
        : graph.Types.Select(type => type.Namespace).Distinct(StringComparer.Ordinal)
            .Where(name => Layer(name, mappings) is null).Order(StringComparer.Ordinal).ToArray();

    static IEnumerable<LayerEdge> Edges(DependencyGraph graph, IReadOnlyList<LayerMapping> mappings)
    {
        var layers = graph.Types.ToDictionary(type => type.Type, type => Layer(type.Namespace, mappings), StringComparer.Ordinal);
        foreach (var node in graph.Types)
        {
            var from = layers[node.Type];
            if (from is null) continue;
            foreach (var target in node.Outgoing)
            {
                var to = layers[target];
                if (to is not null && from != to) yield return new(from, to, node.Type, target);
            }
        }
    }

    static string? Layer(string name, IReadOnlyList<LayerMapping> mappings) => mappings.Count == 0 ? name
        : mappings.FirstOrDefault(layer => name == layer.Namespace || name.StartsWith(layer.Namespace + ".", StringComparison.Ordinal))?.Name;
}
