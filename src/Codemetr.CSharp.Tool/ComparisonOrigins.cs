namespace Codemetr.CSharp.Tool;

internal sealed record ReferenceOrigin(string Kind, ReferenceLocation? BeforeLocation = null, string? Reason = null)
{
    public const string Existing = "existing";
    public const string NewInScope = "newInScope";
    public const string NewInCode = "newInCode";
    public const string NotComparable = "notComparable";
}

internal sealed record MeasurementChanges(IReadOnlyList<string> Entered, IReadOnlyList<string> Left)
{
    public static MeasurementChanges Between(ComparisonSource before, ComparisonSource after) =>
        new(Transition(before, after), Transition(after, before));

    static string[] Transition(ComparisonSource skipped, ComparisonSource measured) =>
        measured.Documents.Select(document => document.Path).Intersect(skipped.Side.SkippedFiles, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToArray();
}

internal sealed class ComparisonOrigins(ComparisonSource before, ComparisonSource after)
{
    readonly HashSet<string> beforePaths = before.Documents.Select(document => document.Path).ToHashSet(StringComparer.Ordinal);
    readonly IReadOnlyDictionary<string, HashSet<string>> beforeEdges = before.Graph.Types.ToDictionary(
        type => type.Type, type => type.Outgoing.ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);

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
        return oldFrom.IsComplete && oldTo.IsComplete
            ? new(ReferenceOrigin.NewInCode) : Unknown("incompletePriorBinding");
    }

    bool ScopeExplains(string from, string to, ReferenceLocation location) =>
        !beforePaths.Contains(location.File) || !beforeEdges.ContainsKey(from) || !beforeEdges.ContainsKey(to);

    static ReferenceOrigin Unknown(string reason) => new(ReferenceOrigin.NotComparable, Reason: reason);
}
