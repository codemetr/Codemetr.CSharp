namespace Codemetr.CSharp.Tool;

internal static class ComparisonText
{
    public static void Write(ComparisonReport report, TextWriter output)
    {
        output.WriteLine($"Architecture and duplication comparison (Codemetr {report.Version}, .NET {report.Runtime})");
        output.WriteLine($"Scope: {report.Scope}");
        var settings = report.Settings;
        output.WriteLine($"Configuration SHA-256: {settings.ConfigSha256}; clone threshold: {settings.DuplicationMinimumTokens} tokens");
        OutputSide(output, "Before", report.Before);
        OutputSide(output, "After", report.After);
        OutputMeasurementChanges(output, report.MeasurementChanges);
        OutputCycles(output, "Type cycles", report.TypeCycles, namespaces: false);
        OutputCycles(output, "Namespace cycles", report.NamespaceCycles, namespaces: true);
        OutputReductions(output, "Type cycle reductions", report.TypeCycleReductions);
        OutputReductions(output, "Namespace cycle reductions", report.NamespaceCycleReductions);
        OutputLayerEdges(output, report.LayerEdges, settings.Layers.Count == 0);
        OutputDuplication(output, report.Duplication);
    }

    static void OutputMeasurementChanges(TextWriter output, MeasurementChanges changes)
    {
        if (changes.Entered.Count > 0) output.WriteLine($"Entered measurement: {string.Join(", ", changes.Entered)}");
        if (changes.Left.Count > 0) output.WriteLine($"Left measurement: {string.Join(", ", changes.Left)}");
    }

    static void OutputSide(TextWriter output, string label, ComparisonSide side)
    {
        output.WriteLine($"{label}{(side.Revision is null ? "" : $" ({side.Revision})")}: {side.Files} source files, {side.Types} types, " +
            $"{side.StandardFindings} standard findings, {side.CyclicTypeGroups} cyclic type groups, {side.CyclicNamespaceGroups} cyclic namespace groups");
        output.WriteLine($"  Source SHA-256: {side.SourceSha256}; {side.SkippedFiles.Count} skipped files; {side.ContextFiles} context-only files");
        if (side.Completeness is { } coverage)
            output.WriteLine($"  Source binding: {coverage.CompilationErrorCount} compiler errors, {coverage.UnresolvedTypes.Count} unresolved type names, " +
                $"{coverage.InactiveFiles.Count} files with inactive code, {coverage.UnmeasuredPartialDeclarations.Count} unmeasured partial declarations");
        if (side.AmbiguousTypes.Count > 0) output.WriteLine($"  Ambiguous type names: {string.Join(", ", side.AmbiguousTypes)}");
        if (side.UnassignedNamespaces.Count > 0)
            output.WriteLine($"  Namespaces outside mapped layers: {string.Join(", ", side.UnassignedNamespaces.Select(LayerName))}");
        foreach (var warning in side.Warnings) output.WriteLine($"  Warning: {warning}");
    }

    static void OutputCycles(TextWriter output, string heading, IReadOnlyList<CycleChange> cycles, bool namespaces)
    {
        var uncertain = cycles.Where(cycle => cycle.Change == ArchitectureChanges.NotComparable).ToArray();
        output.WriteLine($"{heading} with added cyclic relationships: {cycles.Count - uncertain.Length}");
        foreach (var cycle in cycles.Where(cycle => cycle.Change != ArchitectureChanges.NotComparable))
        {
            var previousSizes = cycle.PreviousGroups.Count == 0 ? "0" : string.Join(" + ", cycle.PreviousGroups.Select(group => group.Count));
            output.WriteLine($"  {cycle.Change} {previousSizes} -> {cycle.Cycle.Nodes.Count}: {string.Join(" -> ", cycle.Cycle.Witness.Select(LayerName))}");
            if (cycle.AddedMembers.Count > 0)
                output.WriteLine($"    Added members: {string.Join(", ", cycle.AddedMembers.Select(LayerName))}");
            if (cycle.PreviousGroups.Count > 1)
                foreach (var group in cycle.PreviousGroups)
                    output.WriteLine($"    Previous group: {string.Join(", ", group.Select(LayerName))}");
            OutputWitness(output, cycle, namespaces);
        }
        if (uncertain.Length == 0) return;
        output.WriteLine($"{heading} not safely comparable: {uncertain.Length}");
        foreach (var cycle in uncertain)
        {
            output.WriteLine($"  {string.Join(" -> ", cycle.Cycle.Witness.Select(LayerName))} ({AmbiguousTypes(cycle.AmbiguousTypes)})");
            OutputWitness(output, cycle, namespaces);
        }
    }

    static void OutputReductions(TextWriter output, string heading, IReadOnlyList<CycleReduction> reductions)
    {
        output.WriteLine($"{heading}: {reductions.Count}");
        foreach (var reduction in reductions)
        {
            var change = reduction.LostPairs is long lost
                ? $"{reduction.Change}: {lost} fewer mutually reachable pairs"
                : "not safely comparable";
            output.WriteLine($"  {change} ({reduction.PreviousMembers.Count} former members)");
            foreach (var group in reduction.RetainedGroups)
                output.WriteLine($"    Retained group ({group.Count}): {string.Join(", ", group.Select(LayerName))}");
            if (reduction.OutsideCycles.Count > 0)
                output.WriteLine($"    Outside cycles: {string.Join(", ", reduction.OutsideCycles.Select(LayerName))}");
            if (reduction.UnverifiedMembers.Count > 0)
                output.WriteLine($"    Unverified members: {string.Join(", ", reduction.UnverifiedMembers.Select(LayerName))}");
        }
    }

