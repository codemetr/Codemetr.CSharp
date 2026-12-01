namespace Codemetr.CSharp;

/// <summary>A bounded observation about one subject, with its review status and supporting evidence.</summary>
public sealed record SolidObservation(string Subject, string Status, string Detail, IReadOnlyList<SolidEvidence> Evidence)
{
    /// <summary>Eligible directly declared members of an observed source interface.</summary>
    public IReadOnlyList<string>? InterfaceMembers { get; init; }
    /// <summary>Members observed on each consuming type.</summary>
    public IReadOnlyList<InterfaceConsumer>? Consumers { get; init; }
}

/// <summary>One consuming type and its distinct observed interface members.</summary>
public sealed record InterfaceConsumer(string Type, IReadOnlyList<string> Members);

/// <summary>One piece of evidence at a physical source location.</summary>
public sealed record SolidEvidence(string Description, string File, int Line);
