namespace Codemetr.CSharp.Tool;

internal static class SolidSelection
{
    public static string Parse(string command, string value)
    {
        if (command != CodemetrService.Analyze)
            throw new ArgumentException("SOLID observations require analyze");
        if (value.Length != 1 || !SolidAnalysis.Principles.Contains(value, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("--solid-principle expects one of " + SolidAnalysis.Principles);
        return value.ToUpperInvariant();
    }

    public static string All(string command) => command == CodemetrService.Analyze ? SolidAnalysis.Principles
        : throw new ArgumentException("SOLID observations require analyze");
}
