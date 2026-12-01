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
        var projects = dispatchProjects?.Select(project => new SolidProjectInput(project.AssemblyName ?? "", project));
        var result = AnalyzeDetailed(documents, context, typeQuery, config, principles,
            new SolidContextOptions(projects, DispatchOnly: true), cancellationToken);
        if (typeQuery is not null && projects is not null && result.Coverage?.GetValueOrDefault("o") is { CoveredTypes: 0 }
            && result.Metrics is { DocumentCount: > 0, Types.Count: 0, ParseErrors.Count: 0 })
            throw new InvalidDataException($"No analysed type matches '{typeQuery}'");
        return (result.Metrics, result.Solid);
    }

    /// <summary>Measure source metrics and SOLID with explicit per-principle binding coverage. Full scope validates
    /// configured namespaces against the entire selection. Dispatch-only inputs preserve the original O-only mode.</summary>
    public static SolidMeasurement AnalyzeDetailed(IReadOnlyList<SourceDocument> documents, IReadOnlyList<SourceDocument> context,
        string? typeQuery, CodemetrConfig config, string? principles, SolidContextOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (principles is null)
            return new(CodeAnalyzer.Analyze(documents, context, typeQuery, cancellationToken, config.Exclude), null, null);
        if (principles.Length == 0 || principles.Any(letter => !Principles.Contains(letter)))
            throw new ArgumentException("Expected SOLID principle initials", nameof(principles));

        var rows = new Dictionary<string, IReadOnlyList<SolidObservation>>();
        var coverage = new Dictionary<string, SolidCoverage>();
        void Observe(CSharpCompilation compilation, AnalysisResult result)
        {
            var source = new Lazy<SolidInputScope>(() =>
                SolidInputScope.Source(compilation, documents, result, config.Exclude, typeQuery, cancellationToken));
            var captured = options?.Projects is { } inputs ? new Lazy<SolidInputScope>(() =>
                SolidInputScope.Projects(inputs, documents, config.Exclude, typeQuery, cancellationToken)) : null;
            foreach (var principle in Principles.Where(principles.Contains))
            {
                var scope = captured is not null && (options?.DispatchOnly != true || principle == 'O') ? captured.Value : source.Value;
                var key = char.ToLowerInvariant(principle).ToString();
                rows[key] = SolidMeasurementRules.Measure(principle, scope, compilation, result, config.DependencyBoundaries, options?.FullScope == true, cancellationToken);
                coverage[key] = scope.Coverage.For(principle, rows[key], scope.ConflictingAssemblies);
            }
        }
        var metrics = CodeAnalyzer.AnalyzeCore(documents, context, typeQuery, cancellationToken, config.Exclude, Observe);
        return new(metrics, rows, coverage);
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
