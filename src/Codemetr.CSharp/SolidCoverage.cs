using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp;

/// <summary>A named evaluated compilation. Syntax-tree paths use the same relative paths as the source selection.</summary>
public sealed record SolidProjectInput(string Name, CSharpCompilation Compilation);

/// <summary>Evaluated build inputs, their principle scope and whether selection covers the full root.</summary>
public sealed record SolidContextOptions(IEnumerable<SolidProjectInput>? Projects = null, bool DispatchOnly = false, bool FullScope = false);

/// <summary>Scope and known limits of one principle. Counts refer to selected physical files and logical source types,
/// independently of the number of findings. SelectedTypes is unknown when selected inputs could not be read.</summary>
public sealed record SolidCoverage(string Context, IReadOnlyList<string> Inputs, int SelectedFiles, int CoveredFiles,
    int? SelectedTypes, int CoveredTypes, int CompilationErrors, IReadOnlyList<string> UncoveredFiles,
    IReadOnlyList<string> UnmeasuredPartialFiles, IReadOnlyList<string> InactiveFiles, IReadOnlyList<string> Limits)
{
    /// <summary>Assembly identities shared by distinct captured builds that prevent reliable cross-project joins.</summary>
    public IReadOnlyList<string> UnjoinedAssemblyIdentities { get; init; } = [];

    /// <summary>Selected and context files whose syntax could not be parsed.</summary>
    public IReadOnlyList<string> UnparsedFiles { get; init; } = [];

    /// <summary>True when binding had no known input gaps within the declared context. Domain-specific limits still apply.</summary>
    public bool BindingComplete => UnjoinedAssemblyIdentities.Count == 0 && CompilationErrors == 0 && UncoveredFiles.Count == 0 && UnmeasuredPartialFiles.Count == 0
        && UnparsedFiles.Count == 0 && (Context != "source" || InactiveFiles.Count == 0);

    /// <summary>Number of reported observations inviting a design review.</summary>
    public int ReviewObservations { get; init; }

    /// <summary>Number of configured boundaries with forbidden static references.</summary>
    public int ViolationObservations { get; init; }

    /// <summary>Number of reported observations whose evidence is unavailable.</summary>
    public int UnavailableObservations { get; init; }

    internal SolidCoverage For(char principle, IReadOnlyList<SolidObservation> rows, string[] conflictingAssemblies)
    {
        var unjoined = principle is 'O' or 'L' or 'I' ? conflictingAssemblies : [];
        var limits = Limits.Append(principle switch
        {
            'S' => "Instance-method cohesion is a proxy for responsibility; stateless types may be unavailable.",
            'O' => "Only repeated switch dispatch on bound variants is examined.",
            'L' => "Only directly rejecting bodies are examined; behavioral contracts require separate tests.",
            'I' => "Only directly bound interface uses in measured clients are visible.",
            _ => "Only configured static namespace boundaries are examined."
        });
        if (unjoined.Length > 0) limits = limits.Append(
            "Assembly identities repeat across builds; O, L and I measure each capture separately. Cross-project evidence is unavailable in this batch.");
        return this with
        {
            UnjoinedAssemblyIdentities = unjoined,
            ReviewObservations = rows.Count(row => row.Status == "review"),
            ViolationObservations = rows.Count(row => row.Status == "violation"),
            UnavailableObservations = rows.Count(row => row.Status == "unavailable"),
            Limits = limits.ToArray()
        };
    }
}

/// <summary>Ordinary source-based metrics, requested SOLID observations and their independently measured scope.</summary>
public sealed record SolidMeasurement(AnalysisResult Metrics, IReadOnlyDictionary<string, IReadOnlyList<SolidObservation>>? Solid,
    IReadOnlyDictionary<string, SolidCoverage>? Coverage);
