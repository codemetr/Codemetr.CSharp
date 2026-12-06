using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp;

/// <summary>Projects comparison tokens and clone intervals onto unique physical lines.</summary>
internal static class DuplicationLineCounter
{
    internal static FileDuplication Measure(DuplicationSource source, IEnumerable<(int Start, int TokenCount)> matches,
        CancellationToken cancellationToken, List<int>? duplicatedLines = null)
    {
        var ordered = matches.OrderBy(match => match.Start).ToArray();
        var eligible = Count(source, source.Spans, cancellationToken);
        var duplicated = Count(source, ClonedSpans(source, ordered), cancellationToken, duplicatedLines);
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

    static int Count(DuplicationSource source, IEnumerable<TextSpan> orderedSpans, CancellationToken cancellationToken,
        List<int>? positions = null)
    {
        var count = 0;
        var lastCountedLine = -1;
        foreach (var span in orderedSpans)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var firstLine = source.Lines.GetLinePosition(span.Start).Line;
            var lastLine = source.Lines.GetLinePosition(span.End - 1).Line;
            // Token spans are ordered and non-overlapping, but can share a physical line.
            var firstUncounted = Math.Max(firstLine, lastCountedLine + 1);
            count += lastLine + 1 - firstUncounted;
            if (positions is not null)
                for (var line = firstUncounted; line <= lastLine; line++)
                    positions.Add(line + 1);
            lastCountedLine = lastLine;
        }
        return count;
    }
}
