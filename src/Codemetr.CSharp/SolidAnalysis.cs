using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp;

/// <summary>Opt-in observations keyed by lowercase SOLID initial, in principle order.</summary>
public static class SolidAnalysis
{
    /// <summary>Currently supported principle selectors.</summary>
    public const string Principles = "SOLID";

    /// <summary>Measures selected types and requested principles against a single compilation.</summary>
    public static (AnalysisResult Metrics, IReadOnlyDictionary<string, IReadOnlyList<SolidObservation>>? Solid) Analyze(
        IReadOnlyList<SourceDocument> documents, IReadOnlyList<SourceDocument> context, string? typeQuery,
        CodemetrConfig config, string? principles, CancellationToken cancellationToken = default)
        => Analyze(documents, context, typeQuery, config, principles, null, cancellationToken);

    /// <summary>Optionally measure O in compiler project contexts. Syntax tree paths must use the same report paths as documents.</summary>
    public static (AnalysisResult Metrics, IReadOnlyDictionary<string, IReadOnlyList<SolidObservation>>? Solid) Analyze(
        IReadOnlyList<SourceDocument> documents, IReadOnlyList<SourceDocument> context, string? typeQuery,
        CodemetrConfig config, string? principles, IEnumerable<CSharpCompilation>? dispatchProjects, CancellationToken cancellationToken)
    {
        if (principles is null) return (CodeAnalyzer.Analyze(documents, context, typeQuery, cancellationToken, config.Exclude), null);
        if (principles.Length == 0 || principles.Any(letter => !Principles.Contains(letter)))
            throw new ArgumentException("Expected SOLID principle initials", nameof(principles));
        var observations = new Dictionary<string, IReadOnlyList<SolidObservation>>();
        void Observe(CSharpCompilation compilation, AnalysisResult result)
        {
            if (principles.Contains('S')) observations.Add("s", Responsibility(result with
            {
                Cohesion = CohesionAnalysis.Measure(compilation, result.WholeTypes, result.Cohesion)
            }));
            if (principles == "S") return;
            var declarations = SolidDeclaration.Collect(compilation, result, config.Exclude, cancellationToken);
            if (principles.Contains('O')) observations.Add("o", dispatchProjects is null ? VariantDispatch.Measure(declarations, cancellationToken)
                : ProjectDispatch.Measure(dispatchProjects, documents, typeQuery, config.Exclude, result, cancellationToken));
            if (principles.Contains('L')) observations.Add("l", RejectedContract.Measure(declarations));
            if (principles.Contains('I')) observations.Add("i", InterfaceUsage.Measure(declarations));
            if (principles.Contains('D')) observations.Add("d", DependencyDirection.Measure(declarations, result, config.DependencyBoundaries));
        }
        var metrics = CodeAnalyzer.AnalyzeCore(documents, context, typeQuery, cancellationToken, config.Exclude, Observe);
        return (metrics, observations);
    }

    /// <summary>Summarizes existing state-based cohesion for selected logical types.</summary>
    public static IReadOnlyList<SolidObservation> Responsibility(AnalysisResult analysis)
    {
        var types = analysis.WholeTypes.GroupBy(type => type.FullName, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => new Queue<TypeMetrics>(group), StringComparer.Ordinal);
        return analysis.Cohesion.Select(item =>
        {
            var type = types[item.Type].Dequeue();
            var groups = item.Groups.Select(group => new SolidEvidence(string.Join(", ", group), type.File, type.Line)).ToArray();
            var status = !item.Applicable ? "unavailable" : groups.Length > 1 ? "review" : "observed";
            return new SolidObservation(item.Type, status, item.Reason, groups);
        }).OrderBy(row => row.Subject, StringComparer.Ordinal).ToArray();
    }
}
