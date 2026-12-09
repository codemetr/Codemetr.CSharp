namespace Codemetr.CSharp.Tool;

internal sealed record CycleReduction(string Change, IReadOnlyList<string> PreviousMembers,
    IReadOnlyList<IReadOnlyList<string>> RetainedGroups, IReadOnlyList<string> OutsideCycles,
    IReadOnlyList<string> UnverifiedMembers, long? LostPairs);

internal sealed record CycleReductions(IReadOnlyList<CycleReduction> Types, IReadOnlyList<CycleReduction> Namespaces)
{
    public static CycleReductions Measure(ComparisonSource before, ComparisonSource after, IReadOnlyList<AmbiguousType> ambiguities)
    {
        var current = after.Graph.Types;
        return new(
            Compare(before.Graph.TypeCycles, after.Graph.TypeCycles, current.Select(type => type.Type),
                ambiguities.Select(type => type.Type)),
            Compare(before.Graph.NamespaceCycles, after.Graph.NamespaceCycles, current.Select(type => type.Namespace),
                ambiguities.Select(type => type.Namespace)));
    }

    static CycleReduction[] Compare(IReadOnlyList<DependencyCycle> before, IReadOnlyList<DependencyCycle> after,
        IEnumerable<string> current, IEnumerable<string> ambiguous)
    {
        var verified = current.Except(ambiguous, StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);
        var groupByMember = after.SelectMany((group, index) => group.Nodes.Select(member => (Member: member, Group: index)))
            .ToDictionary(item => item.Member, item => item.Group, StringComparer.Ordinal);
        return before.Select(group => Describe(group.Nodes, groupByMember, verified)).OfType<CycleReduction>().ToArray();
    }

    static CycleReduction? Describe(IReadOnlyList<string> previous, IReadOnlyDictionary<string, int> groupByMember,
        IReadOnlySet<string> verified)
    {
        var retained = previous.Where(groupByMember.ContainsKey).GroupBy(member => groupByMember[member])
            .Select(group => group.Order(StringComparer.Ordinal).ToArray()).Where(group => group.Length > 1)
            .OrderByDescending(group => group.Length).ThenBy(group => group[0], StringComparer.Ordinal).ToArray();
        if (retained.Length == 1 && retained[0].Length == previous.Count) return null;

        var unverified = previous.Where(member => !verified.Contains(member)).ToArray();
        var outside = previous.Where(member => verified.Contains(member) && !groupByMember.ContainsKey(member)).ToArray();
        if (unverified.Length > 0) return new(ArchitectureChanges.NotComparable, previous, retained, outside, unverified, null);

        var change = retained.Length switch { 0 => "resolved", 1 => "shrunk", _ => "split" };
        var lostPairs = Pairs(previous.Count) - retained.Sum(group => Pairs(group.Length));
        return new(change, previous, retained, outside, unverified, lostPairs);
    }

    static long Pairs(int count) => (long)count * (count - 1) / 2;
}
