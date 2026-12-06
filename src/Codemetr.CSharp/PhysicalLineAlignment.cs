using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp;

/// <summary>Finds the shortest physical line edit distance before checking clone position certainty.</summary>
internal sealed class PhysicalLineAlignment(string[] before, string[] after, CancellationToken cancellationToken)
{
    const int MaximumEditDistance = 2_048;
    int comparisonsAvailable = 8_000_000;

    internal static bool Observe(TextLineCollection before, TextLineCollection after, CloneLineTracker lines,
        CancellationToken cancellationToken)
    {
        var previous = ReadLines(before, cancellationToken);
        var current = ReadLines(after, cancellationToken);
        var edits = new PhysicalLineAlignment(previous, current, cancellationToken).MeasureDistance();
        if (edits is null) return false;
        if (edits.Value != 0)
            return OptimalLineAlignment.Observe(previous, current, edits.Value, lines, cancellationToken);

        lines.MatchUnchangedFile();
        return true;
    }

    static string[] ReadLines(TextLineCollection lines, CancellationToken cancellationToken)
    {
        var text = new string[lines.Count];
        for (var index = 0; index < text.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            text[index] = lines[index].ToString();
        }
        return text;
    }

    int? MeasureDistance()
    {
        if (Math.Abs(before.Length - after.Length) > MaximumEditDistance) return null;
        var maximum = Math.Min(before.Length + after.Length, MaximumEditDistance);
        var previous = new int[maximum + 1];
        var frontier = new int[maximum + 1];
        for (var edits = 0; edits <= maximum; edits++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (var index = 0; index <= edits; index++)
            {
                var diagonal = Diagonal(index, edits);
                var start = edits == 0 ? 0 : Advance(previous, index, edits);
                var end = Extend(start, diagonal);
                if (comparisonsAvailable < 0) return null;
                if (end == before.Length && end - diagonal == after.Length) return edits;
                frontier[index] = end;
            }
            (previous, frontier) = (frontier, previous);
        }
        return null;
    }

    int Extend(int oldIndex, int diagonal)
    {
        if (oldIndex < 0) return oldIndex;
        var newIndex = oldIndex - diagonal;
        while (oldIndex < before.Length && newIndex < after.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (--comparisonsAvailable < 0 || !string.Equals(before[oldIndex], after[newIndex], StringComparison.Ordinal))
                break;
            oldIndex++;
            newIndex++;
        }
        return oldIndex;
    }

    int Advance(int[] previous, int index, int edits)
    {
        var fromDeletion = index > 0 ? previous[index - 1] : -1;
        var fromInsertion = index < edits ? previous[index] : -1;
        var diagonal = Diagonal(index, edits);
        var deletion = fromDeletion >= 0 && fromDeletion < before.Length ? fromDeletion + 1 : -1;
        var insertion = fromInsertion >= 0 && fromInsertion - diagonal <= after.Length ? fromInsertion : -1;
        return Math.Max(deletion, insertion);
    }

    static int Diagonal(int index, int edits) => 2 * index - edits;
}
