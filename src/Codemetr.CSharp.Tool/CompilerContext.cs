using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp.Tool;

/// <summary>Read evaluated compiler inputs without executing build targets, analyzers or generators.</summary>
internal static class CompilerContext
{
    public static IEnumerable<SolidProjectInput>? ReadInputs(string root, IReadOnlyList<string> files, CancellationToken token) =>
        files.Count == 0 ? null : DistinctInputs(root, files, token);

    static IEnumerable<SolidProjectInput> DistinctInputs(string root, IReadOnlyList<string> files, CancellationToken token)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files.Select(path => Path.GetFullPath(path, root)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            using var stream = File.OpenRead(file);
            if (!seen.Add(Convert.ToHexString(SHA256.HashData(stream)))) continue;
            stream.Position = 0;
            yield return new(CodemetrService.Relative(root, file), Read(root, file, stream, token));
        }
    }

    static CSharpCompilation Read(string root, string file, Stream stream, CancellationToken token)
    {
        using var doc = JsonDocument.Parse(stream);
        var properties = doc.RootElement.GetProperty("Properties");
        var directory = properties.GetProperty("MSBuildProjectDirectory").GetString();
        var name = properties.GetProperty("AssemblyName").GetString();
        if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathFullyQualified(directory) || string.IsNullOrWhiteSpace(name))
            throw new InvalidDataException($"Missing project directory or assembly name in {file}");
        var items = doc.RootElement.GetProperty("Items").GetProperty("CscCommandLineArgs").EnumerateArray();
        var args = CSharpCommandLineParser.Default.Parse(items.Select(item => item.GetProperty("Identity").GetString()
            ?? throw new InvalidDataException($"Empty compiler argument in {file}")), directory, null);
        var error = args.Errors.FirstOrDefault(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        if (error is not null || args.SourceFiles.Length == 0)
            throw new InvalidDataException($"Invalid compiler context {file}: {error?.ToString() ?? "no source files"}");
        var trees = args.SourceFiles.Select(source =>
        {
            token.ThrowIfCancellationRequested();
            using var input = File.OpenRead(Path.GetFullPath(source.Path, directory));
            return CSharpSyntaxTree.ParseText(SourceText.From(input, args.Encoding), args.ParseOptions,
                CodemetrService.Relative(root, Path.GetFullPath(source.Path, directory)), token);
        });
        var references = args.MetadataReferences.Select(reference => Resolve(directory, args, reference));
        return CSharpCompilation.Create(name, trees, references, args.CompilationOptions);
    }

    static PortableExecutableReference Resolve(string directory, CSharpCommandLineArguments args, CommandLineReference reference)
    {
        var path = args.ReferencePaths.Prepend(directory).Select(folder => Path.GetFullPath(reference.Reference, folder)).FirstOrDefault(File.Exists);
        if (path is null) throw new FileNotFoundException($"Missing compiler reference: {reference.Reference}");
        return MetadataReference.CreateFromFile(path, reference.Properties);
    }
}
