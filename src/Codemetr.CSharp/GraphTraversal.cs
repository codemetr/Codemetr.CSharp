namespace Codemetr.CSharp;

/// <summary>Iterative traversal of graphs keyed by ordinal source identities.</summary>
internal static class GraphTraversal
{
    /// <summary>Assigns each unvisited node to the first start that reaches it in the supplied order.</summary>
    internal static IEnumerable<string[]> ReachableGroups<TNeighbors>(IEnumerable<string> starts,
        IReadOnlyDictionary<string, TNeighbors> edges, HashSet<string> visited) where TNeighbors : IEnumerable<string>
    {
        var pending = new Stack<string>();
        foreach (var start in starts)
        {
            if (!visited.Add(start)) continue;

            var group = new List<string>();
            pending.Push(start);
            while (pending.TryPop(out var current))
            {
                group.Add(current);
                foreach (var next in edges[current])
                    if (visited.Add(next)) pending.Push(next);
            }

            yield return group.Order(StringComparer.Ordinal).ToArray();
        }
    }
}
