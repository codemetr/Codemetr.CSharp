namespace Codemetr.CSharp;

/// <summary>Observes the effect of every edit or match that occurs in a shortest script.</summary>
internal sealed class OptimalLineAlignment(string[] before, string[] after, int distance,
    LineEditBand prefixes, LineEditBand suffixes, CancellationToken cancellationToken)
{
    // Two bands use two 16-bit cells per position. Bound both storage and exhaustive verification work.
    const int MaximumBandCells = 4_000_000;

    internal static bool Observe(string[] before, string[] after, int distance, CloneLineTracker lines,
        CancellationToken cancellationToken)
    {
        if ((before.Length + 1L) * (distance + 1) > MaximumBandCells) return false;
        var prefixes = LineEditBand.Measure(before, after, distance, cancellationToken);
        var suffixes = LineEditBand.Measure(before.Reverse().ToArray(), after.Reverse().ToArray(), distance, cancellationToken);
        return new OptimalLineAlignment(before, after, distance, prefixes, suffixes, cancellationToken).Observe(lines);
    }

    bool Observe(CloneLineTracker lines)
    {
        for (var row = 0; row <= before.Length; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (first, last) = prefixes.Columns(row);
            for (var column = first; column <= last; column++)
                if (!ObservePosition(row, column, lines)) return false;
        }
        return true;
    }

    bool ObservePosition(int row, int column, CloneLineTracker lines)
    {
        var remaining = distance - prefixes.Cost(row, column);
        if (remaining < 0) return true;

        // A transition is in some shortest script exactly when prefix + transition + suffix equals the minimum cost.
        if (row < before.Length && remaining == 1 + SuffixCost(row + 1, column) && !lines.Delete(row + 1)) return false;
        if (column < after.Length && remaining == 1 + SuffixCost(row, column + 1) && !lines.Insert(column + 1)) return false;
        var match = row < before.Length && column < after.Length && remaining == SuffixCost(row + 1, column + 1)
            && string.Equals(before[row], after[column], StringComparison.Ordinal);
        return !match || lines.Match(row + 1, column + 1);
    }

    int SuffixCost(int row, int column) => suffixes.Cost(before.Length - row, after.Length - column);
}
