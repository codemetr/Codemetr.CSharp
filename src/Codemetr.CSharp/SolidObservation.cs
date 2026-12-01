namespace Codemetr.CSharp;

/// <summary>A bounded observation about one subject, with its review status and supporting evidence.</summary>
public sealed record SolidObservation(string Subject, string Status, string Detail, IReadOnlyList<SolidEvidence> Evidence);

/// <summary>One piece of evidence at a physical source location.</summary>
public sealed record SolidEvidence(string Description, string File, int Line);
