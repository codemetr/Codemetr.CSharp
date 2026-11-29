using System.Text.Json.Serialization;

namespace Codemetr.CSharp;

/// <summary>A clone occurrence with inclusive, one-based source coordinates.</summary>
public sealed record CloneOccurrence(string File, int StartLine, int StartColumn, int EndLine, int EndColumn);

/// <summary>A repeated normalized token sequence and its distinct source occurrences.</summary>
public sealed record CloneGroup(int TokenCount, IReadOnlyList<CloneOccurrence> Occurrences);

/// <summary>Clone group memberships of a selected, successfully parsed file.</summary>
public sealed record FileDuplication(string File, int OccurrenceCount);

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
    /// <summary>Selected files with at least one occurrence in the report.</summary>
    public int FilesWithClones => Files.Count(file => file.OccurrenceCount > 0);

    /// <summary>Percentage of selected, parsed files with clones, or null when no file was measured.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double? FilePercentage => Files.Count == 0 ? null : 100.0 * FilesWithClones / Files.Count;
}
