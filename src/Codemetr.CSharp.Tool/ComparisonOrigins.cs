namespace Codemetr.CSharp.Tool;

internal sealed record ReferenceOrigin(string Kind, ReferenceLocation? BeforeLocation = null, string? Reason = null)
{
    public const string Existing = "existing";
    public const string NewInScope = "newInScope";
    public const string NewInCode = "newInCode";
    public const string NotComparable = "notComparable";

    public static string Summarize(IEnumerable<string> origins)
    {
        var changes = origins.Where(kind => kind != Existing).Distinct().ToArray();
        if (changes.Contains(NotComparable)) return NotComparable;
        return changes.Length > 1 ? "mixed" : changes.SingleOrDefault() ?? Existing;
    }
}

internal sealed record MeasurementChanges(IReadOnlyList<string> Entered, IReadOnlyList<string> Left)
{
    public static MeasurementChanges Between(ComparisonSource before, ComparisonSource after) =>
        new(OnlyMeasuredIn(after, before), OnlyMeasuredIn(before, after));

    static string[] OnlyMeasuredIn(ComparisonSource selected, ComparisonSource other) =>
        selected.Documents.Select(document => document.Path).Except(other.Documents.Select(document => document.Path), StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToArray();
}

internal sealed class ComparisonOrigins(ComparisonSource before, ComparisonSource after)
{
    readonly HashSet<string> beforePaths = before.Documents.Select(document => document.Path).ToHashSet(StringComparer.Ordinal);
    readonly IReadOnlyDictionary<string, HashSet<string>> beforeEdges = before.Graph.Types.ToDictionary(
        type => type.Type, type => type.Outgoing.ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);

    // Check an apparent code change on the shared set of compiler input paths.
    // A rename or an excluded file can change binding without changing the reference.
    readonly Lazy<ComparisonBindings?> priorCommon = new(() => before.Bindings.RestrictToSharedFiles(after.Bindings));
    readonly Lazy<ComparisonBindings?> currentCommon = new(() => after.Bindings.RestrictToSharedFiles(before.Bindings));

    public ReferenceOrigin Explain(string from, string to, bool comparable)
    {
        if (!comparable) return Unknown("ambiguousIdentity");
        var oldFrom = before.Bindings.Find(from);
        var oldTo = before.Bindings.Find(to);
        if (oldFrom is null || oldTo is null) return Unknown("missingOrAmbiguousPriorDeclaration");
        var newFrom = after.Bindings.Find(from);
        var newTo = after.Bindings.Find(to);
        if (newFrom is null || newTo is null || !oldFrom.Matches(newFrom) || !oldTo.Matches(newTo))
            return Unknown("unmatchedDeclaration");
        if (beforeEdges.TryGetValue(from, out var outgoing) && outgoing.Contains(to))
            return new(ReferenceOrigin.Existing);
        if (oldFrom.LocationOf(oldTo) is { } location)
            return ScopeExplains(from, to, location) ? new(ReferenceOrigin.NewInScope, location) : Unknown("priorProjectionUnavailable");
        if (!newFrom.WasLoadedIn(before.Bindings) || !newTo.WasLoadedIn(before.Bindings))
            return Unknown("unavailablePriorDeclarationFile");
        if (!oldFrom.IsComplete || !oldTo.IsComplete) return Unknown("incompletePriorBinding");
        if (priorCommon.Value?.Confirms(from, to, oldFrom, oldTo, exists: false) == false
            || currentCommon.Value?.Confirms(from, to, newFrom, newTo, exists: true) == false)
            return Unknown("measurementAffectsBinding");
        return new(ReferenceOrigin.NewInCode);
    }

    bool ScopeExplains(string from, string to, ReferenceLocation location) =>
        !beforePaths.Contains(location.File) || !beforeEdges.ContainsKey(from) || !beforeEdges.ContainsKey(to);

    static ReferenceOrigin Unknown(string reason) => new(ReferenceOrigin.NotComparable, Reason: reason);
}
