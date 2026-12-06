using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp;

/// <summary>Aligns equal physical lines using a shortest insertion and deletion edit script.</summary>
internal sealed class PhysicalLineAlignment(string[] before, string[] after, CancellationToken cancellationToken)
{
    // The edit trace is quadratic in the edit distance. The work bound also limits repeated comparisons of long common runs.
    const int MaximumEditDistance = 2_048;
    int comparisonsAvailable = 8_000_000;
    readonly List<int[]> trace = [];

    internal static bool Match(TextLineCollection before, TextLineCollection after, Action<int, int> match,
        CancellationToken cancellationToken)
    {
        var alignment = new PhysicalLineAlignment(ReadLines(before, cancellationToken), ReadLines(after, cancellationToken), cancellationToken);
        return alignment.Match(match);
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

    bool Match(Action<int, int> match)
    {
        if (Math.Abs(before.Length - after.Length) > MaximumEditDistance) return false;
        for (var edits = 0; edits <= MaximumEditDistance; edits++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var frontier = new int[edits + 1];
            for (var index = 0; index < frontier.Length; index++)
            {
                var diagonal = Diagonal(index, edits);
                var start = edits == 0 ? 0 : Advance(index, edits).Before;
                var end = Extend(start, diagonal);
                if (comparisonsAvailable < 0) return false;
                if (end == before.Length && end - diagonal == after.Length)
                {
                    Replay(edits, match);
                    return true;
                }
                frontier[index] = end;
            }
            trace.Add(frontier);
        }
        return false;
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

    (int Before, bool IsDeletion) Advance(int index, int edits)
    {
        var previous = trace[edits - 1];
        var fromDeletion = index > 0 ? previous[index - 1] : -1;
        var fromInsertion = index < edits ? previous[index] : -1;
        var diagonal = Diagonal(index, edits);
        var deletion = fromDeletion >= 0 && fromDeletion < before.Length ? fromDeletion + 1 : -1;
        var insertion = fromInsertion >= 0 && fromInsertion - diagonal <= after.Length ? fromInsertion : -1;
        // When both edits reach the same coordinate, consistently follow the deletion.
        return deletion >= insertion ? (deletion, true) : (insertion, false);
    }

    void Replay(int edits, Action<int, int> match)
    {
        var oldLine = before.Length;
        var newLine = after.Length;
        while (edits > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var index = (oldLine - newLine + edits) / 2;
            var (start, deletion) = Advance(index, edits);
            while (oldLine > start)
                match(oldLine--, newLine--);
            if (deletion) oldLine--;
            else newLine--;
            edits--;
        }
        while (oldLine > 0)
            match(oldLine--, newLine--);
    }

    static int Diagonal(int index, int edits) => 2 * index - edits;
}
