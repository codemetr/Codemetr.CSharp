using System.Globalization;

namespace Codemetr.CSharp.Tool;

/// <summary>Renders advisory measurements without changing the guard verdict.</summary>
internal static class AdvisoryTextReport
{
    public static void Write(CodemetrReport report, TextWriter output)
    {
        if (report.Completeness is { } completeness)
        {
            output.WriteLine($"Analysis scope: {completeness.Scope}");
            output.WriteLine($"Analysis limits: {completeness.CompilationErrorCount} compilation errors, {completeness.UnresolvedTypes.Count} unresolved coupling names, "
                + $"{completeness.UnmeasuredPartialDeclarations.Count} unmeasured partial parts, {completeness.InactiveFiles.Count} files with inactive code");
        }
        foreach (var type in report.WholeTypes ?? [])
        {
            if (type.Declarations.Count > 1)
                output.WriteLine($"Whole partial type {type.FullName}: {type.Declarations.Count(site => site.Measured)} measured parts, "
                    + $"{type.PublicMethodCount} public methods, {type.InstanceFieldCount} fields, coupling {type.ClassCoupling}");
            if (type.Members.Count > 0)
                output.WriteLine($"Cognitive complexity {type.FullName}: max {type.Members.Max(member => member.CognitiveComplexity)} (advisory C# heuristic)");
        }
        if (report.Dependencies is { } graph)
        {
            output.WriteLine($"Dependency scope: {graph.Scope}");
            foreach (var cycle in graph.TypeCycles) output.WriteLine("Type cycle: " + string.Join(" -> ", cycle.Witness));
            foreach (var cycle in graph.NamespaceCycles) output.WriteLine("Namespace cycle: " + string.Join(" -> ", cycle.Witness));
        }
        foreach (var cohesion in report.Cohesion ?? [])
            if (cohesion.Applicable && cohesion.Groups.Count > 1)
                output.WriteLine($"Cohesion {cohesion.Type}: {cohesion.Groups.Count} disconnected instance-method groups (advisory)");
        if (report.Solid is { } solid) WriteSolid(solid, report.SolidCoverage, output);
        if (report.Duplication is { } duplication)
            WriteDuplication(duplication, output);
        if (report.Mutation is { } mutation)
            output.WriteLine($"Imported mutation score: {mutation.Score?.ToString("F2", CultureInfo.InvariantCulture) ?? "unavailable"}; "
                + $"detected {mutation.Detected}, undetected {mutation.Undetected}, excluded/pending {mutation.Excluded}; SHA256 {mutation.Sha256}; {mutation.Scope}");
    }

    static void WriteSolid(IReadOnlyDictionary<string, IReadOnlyList<SolidObservation>> solid,
        IReadOnlyDictionary<string, SolidCoverage>? coverage, TextWriter output)
    {
        foreach (var (principle, rows) in solid)
        {
            output.WriteLine($"SOLID {principle.ToUpperInvariant()}: {rows.Count} observation(s)");
            if (coverage?.TryGetValue(principle, out var scope) == true)
                WriteScope(scope, output);
            foreach (var row in rows)
            {
                output.WriteLine($"  {row.Subject} [{row.Status}]: {row.Detail}");
                if (row.InterfaceMembers is { } members) output.WriteLine($"    Interface members: {string.Join(", ", members)}");
                foreach (var consumer in row.Consumers ?? []) output.WriteLine($"    {consumer.Type} uses {string.Join(", ", consumer.Operations ?? consumer.Members)}");
                foreach (var site in row.Evidence) output.WriteLine($"    {site.File}:{site.Line} {site.Description}");
            }
        }
    }

    static void WriteScope(SolidCoverage scope, TextWriter output)
    {
        output.WriteLine($"  Context: {scope.Context}; {scope.CoveredFiles}/{scope.SelectedFiles} files, {scope.CoveredTypes} covered types, "
            + $"{scope.CompilationErrors} compiler errors, {scope.ReviewObservations} review, {scope.ViolationObservations} violation, {scope.UnavailableObservations} unavailable.");
        foreach (var input in scope.Inputs) output.WriteLine($"    Capture: {input}");
        foreach (var file in scope.UncoveredFiles) output.WriteLine($"    Uncovered: {file}");
        foreach (var file in scope.UnmeasuredPartialFiles) output.WriteLine($"    Unmeasured partial: {file}");
        foreach (var file in scope.UnparsedFiles) output.WriteLine($"    Unparsed: {file}");
        foreach (var file in scope.InactiveFiles) output.WriteLine($"    Inactive source: {file}");
        foreach (var limit in scope.Limits) output.WriteLine($"    {limit}");
    }

    static void WriteDuplication(DuplicationResult result, TextWriter output)
    {
        output.WriteLine($"Duplication ({result.Scope}, minimum {result.MinimumTokens} tokens): {result.Groups.Count} clone group(s), "
            + $"{result.FilesWithClones}/{result.Files.Count} selected files with clones ({FormatPercentage(result.FilePercentage)}), {result.CorpusFileCount} corpus files");
        var total = result.LineDuplication;
        output.WriteLine($"  Duplicated code lines: {total.DuplicatedLines}/{total.EligibleLines} ({FormatPercentage(total.Percentage)})");
        foreach (var file in result.Files)
        {
            var lines = file.LineDuplication;
            output.WriteLine($"  {file.File}: {file.OccurrenceCount} occurrence(s), "
                + $"{lines.DuplicatedLines}/{lines.EligibleLines} duplicated code lines ({FormatPercentage(lines.Percentage)})");
        }
        foreach (var group in result.Groups)
        {
            output.WriteLine($"  Clone ({group.TokenCount} tokens):");
            foreach (var occurrence in group.Occurrences)
                output.WriteLine($"    {occurrence.File}:{occurrence.StartLine}:{occurrence.StartColumn}-{occurrence.EndLine}:{occurrence.EndColumn}");
        }
        foreach (var file in result.UnparsedFiles)
            output.WriteLine($"  Syntax errors, omitted: {file}");
        foreach (var file in result.InactiveFiles)
            output.WriteLine($"  Contains inactive code: {file}");
    }

    static string FormatPercentage(double? percentage) => percentage is { } value
        ? value.ToString("F2", CultureInfo.InvariantCulture) + "%"
        : "unavailable";
}
