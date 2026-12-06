namespace Codemetr.CSharp.Tool;

internal sealed record CycleChange(string Change, DependencyCycle Cycle, IReadOnlyList<IReadOnlyList<string>> PreviousGroups,
    IReadOnlyList<string> AddedMembers, IReadOnlyList<string> AmbiguousTypes, IReadOnlyList<WitnessEdge> WitnessEdges);

internal sealed record CycleChanges(IReadOnlyList<CycleChange> Types, IReadOnlyList<CycleChange> Namespaces)
{
    public static CycleChanges Measure(ComparisonSource before, ComparisonSource after, IReadOnlyList<AmbiguousType> ambiguities)
    {
        var byType = ambiguities.ToLookup(item => item.Type, item => item.Type, StringComparer.Ordinal);
        var byNamespace = ambiguities.ToLookup(item => item.Namespace, item => item.Type, StringComparer.Ordinal);
        return new(Compare(before.Graph.TypeCycles, after.Graph.TypeCycles, CycleEdges.ForTypes(before, after), byType),
            Compare(before.Graph.NamespaceCycles, after.Graph.NamespaceCycles, CycleEdges.ForNamespaces(before, after), byNamespace));
    }

    static IReadOnlyList<CycleChange> Compare(IReadOnlyList<DependencyCycle> before, IReadOnlyList<DependencyCycle> after,
        CycleEdges edges, ILookup<string, string> ambiguities)
    {
        // Each identity belongs to at most one strongly connected group on either side.
        var formerGroups = before.SelectMany((group, index) => group.Nodes.Select(node => (node, index)))
            .ToDictionary(item => item.node, item => item.index, StringComparer.Ordinal);
        return after.Select(group => CompareCycle(group, before, formerGroups, edges, ambiguities)).OfType<CycleChange>().ToArray();
    }

    static CycleChange? CompareCycle(DependencyCycle current, IReadOnlyList<DependencyCycle> before, Dictionary<string, int> formerGroups,
        CycleEdges edges, ILookup<string, string> ambiguities)
    {
        // One shared member cannot establish a previously cyclic relationship among current members.
        var related = current.Nodes.Where(formerGroups.ContainsKey).GroupBy(node => formerGroups[node])
            .Where(overlap => overlap.Count() > 1).OrderBy(overlap => overlap.Key).ToArray();
        if (related.Length == 1 && related[0].Count() == current.Nodes.Count) return null;

        var previous = related.Select(overlap => before[overlap.Key].Nodes).ToArray();
        var known = previous.SelectMany(nodes => nodes).ToHashSet(StringComparer.Ordinal);
        var affected = current.Nodes.Concat(known).SelectMany(node => ambiguities[node])
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        if (affected.Length > 0)
            return new(ArchitectureChanges.NotComparable, current, previous, [], affected, edges.Evidence(current.Witness, comparable: false));

        var change = previous.Length switch
        {
            0 => "new",
            > 1 => "merged",
            _ => related[0].Count() == previous[0].Count ? "grown" : "reshaped",
        };
        var added = current.Nodes.Where(node => !known.Contains(node)).ToArray();
        var witness = Explain(current, edges.Current, formerGroups, added);
        return new(change, current with { Witness = witness }, previous, added, [], edges.Evidence(witness, comparable: true));
    }

    static IReadOnlyList<string> Explain(DependencyCycle current, IReadOnlyDictionary<string, string[]> edges,
        Dictionary<string, int> formerGroups, IReadOnlyList<string> added)
    {
        // In a grown group an old-only loop through an added member would imply another prior group
        // with at least two current members. The anchored witness therefore includes a new edge.
        if (added.Count > 0) return StrongComponents.Witness(current.Nodes, edges, added[0]);

        // A merge can add no members to the union. A cross-group edge on the witness still explains it.
        var members = current.Nodes.ToHashSet(StringComparer.Ordinal);
        foreach (var from in current.Nodes)
        {
            var fromGroup = formerGroups.GetValueOrDefault(from, -1);
            var to = edges[from].FirstOrDefault(target => members.Contains(target) && formerGroups.GetValueOrDefault(target, -1) != fromGroup);
            if (to is not null) return StrongComponents.Witness(current.Nodes, edges, from, to);
        }
        return current.Witness;
    }
}
