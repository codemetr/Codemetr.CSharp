using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Codemetr.CSharp.Tool;

internal sealed record ComparisonSide(string? Revision, string SourceSha256, int Files, IReadOnlyList<string> SkippedFiles,
    int ContextFiles, int Types, int StandardFindings, int CyclicTypeGroups, int CyclicNamespaceGroups,
    AnalysisCompleteness? Completeness, IReadOnlyList<string> AmbiguousTypes, IReadOnlyList<string> UnassignedNamespaces,
    IReadOnlyList<string> Warnings);

internal sealed record ComparisonSource(IReadOnlyList<SourceDocument> Documents, DependencyGraph Graph, ComparisonSide Side,
    IReadOnlyList<AmbiguousType> Ambiguities, IReadOnlyDictionary<(string From, string To), EdgeReference> References,
    ComparisonBindings Bindings)
{
    public static ComparisonSource Measure(string root, string side, string? revision, CodemetrConfig config,
        IReadOnlyList<LayerMapping> layers, bool retainLocations = false)
    {
        var skipped = new SortedSet<string>(StringComparer.Ordinal);
        var documents = SourceCollector.Collect(root, ["."], config.Exclude, skipped: skipped);
        var selectedPaths = documents.Select(document => document.Path).ToHashSet(StringComparer.Ordinal);
        var context = SourceCollector.CollectContext(root, config.Context).Where(document => !selectedPaths.Contains(document.Path)).ToArray();
        // Both sides use the same verified graph. Only the after side needs to retain locations.
        ComparisonBindings? bindings = null;
        var result = CodeAnalyzer.AnalyzeCore(documents, context, null, default, config.Exclude,
            (compilation, _) => bindings = new ComparisonBindings(compilation), captureLocations: true);
        if (result.ParseErrors.FirstOrDefault() is { } error)
            throw new InvalidDataException($"Comparison input '{side}' has {result.ParseErrors.Count} file(s) with syntax errors; first at {error.File}:{error.Line} ({error.Id})");
        var graph = result.Dependencies ?? throw new InvalidOperationException("Missing source dependency graph");
        var findings = config.AggregatePartialTypes ? GuardEvaluator.EvaluateWhole(result.WholeTypes, config) : GuardEvaluator.Evaluate(result.Types, config);
        var ambiguousNames = graph.AmbiguousTypes.ToHashSet(StringComparer.Ordinal);
        var ambiguities = result.WholeTypes.Where(type => ambiguousNames.Contains(type.FullName))
            .Select(type => new AmbiguousType(type.FullName, type.Namespace)).Distinct().ToArray();
        var references = retainLocations ? EdgeReference.Index(result.DependencyLocations!) : [];
        return new(documents, graph, new(revision, Fingerprint(documents, context), documents.Count, skipped.ToArray(),
            context.Length, result.Types.Count, findings.Count, graph.TypeCycles.Count, graph.NamespaceCycles.Count,
            result.Completeness, graph.AmbiguousTypes, ArchitectureChanges.Unassigned(graph, layers), result.Warnings), ambiguities, references, bindings!);
    }

    public static string Root(string supplied, string side)
    {
        var root = Path.GetFullPath(supplied);
        return Directory.Exists(root) ? root : throw new DirectoryNotFoundException($"Comparison root '{side}' not found: {supplied}");
    }

    static string Fingerprint(IReadOnlyList<SourceDocument> documents, IReadOnlyList<SourceDocument> context)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendDocuments(hash, "selected", documents);
        AppendDocuments(hash, "context-only", context);
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    static void AppendDocuments(IncrementalHash hash, string scope, IReadOnlyList<SourceDocument> documents)
    {
        AppendString(hash, scope);
        AppendInt(hash, documents.Count);
        foreach (var document in documents.OrderBy(document => document.Path, StringComparer.Ordinal))
        {
            AppendString(hash, document.Path);
            AppendString(hash, document.Text);
        }
    }

    static void AppendString(IncrementalHash hash, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        AppendInt(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    static void AppendInt(IncrementalHash hash, int value)
    {
        Span<byte> size = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(size, value);
        hash.AppendData(size);
    }
}

internal sealed record ComparisonSettings(string ConfigSha256, IReadOnlyList<string> Context, IReadOnlyList<string> Exclude,
    int DuplicationMinimumTokens, IReadOnlyList<LayerMapping> Layers)
{
    public static (CodemetrConfig Config, ComparisonSettings Settings) Read(CompareOptions options, string before, string after)
    {
        var config = options.Config is { } file ? Normalize(CodemetrConfig.Load(Path.GetFullPath(file))) : Automatic(before, after);
        if (config.Context.Any(directory => OutsideRoot(before, directory) || OutsideRoot(after, directory)))
            throw new InvalidDataException("Comparison context directories must be relative to and contained in both source roots");
        var digest = Convert.ToHexStringLower(SHA256.HashData(Serialize(config)));
        return (config, new(digest, config.Context, config.Exclude, options.MinimumTokens, options.Layers));
    }

    static CodemetrConfig Automatic(string before, string after)
    {
        var first = Normalize(CodemetrService.LoadConfig(before, null));
        var second = Normalize(CodemetrService.LoadConfig(after, null));
        return Serialize(first).AsSpan().SequenceEqual(Serialize(second)) ? first
            : throw new InvalidDataException("Source roots are not comparable because their automatic codemetr.json settings differ; supply one shared --config FILE");
    }

    static CodemetrConfig Normalize(CodemetrConfig config) => config with
    {
        Context = Unordered(config.Context),
        Exclude = Unordered(config.Exclude),
        DependencyBoundaries = config.DependencyBoundaries.Distinct().OrderBy(rule => rule.FromNamespace, StringComparer.Ordinal)
            .ThenBy(rule => rule.ForbiddenNamespace, StringComparer.Ordinal).ToArray(),
    };

    static string[] Unordered(IEnumerable<string> values) => values.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    static bool OutsideRoot(string root, string directory)
    {
        var relative = Path.GetRelativePath(root, Path.GetFullPath(directory, root));
        return Path.IsPathRooted(directory) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    static byte[] Serialize(CodemetrConfig config) => JsonSerializer.SerializeToUtf8Bytes(config, CodemetrJson.Options);
}
