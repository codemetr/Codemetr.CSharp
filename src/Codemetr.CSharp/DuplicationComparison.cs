namespace Codemetr.CSharp;

/// <summary>Changes to the unique physical clone lines of one relative source path.</summary>
/// <param name="File">The path shared by the compared documents or present on one side only.</param>
/// <param name="AddedLines">Current one-based line numbers that became duplicated.</param>
/// <param name="RemovedLines">Prior one-based line numbers that ceased to be duplicated.</param>
public sealed record DuplicationFileChange(string File, IReadOnlyList<int> AddedLines, IReadOnlyList<int> RemovedLines);

/// <summary>Line-based duplication measurements and changes between two full source corpora.</summary>
/// <param name="Before">The prior measured counts.</param>
/// <param name="After">The current measured counts.</param>
/// <param name="Files">Files with added or removed duplicate line positions.</param>
/// <param name="UncomparedFiles">Files with invalid syntax, uncertain positions or too many line edits to align.</param>
public sealed record DuplicationComparison(DuplicationLineMetrics Before, DuplicationLineMetrics After,
    IReadOnlyList<DuplicationFileChange> Files, IReadOnlyList<string> UncomparedFiles);
