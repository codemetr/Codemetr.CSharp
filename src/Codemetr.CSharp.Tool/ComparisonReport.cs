using System.Text.Json;

namespace Codemetr.CSharp.Tool;

internal sealed record ComparisonReport(int Schema, string Tool, string Version, string Command, string Scope, string Runtime,
    ComparisonSettings Settings, ComparisonSide Before, ComparisonSide After, MeasurementChanges MeasurementChanges, IReadOnlyList<CycleChange> TypeCycles,
    IReadOnlyList<CycleChange> NamespaceCycles, IReadOnlyList<CycleReduction> TypeCycleReductions,
    IReadOnlyList<CycleReduction> NamespaceCycleReductions, IReadOnlyList<LayerEdgeChange> LayerEdges, DuplicationComparison Duplication)
{
    public static void Write(CompareOptions options, TextWriter output)
    {
        var beforeRoot = ComparisonSource.Root(options.Before, "before");
        var afterRoot = ComparisonSource.Root(options.After, "after");
        var (config, settings) = ComparisonSettings.Read(options, beforeRoot, afterRoot);
        var before = ComparisonSource.Measure(beforeRoot, "before", options.BeforeRevision, config, options.Layers);
        var after = ComparisonSource.Measure(afterRoot, "after", options.AfterRevision, config, options.Layers, retainLocations: true);
        var ambiguities = before.Ambiguities.Concat(after.Ambiguities).Distinct().ToArray();
        var changes = MeasurementChanges.Between(before, after);
        var origins = new ComparisonOrigins(before, after);
        var cycles = CycleChanges.Measure(before, after, ambiguities, origins);
        var reductions = CycleReductions.Measure(before, after, ambiguities);
        var report = new ComparisonReport(1, "codemetr-csharp", CodemetrService.Version, CompareOptions.Command,
            before.Graph.Scope, Environment.Version.ToString(), settings, before.Side, after.Side, changes,
            cycles.Types, cycles.Namespaces, reductions.Types, reductions.Namespaces,
            ArchitectureChanges.LayerEdges(before, after, options.Layers, origins),
            DuplicationAnalyzer.Compare(before.Documents, after.Documents, options.MinimumTokens));
        if (options.Format == CliOptions.Text) ComparisonText.Write(report, output);
        else output.WriteLine(JsonSerializer.Serialize(report, CodemetrJson.Options));
    }
}
