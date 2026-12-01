namespace Codemetr.CSharp;

/// <summary>Opt-in observations keyed by lowercase SOLID initial, in principle order.</summary>
public static class SolidAnalysis
{
    /// <summary>Currently supported principle selectors.</summary>
    public const string Principles = "S";

    /// <summary>Summarizes existing state-based cohesion for selected logical types.</summary>
    public static IReadOnlyList<SolidObservation> Responsibility(AnalysisResult analysis)
    {
        var types = analysis.WholeTypes.ToLookup(type => type.FullName, StringComparer.Ordinal);
        return analysis.Cohesion.Select(item =>
        {
            var type = types[item.Type].First();
            var groups = item.Groups.Select(group => new SolidEvidence(string.Join(", ", group), type.File, type.Line)).ToArray();
            var status = !item.Applicable ? "unavailable" : groups.Length > 1 ? "review" : "observed";
            return new SolidObservation(item.Type, status, item.Reason, groups);
        }).OrderBy(row => row.Subject, StringComparer.Ordinal).ToArray();
    }
}