    static void OutputWitness(TextWriter output, CycleChange cycle, bool namespaces)
    {
        output.WriteLine($"    witness origin: {OriginLabel(cycle.WitnessOrigin)}");
        foreach (var edge in cycle.WitnessEdges)
        {
            var projection = namespaces ? $"{LayerName(edge.From)} -> {LayerName(edge.To)}: " : "";
            var status = edge.IsNew switch { true => "new", false => "existing", null => "not comparable" };
            var namespaceOrigin = edge.NamespaceOrigin is { } kind ? $" [namespace origin: {OriginLabel(kind)}]" : "";
            output.WriteLine($"    {projection}{edge.FromType} -> {edge.ToType} [{status}] at {Location(edge.Location)}{OriginText(edge.Origin)}{namespaceOrigin}");
        }
    }

    static void OutputLayerEdges(TextWriter output, IReadOnlyList<LayerEdgeChange> edges, bool namespaced)
    {
        var uncertain = edges.Where(edge => edge.ComparisonStatus == ArchitectureChanges.NotComparable).ToArray();
        output.WriteLine($"New cross-layer type edges: {edges.Count - uncertain.Length} ({(namespaced ? "layers are namespaces" : "configured layers")})");
        foreach (var edge in edges.Where(edge => edge.ComparisonStatus != ArchitectureChanges.NotComparable))
        {
            var relationship = edge.NewRelationship switch
            {
                true => " (new layer relationship)",
                false => "",
                null => $" (layer relationship not safely comparable, {AmbiguousTypes(edge.AmbiguousTypes)})",
            };
            output.WriteLine($"  {LayerEdgeLabel(edge)}{relationship} at {Location(edge.Location)}{OriginText(edge.Origin)}");
        }
        if (uncertain.Length == 0) return;
        output.WriteLine($"Cross-layer type edges not safely comparable: {uncertain.Length}");
        foreach (var edge in uncertain)
            output.WriteLine($"  {LayerEdgeLabel(edge)} ({AmbiguousTypes(edge.AmbiguousTypes)}) at {Location(edge.Location)}{OriginText(edge.Origin)}");
    }

    static string OriginText(ReferenceOrigin origin)
    {
        var before = origin.BeforeLocation is { } location ? $"; before at {Location(location)}" : "";
        var reason = origin.Reason is { } code ? $"; {ReasonLabel(code)}" : "";
        return $" [origin: {OriginLabel(origin.Kind)}{before}{reason}]";
    }

    static string OriginLabel(string kind) => kind switch
    {
        ReferenceOrigin.NewInScope => "new in measurement scope",
        ReferenceOrigin.NewInCode => "new in code",
        ReferenceOrigin.NotComparable => "not safely comparable",
        _ => kind,
    };

    static string ReasonLabel(string reason) => reason switch
    {
        "ambiguousIdentity" => "ambiguous graph identity",
        "missingOrAmbiguousPriorDeclaration" => "prior declaration missing or ambiguous",
        "unmatchedDeclaration" => "declarations could not be matched",
        "unavailablePriorDeclarationFile" => "a declaration file was not loaded before",
        "measurementAffectsBinding" => "binding could not be confirmed on shared compiler inputs",
        "priorProjectionUnavailable" => "prior measurement could not be explained",
        _ => "incomplete prior binding",
    };

    static string LayerEdgeLabel(LayerEdgeChange edge) =>
        $"{LayerName(edge.FromLayer)} -> {LayerName(edge.ToLayer)}: {edge.FromType} -> {edge.ToType}";

    static string Location(ReferenceLocation location) => $"{location.File}:{location.Line}";

    static string AmbiguousTypes(IReadOnlyList<string> types) => $"ambiguous types: {string.Join(", ", types)}";

    static void OutputDuplication(TextWriter output, DuplicationComparison duplication)
    {
        output.WriteLine($"Duplicated code lines: {duplication.Before.DuplicatedLines} / {duplication.Before.EligibleLines} -> " +
            $"{duplication.After.DuplicatedLines} / {duplication.After.EligibleLines}");
        foreach (var file in duplication.Files)
        {
            output.WriteLine($"  {file.File}: +{file.AddedLines.Count}, -{file.RemovedLines.Count}");
            if (file.AddedLines.Count > 0) output.WriteLine($"    After: {string.Join(", ", LineRanges(file.AddedLines))}");
            if (file.RemovedLines.Count > 0) output.WriteLine($"    Before: {string.Join(", ", LineRanges(file.RemovedLines))}");
        }
        if (duplication.UncomparedFiles.Count > 0)
            output.WriteLine($"  No exact per-line comparison for: {string.Join(", ", duplication.UncomparedFiles)}");
    }

    static IEnumerable<string> LineRanges(IReadOnlyList<int> lines)
    {
        var first = lines[0];
        var last = first;
        foreach (var line in lines.Skip(1))
        {
            if (line != last + 1)
            {
                yield return Range(first, last);
                first = line;
            }
            last = line;
        }
        yield return Range(first, last);
    }

    static string Range(int first, int last) => first == last ? $"{first}" : $"{first}-{last}";

    static string LayerName(string layer) => layer.Length == 0 ? "<global>" : layer;
}
