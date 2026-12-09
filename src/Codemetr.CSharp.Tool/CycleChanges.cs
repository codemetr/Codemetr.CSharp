namespace Codemetr.CSharp.Tool;

internal sealed record CycleChange(string Change, DependencyCycle Cycle, IReadOnlyList<IReadOnlyList<string>> PreviousGroups,
    IReadOnlyList<string> AddedMembers, IReadOnlyList<string> AmbiguousTypes, IReadOnlyList<WitnessEdge> WitnessEdges)
{
    public string WitnessOrigin
    {
        get
        {
            var origins = WitnessEdges.Select(edge => edge.Origin.Kind).Where(kind => kind != ReferenceOrigin.Existing).Distinct().ToArray();
            if (origins.Contains(ReferenceOrigin.NotComparable)) return ReferenceOrigin.NotComparable;
            return origins.Length > 1 ? "mixed" : origins.SingleOrDefault() ?? ReferenceOrigin.Existing;
        }
    }
}

internal sealed record CycleChanges(IReadOnlyList<CycleChange> Types, IReadOnlyList<CycleChange> Namespaces)
{
    public static CycleChanges Measure(ComparisonSource before, ComparisonSource after, IReadOnlyList<AmbiguousType> ambiguities, ComparisonOrigins origins)
    {
        var byType = ambiguities.ToLookup(item => item.Type, item => item.Type, StringComparer.Ordinal);
        var byNamespace = ambiguities.ToLookup(item => item.Namespace, item => item.Type, StringComparer.Ordinal);
        return new(Compare(before.Graph.TypeCycles, after.Graph.TypeCycles, CycleEdges.ForTypes(before, after, origins), byType),
            Compare(before.Graph.NamespaceCycles, after.Graph.NamespaceCycles, CycleEdges.ForNamespaces(before, after, origins), byNamespace));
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
        // For growth or reshaping, an old-only loop through an added member would imply another retained prior group.
        var witness = related.Length > 1
            ? StrongComponents.ConnectingWitness(current.Nodes, edges.Current, related[0].First(), related[1].First())
            : StrongComponents.Witness(current.Nodes, edges.Current, added[0]);
        return new(change, current with { Witness = witness }, previous, added, [], edges.Evidence(witness, comparable: true));
    }
}
