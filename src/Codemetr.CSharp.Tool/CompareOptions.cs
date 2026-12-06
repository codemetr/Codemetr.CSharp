using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp.Tool;

internal sealed record LayerMapping(string Name, string Namespace)
{
    public static LayerMapping Parse(string value)
    {
        var parts = value.Split('=', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || parts[0].Length == 0 || !parts[1].Split('.').All(SyntaxFacts.IsValidIdentifier))
            throw new ArgumentException("--layer must be NAME=NAMESPACE, with a dotted C# namespace");
        return new(parts[0], parts[1]);
    }
}

internal sealed record CompareOptions(string Before, string After, string? BeforeRevision, string? AfterRevision,
    string? Config, string Format, int MinimumTokens, IReadOnlyList<LayerMapping> Layers)
{
    public const string Command = "compare";

    public const string Usage = """
        codemetr-csharp compare --before DIR --after DIR [options]

        Compare full C# source trees using the same measurement settings.
          --before-revision LABEL    optional caller-supplied label for the earlier tree
          --after-revision LABEL     optional caller-supplied label for the later tree
          --config FILE              shared configuration, relative to the working directory
          --layer NAME=NAMESPACE     layer name and dotted namespace prefix (repeatable)
          --duplication-min-tokens N minimum clone size (default: 50)
          --format json|text         output format (default: json)

        Exit codes: 0 report produced, 2 invalid or incompatible inputs.
        """;

    public static CompareOptions Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var layers = new List<LayerMapping>();
        for (var index = 1; index < args.Length; index++)
        {
            var option = args[index];
            if (option is not ("--before" or "--after" or "--before-revision" or "--after-revision" or "--config" or
                "--layer" or "--duplication-min-tokens" or "--format"))
                throw new ArgumentException($"Unknown compare option '{option}'");
            var value = CliOptions.ReadValue(args, ref index);
            if (option == "--layer") layers.Add(LayerMapping.Parse(value));
            else if (!values.TryAdd(option, value)) throw new ArgumentException($"Repeated option '{option}'");
        }
        if (!values.TryGetValue("--before", out var before) || !values.TryGetValue("--after", out var after))
            throw new ArgumentException("compare requires --before DIR and --after DIR");
        if (layers.Select(layer => layer.Namespace).Distinct(StringComparer.Ordinal).Count() != layers.Count)
            throw new ArgumentException("Each --layer namespace prefix may be specified only once");
        return new(before, after, values.GetValueOrDefault("--before-revision"), values.GetValueOrDefault("--after-revision"),
            values.GetValueOrDefault("--config"), CliOptions.ParseFormat(values.GetValueOrDefault("--format", CliOptions.Json)),
            values.TryGetValue("--duplication-min-tokens", out var minimum) ? CliOptions.ParseMinimumTokens(minimum) : DuplicationAnalyzer.DefaultMinimumTokens,
            layers.OrderByDescending(layer => layer.Namespace.Length).ThenBy(layer => layer.Namespace, StringComparer.Ordinal).ToArray());
    }
}
