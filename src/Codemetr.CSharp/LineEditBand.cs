namespace Codemetr.CSharp;

/// <summary>Prefix edit costs within the diagonals any shortest path can visit.</summary>
internal sealed class LineEditBand(int beforeLength, int afterLength, int distance)
{
    internal const int Unreachable = ushort.MaxValue;

    // A shortest script's insertion and deletion counts follow from its cost and the difference in lengths.
    readonly int minimumDiagonal = (beforeLength - afterLength - distance) / 2;
    readonly ushort[] costs = new ushort[checked((beforeLength + 1) * (distance + 1))];

    internal static LineEditBand Measure(string[] before, string[] after, int distance, CancellationToken cancellationToken)
    {
        var band = new LineEditBand(before.Length, after.Length, distance);
        for (var row = 0; row <= before.Length; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (first, last) = band.Columns(row);
            for (var column = first; column <= last; column++)
                band.SetCost(row, column, band.PrefixCost(before, after, row, column));
        }
        return band;
    }

    internal (int First, int Last) Columns(int row) =>
        (Math.Max(0, row - minimumDiagonal - distance), Math.Min(afterLength, row - minimumDiagonal));

    internal int Cost(int row, int column)
    {
        if (row < 0 || column < 0) return Unreachable;
        var diagonalIndex = row - column - minimumDiagonal;
        return diagonalIndex < 0 || diagonalIndex > distance ? Unreachable : costs[Offset(row, diagonalIndex)];
    }

    int PrefixCost(string[] before, string[] after, int row, int column)
    {
        if (row == 0 && column == 0) return 0;
        var edits = Math.Min(Cost(row - 1, column), Cost(row, column - 1)) + 1;
        if (row > 0 && column > 0 && string.Equals(before[row - 1], after[column - 1], StringComparison.Ordinal))
            return Math.Min(edits, Cost(row - 1, column - 1));
        return Math.Min(edits, Unreachable);
    }

    void SetCost(int row, int column, int value) => costs[Offset(row, row - column - minimumDiagonal)] = (ushort)value;

    int Offset(int row, int diagonalIndex) => row * (distance + 1) + diagonalIndex;
}
