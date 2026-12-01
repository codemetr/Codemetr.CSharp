namespace Codemetr.CSharp;

/// <summary>A bounded observation about one subject, with its review status and supporting evidence.</summary>
public sealed record SolidObservation(string Subject, string Status, string Detail, IReadOnlyList<SolidEvidence> Evidence)
{
    /// <summary>Capture owning this observation, where it corresponds to a single project configuration.</summary>
    public string? Context { get; init; }

    /// <summary>Eligible directly declared members of an observed source interface.</summary>
    public IReadOnlyList<string>? InterfaceMembers { get; init; }
    /// <summary>Members observed on each consuming type.</summary>
    public IReadOnlyList<InterfaceConsumer>? Consumers { get; init; }
}

/// <summary>One consuming type and its distinct observed interface members.</summary>
public sealed record InterfaceConsumer(string Type, IReadOnlyList<string> Members)
{
    /// <summary>Observed operations, including separate reads and writes of a property.</summary>
    public IReadOnlyList<string>? Operations { get; init; }
}

/// <summary>One piece of evidence at a physical source location.</summary>
public sealed record SolidEvidence(string Description, string File, int Line)
{
    /// <summary>Compiler context identifying the captured build that supplied this evidence.</summary>
    public string? Context { get; init; }
}
