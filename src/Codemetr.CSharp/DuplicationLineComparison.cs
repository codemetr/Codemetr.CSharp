using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp;

internal sealed record DuplicationSnapshot(DuplicationLineMetrics Counts, IReadOnlyList<string> Unparsed,
    IReadOnlyDictionary<string, DuplicatedSourceLines> Sources);

internal sealed record DuplicatedSourceLines(TextLineCollection Text, IReadOnlyList<int> Positions);

internal static class DuplicationLineComparison
{
    internal static DuplicationComparison Measure(DuplicationSnapshot before, DuplicationSnapshot after,
        CancellationToken cancellationToken)
    {
        var unpaired = new SortedSet<string>(before.Unparsed.Concat(after.Unparsed), StringComparer.Ordinal);
        var files = new List<DuplicationFileChange>();
        foreach (var path in before.Sources.Keys.Union(after.Sources.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (unpaired.Contains(path)) continue;
            var previous = before.Sources.GetValueOrDefault(path);
            var current = after.Sources.GetValueOrDefault(path);
            var change = CompareFile(path, previous, current, cancellationToken);
            if (change is null)
                unpaired.Add(path);
            else if (change.AddedLines.Count != 0 || change.RemovedLines.Count != 0)
                files.Add(change);
        }
        return new DuplicationComparison(before.Counts, after.Counts, files, unpaired.ToArray());
    }

    static DuplicationFileChange? CompareFile(string path, DuplicatedSourceLines? before, DuplicatedSourceLines? after,
        CancellationToken cancellationToken)
    {
        if (before is null || after is null)
            return new DuplicationFileChange(path, after?.Positions ?? [], before?.Positions ?? []);

        var removed = new HashSet<int>(before.Positions);
        var added = new HashSet<int>(after.Positions);
        var matched = PhysicalLineAlignment.Match(before.Text, after.Text, (oldLine, newLine) =>
        {
            if (removed.Contains(oldLine) && added.Remove(newLine))
                removed.Remove(oldLine);
        }, cancellationToken);
        return matched ? new DuplicationFileChange(path, added.Order().ToArray(), removed.Order().ToArray()) : null;
    }
}
