using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp;

/// <summary>Projects comparison tokens and clone intervals onto unique physical lines.</summary>
internal static class DuplicationLineCounter
{
    internal static FileDuplication Measure(DuplicationSource source, IEnumerable<(int Start, int TokenCount)> matches,
        CancellationToken cancellationToken)
    {
        var ordered = matches.OrderBy(match => match.Start).ToArray();
        var eligible = Count(source, source.Spans, cancellationToken);
        var duplicated = Count(source, ClonedSpans(source, ordered), cancellationToken);
        return new FileDuplication(source.Path, ordered.Length)
        {
            LineDuplication = new DuplicationLineMetrics(eligible, duplicated),
        };
    }

    static IEnumerable<TextSpan> ClonedSpans(DuplicationSource source, IEnumerable<(int Start, int TokenCount)> ordered)
    {
        var processedUntil = 0;
        foreach (var (start, count) in ordered)
        {
            var end = start + count;
            for (var index = Math.Max(start, processedUntil); index < end; index++)
                yield return source.Spans[index];
            processedUntil = Math.Max(processedUntil, end);
        }
    }

    static int Count(DuplicationSource source, IEnumerable<TextSpan> orderedSpans, CancellationToken cancellationToken)
    {
        var count = 0;
        var lastCountedLine = -1;
        foreach (var span in orderedSpans)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var firstLine = source.Lines.GetLinePosition(span.Start).Line;
            var lastLine = source.Lines.GetLinePosition(span.End - 1).Line;
            // Token spans are ordered and non-overlapping, but can share a physical line.
            count += lastLine - Math.Max(firstLine - 1, lastCountedLine);
            lastCountedLine = lastLine;
        }
        return count;
    }
}
