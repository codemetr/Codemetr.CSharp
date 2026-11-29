using System.Text.Json.Serialization;

namespace Codemetr.CSharp;

/// <summary>A clone occurrence with inclusive, one-based source coordinates.</summary>
public sealed record CloneOccurrence(string File, int StartLine, int StartColumn, int EndLine, int EndColumn);

/// <summary>A repeated normalized token sequence and its distinct source occurrences.</summary>
public sealed record CloneGroup(int TokenCount, IReadOnlyList<CloneOccurrence> Occurrences);

/// <summary>Clone group memberships of a selected, successfully parsed file.</summary>
public sealed record FileDuplication(string File, int OccurrenceCount)
{
    /// <summary>Physical lines occupied by comparison tokens and by tokens in reported clones.</summary>
    public DuplicationLineMetrics LineDuplication { get; init; } = DuplicationLineMetrics.Empty;
}

/// <summary>Unique eligible physical lines and their subset occupied by clone tokens.</summary>
public sealed record DuplicationLineMetrics(long EligibleLines, long DuplicatedLines)
{
    internal static DuplicationLineMetrics Empty { get; } = new(0, 0);

    /// <summary>Percentage of eligible lines occupied by clone tokens, or null when there are no eligible lines.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double? Percentage => EligibleLines == 0 ? null : 100.0 * DuplicatedLines / EligibleLines;
}

/// <summary>Advisory clone measurements for the supplied comparison corpus and selection.</summary>
public sealed record DuplicationResult(
    string Scope,
    int MinimumTokens,
    int CorpusFileCount,
    IReadOnlyList<FileDuplication> Files,
    IReadOnlyList<CloneGroup> Groups,
    IReadOnlyList<string> UnparsedFiles,
    IReadOnlyList<string> InactiveFiles)
{
    /// <summary>Line counts summed over the measured selected files.</summary>
    public DuplicationLineMetrics LineDuplication { get; init; } = DuplicationLineMetrics.Empty;

    /// <summary>Selected files with at least one occurrence in the report.</summary>
    public int FilesWithClones => Files.Count(file => file.OccurrenceCount > 0);

    /// <summary>Percentage of selected, parsed files with clones, or null when no file was measured.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double? FilePercentage => Files.Count == 0 ? null : 100.0 * FilesWithClones / Files.Count;
}
