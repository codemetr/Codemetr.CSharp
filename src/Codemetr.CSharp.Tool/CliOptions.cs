namespace Codemetr.CSharp.Tool;

/// <summary>Parsed command line.</summary>
internal sealed record CliOptions(string Command, CodemetrRequest Request, string Format)
{
    public const string Json = "json", Text = "text";

    public const string Usage = """
        codemetr-csharp - C# code metrics per class and member, as a quality guard for local runs and CI

        Usage:
          codemetr-csharp analyze  [PATH...] [options]   metrics of every type, plus violations (exit 0 unless input error)
          codemetr-csharp check    [PATH...] [options]   guard: exit 1 on new/worsened violations or a stale baseline
          codemetr-csharp baseline [PATH...] [options]   record current violations as tolerated debt (ratchet)
          codemetr-csharp compare  --before DIR --after DIR [options]   advisory architecture and duplication deltas
          codemetr-csharp compare  --help

        Options:
          --root DIR          base for relative paths, codemetr.json and codemetr.baseline.json (default: current directory)
          --type NAME         only types with this simple name, full name or full-name suffix
          --files-from FILE   additional file list, one path per line ('-' = stdin); missing and non-.cs entries are skipped
          --config FILE       rules file (default: ROOT/codemetr.json if present, else built-in defaults)
          --baseline FILE     baseline file (default: ROOT/codemetr.baseline.json)
          --format json|text  output format (default: json)
          --include-metrics   check: include per-type metrics in the report
          --mutation-report FILE  import a Stryker mutation-testing-elements v1/v2 JSON report (advisory)
          --solid                 analyze: report observations for all supported SOLID principles
          --project-context FILE   bind all requested SOLID principles using evaluated compiler inputs (repeatable)
          --dispatch-context FILE  bind O using evaluated MSBuild CscCommandLineArgs JSON (repeatable)
          --solid-principle P     analyze: S, O, L, I or D; check: D enforces configured namespace boundaries
          --duplication           analyze: report C# code clones (incompatible with --type)
          --duplication-min-tokens N  minimum clone size (default: 50; requires --duplication)
          --top N             maximum entries per type/member hotspot list (default: 10)

        Exit codes: 0 passed, 1 findings, 2 input or usage error.
        """;

    public static CliOptions Parse(string[] args, TextReader stdin)
    {
        if (args.Length == 0) throw new ArgumentException("Missing command");
        var command = args[0];
        if (command is not (CodemetrService.Analyze or CodemetrService.Check or CodemetrService.RecordBaseline))
            throw new ArgumentException($"Unknown command '{command}'");
        var root = Environment.CurrentDirectory;
        string? type = null, config = null, baseline = null, mutation = null;
        var format = Json;
        var includeMetrics = false;
        var duplication = false;
        string? solid = null;
        int? minimumTokens = null;
        var top = CodemetrService.DefaultTop;
        var dispatchContexts = new List<string>();
        var projectContexts = new List<string>();
        var paths = new List<string>();
        var listed = new List<string>();
        var hasFileList = false;
        for (var index = 1; index < args.Length; index++)
        {
            string Value() => ReadValue(args, ref index);
            switch (args[index])
            {
                case "--root": root = Value(); break;
                case "--type": type = Value(); break;
                case "--config": config = Value(); break;
                case "--mutation-report": mutation = Value(); break;
                case "--baseline": baseline = Value(); break;
                case "--include-metrics": includeMetrics = true; break;
                case "--project-context": projectContexts.Add(Value()); break;
                case "--dispatch-context": dispatchContexts.Add(Value()); break;
                case "--solid": solid = SolidSelection.All(command); break;
                case "--solid-principle": solid = SolidSelection.Parse(command, Value()); break;
                case "--duplication": duplication = true; break;
                case "--duplication-min-tokens": minimumTokens = ParseMinimumTokens(Value()); break;
                case "--format": format = ParseFormat(Value()); break;
                case "--top": top = ParseTop(Value()); break;
                case "--files-from":
                    var source = Value();
                    hasFileList = true;
                    var lines = source == "-" ? ReadLines(stdin) : File.ReadAllLines(source);
                    listed.AddRange(lines.Select(line => line.Trim()).Where(line => line.Length > 0));
                    break;
                default:
                    if (args[index].StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"Unknown option '{args[index]}'");
                    paths.Add(args[index]);
                    break;
            }
        }
        return new CliOptions(command, new CodemetrRequest
        {
            Root = root, Paths = paths, ListedFiles = listed, HasFileList = hasFileList, Type = type, ConfigPath = config, BaselinePath = baseline,
            DispatchContexts = SolidSelection.Contexts(solid, dispatchContexts),
            ProjectContexts = SolidSelection.Projects(solid, projectContexts, dispatchContexts), Solid = solid, IncludeMetrics = includeMetrics, Top = top, MutationReport = mutation,
            DuplicationMinimumTokens = DuplicationMinimum(command, type, duplication, minimumTokens),
        }, format);
    }

    static int ParseTop(string text) => int.TryParse(text, out var count) && count >= 0
        ? count : throw new ArgumentException("--top must be a non-negative integer");

    internal static string ReadValue(string[] args, ref int index) =>
        index + 1 < args.Length && !string.IsNullOrWhiteSpace(args[index + 1])
            ? args[++index] : throw new ArgumentException($"Missing value for {args[index]}");

    internal static string ParseFormat(string value) => value is Json or Text
        ? value : throw new ArgumentException("--format must be json or text");

    internal static int ParseMinimumTokens(string text) => int.TryParse(text, out var count) && count > 0
        ? count : throw new ArgumentException("--duplication-min-tokens must be a positive integer");

    static int? DuplicationMinimum(string command, string? type, bool enabled, int? minimumTokens)
    {
        if (!enabled && minimumTokens.HasValue)
            throw new ArgumentException("--duplication-min-tokens requires --duplication");
        if (!enabled) return null;
        if (command != CodemetrService.Analyze) throw new ArgumentException("--duplication is only supported by analyze");
        if (type is not null) throw new ArgumentException("--duplication cannot be combined with --type; select files or directories");
        return minimumTokens ?? DuplicationAnalyzer.DefaultMinimumTokens;
    }

    static IEnumerable<string> ReadLines(TextReader reader)
    {
        while (reader.ReadLine() is { } line) yield return line;
    }
}
