namespace Codemetr.CSharp;

/// <summary>Deterministic strongly connected groups and edge-checked witness paths.</summary>
internal static class StrongComponents
{
    public static IReadOnlyList<DependencyCycle> Cycles(IReadOnlyDictionary<string, string[]> edges)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (var start in edges.Keys.Order(StringComparer.Ordinal)) Finish(start, edges, visited, order);
        var reverse = edges.Keys.ToDictionary(key => key, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var pair in edges) foreach (var next in pair.Value) reverse[next].Add(pair.Key);
        visited.Clear();
        return GraphTraversal.ReachableGroups(order.AsEnumerable().Reverse(), reverse, visited)
            .Where(group => group.Length > 1 || edges[group[0]].Contains(group[0], StringComparer.Ordinal))
            .Select(group => new DependencyCycle(group, Witness(group, edges, group[0])))
            .OrderBy(cycle => cycle.Nodes[0], StringComparer.Ordinal).ToArray();
    }

    static void Finish(string start, IReadOnlyDictionary<string, string[]> edges, HashSet<string> visited, List<string> order)
    {
        var pending = new Stack<(string Node, bool Finish)>(); pending.Push((start, false));
        while (pending.TryPop(out var step))
        {
            if (step.Finish) { order.Add(step.Node); continue; }
            if (!visited.Add(step.Node)) continue;
            pending.Push((step.Node, true));
            foreach (var next in edges[step.Node].Reverse())
                if (!visited.Contains(next)) pending.Push((next, false));
        }
    }

    internal static IReadOnlyList<string> Witness(IReadOnlyList<string> group, IReadOnlyDictionary<string, string[]> edges,
        string start, string? firstTarget = null)
    {
        var allowed = group.ToHashSet(StringComparer.Ordinal);
        var pending = new Queue<string>();
        var previous = new Dictionary<string, string?>(StringComparer.Ordinal) { [start] = null };
        if (firstTarget is not null) previous.Add(firstTarget, start);
        pending.Enqueue(firstTarget ?? start);
        while (pending.TryDequeue(out var current))
        {
            foreach (var next in edges[current].Where(allowed.Contains))
            {
                if (next == start)
                {
                    var path = new List<string> { current };
                    while (previous[path[^1]] is { } parent) path.Add(parent);
                    path.Reverse(); path.Add(start); return path;
                }
                if (previous.TryAdd(next, current)) pending.Enqueue(next);
            }
        }
        throw new InvalidOperationException("A strongly connected group has no cycle witness");
    }
}
