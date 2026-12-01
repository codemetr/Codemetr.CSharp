namespace Codemetr.CSharp.Tool;

internal static class SolidSelection
{
    public static string Parse(string command, string value)
    {
        if (command == CodemetrService.Check && value.Equals("D", StringComparison.OrdinalIgnoreCase)) return "D";
        if (command != CodemetrService.Analyze)
            throw new ArgumentException("SOLID observations require analyze");
        if (value.Length != 1 || !SolidAnalysis.Principles.Contains(value, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("--solid-principle expects one of " + SolidAnalysis.Principles);
        return value.ToUpperInvariant();
    }

    public static CodemetrReport ApplyVerdict(string command, CodemetrReport report)
    {
        if (command != CodemetrService.Check || report.Solid is null) return report;
        var rows = report.Solid["d"];
        return report with { Passed = report.Passed && rows.All(row => row.Status == "observed") };
    }

    public static bool Incomplete(CodemetrReport report) => report.Command == CodemetrService.Check
        && report.Solid is { } solid && solid["d"].Any(row => row.Status == "unavailable");

    public static IReadOnlyList<string> Contexts(string? solid, List<string> contexts)
    {
        if (contexts.Count > 0 && solid?.Contains('O') != true)
            throw new ArgumentException("--dispatch-context requires --solid or --solid-principle O");
        return contexts;
    }

    public static IReadOnlyList<string> Projects(string? solid, List<string> projects, List<string> dispatch)
    {
        if (projects.Count > 0 && (solid is null || dispatch.Count > 0))
            throw new ArgumentException("--project-context requires SOLID analysis and cannot be combined with --dispatch-context");
        return projects;
    }

    public static string All(string command) => command == CodemetrService.Analyze ? SolidAnalysis.Principles
        : throw new ArgumentException("SOLID observations require analyze");
}
