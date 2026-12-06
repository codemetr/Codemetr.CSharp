namespace Codemetr.CSharp;

/// <summary>Records whether each duplicate position has one retention status across the alignments.</summary>
internal sealed class CloneLineTracker(IReadOnlyList<int> before, IReadOnlyList<int> after)
{
    readonly Positions previous = new(before);
    readonly Positions current = new(after);

    internal IReadOnlyList<int> Added => current.Changed();
    internal IReadOnlyList<int> Removed => previous.Changed();

    internal bool Delete(int line) => previous.Observe(line, false);
    internal bool Insert(int line) => current.Observe(line, false);

    internal bool Match(int beforeLine, int afterLine) => previous.Observe(beforeLine, current.Contains(afterLine))
        && current.Observe(afterLine, previous.Contains(beforeLine));

    internal void MatchUnchangedFile()
    {
        foreach (var line in before.Union(after))
            Match(line, line);
    }

    sealed class Positions(IReadOnlyList<int> lines)
    {
        readonly Dictionary<int, bool?> retained = lines.ToDictionary(line => line, _ => (bool?)null);

        internal bool Contains(int line) => retained.ContainsKey(line);

        internal bool Observe(int line, bool matchesClone)
        {
            if (!retained.TryGetValue(line, out var previouslyObserved)) return true;
            if (previouslyObserved is { } observed) return observed == matchesClone;
            retained[line] = matchesClone;
            return true;
        }

        internal int[] Changed() => lines.Where(line => retained[line] == false).ToArray();
    }
}
