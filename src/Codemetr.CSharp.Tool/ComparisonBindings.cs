using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp.Tool;

/// <summary>Prior reference evidence from the original compilation, including its loaded context.</summary>
internal sealed class ComparisonBindings(CSharpCompilation compilation)
{
    readonly Lazy<ILookup<string, SourcePart>> parts = new(() => Index(compilation));
    readonly Lazy<HashSet<string>> files = new(() => compilation.SyntaxTrees.Select(tree => tree.FilePath).ToHashSet(StringComparer.Ordinal));
    readonly Dictionary<string, SourceTypeBinding?> types = new(StringComparer.Ordinal);

    public bool Contains(string path) => files.Value.Contains(path);

    public SourceTypeBinding? Find(string name)
    {
        if (!types.TryGetValue(name, out var type))
        {
            type = SourceTypeBinding.Unique(parts.Value[name].ToArray());
            types.Add(name, type);
        }
        return type;
    }

    public ComparisonBindings? Without(IEnumerable<string> paths)
    {
        var excluded = paths.ToHashSet(StringComparer.Ordinal);
        var trees = compilation.SyntaxTrees.Where(tree => excluded.Contains(tree.FilePath)).ToArray();
        return trees.Length == 0 ? null : new ComparisonBindings(compilation.RemoveSyntaxTrees(trees));
    }

    public bool Confirms(string from, string to, SourceTypeBinding expectedFrom, SourceTypeBinding expectedTo, bool exists)
    {
        var source = Find(from);
        var target = Find(to);
        if (source is null || target is null || !expectedFrom.Matches(source) || !expectedTo.Matches(target)) return false;
        if (source.LocationOf(target) is not null) return exists;
        return !exists && source.IsComplete && target.IsComplete;
    }

    static ILookup<string, SourcePart> Index(CSharpCompilation compilation) =>
        compilation.SyntaxTrees.SelectMany(tree => Parts(tree, compilation.GetSemanticModel(tree)))
            .ToLookup(part => TypeMeasurer.DisplayName(part.Symbol), StringComparer.Ordinal);

    static IEnumerable<SourcePart> Parts(SyntaxTree tree, SemanticModel model)
    {
        foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
            if (model.GetDeclaredSymbol(declaration) is { } symbol)
                yield return new(declaration, model, symbol.OriginalDefinition);
    }
}

internal sealed record SourcePart(BaseTypeDeclarationSyntax Declaration, SemanticModel Model, INamedTypeSymbol Symbol)
{
    public string File => Declaration.SyntaxTree.FilePath;

    public bool IsComplete =>
        !Model.GetDiagnostics().Any(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
        && !Declaration.SyntaxTree.GetRoot().DescendantTrivia().Any(trivia =>
            trivia.IsKind(SyntaxKind.DisabledTextTrivia) && !string.IsNullOrWhiteSpace(trivia.ToString()));
}

internal sealed class SourceTypeBinding
{
    readonly Lazy<BoundTypeReferences> references;
    readonly Lazy<bool> complete;
    readonly string[] files;

    SourceTypeBinding(INamedTypeSymbol symbol, SourcePart[] parts)
    {
        Symbol = symbol;
        files = parts.Select(part => part.File).Distinct(StringComparer.Ordinal).ToArray();
        references = new(() => Collect(parts, symbol));
        complete = new(() => parts.DistinctBy(part => part.File, StringComparer.Ordinal).All(part => part.IsComplete));
    }

    INamedTypeSymbol Symbol { get; }
    public bool IsComplete => complete.Value;

    public static SourceTypeBinding? Unique(SourcePart[] parts)
    {
        if (parts.Length == 0) return null;
        var symbol = parts[0].Symbol;
        if (parts.Length > 1 && parts.Any(part => !part.Declaration.Modifiers.Any(SyntaxKind.PartialKeyword)
            || !SymbolEqualityComparer.Default.Equals(part.Symbol, symbol))) return null;
        return new(symbol, parts);
    }

    public bool Matches(SourceTypeBinding? other) => other is not null
        && Symbol.TypeKind == other.Symbol.TypeKind
        && (!(Symbol.IsFileLocal || other.Symbol.IsFileLocal) || (Symbol.IsFileLocal && other.Symbol.IsFileLocal
            && files.SequenceEqual(other.files, StringComparer.Ordinal)));

    public bool WasLoadedIn(ComparisonBindings bindings) => files.All(bindings.Contains);

    public ReferenceLocation? LocationOf(SourceTypeBinding target) => references.Value.LocationOf(target.Symbol);

    static BoundTypeReferences Collect(SourcePart[] parts, INamedTypeSymbol symbol)
    {
        var bound = new BoundTypeReferences(symbol);
        foreach (var part in parts.OrderBy(part => part.File, StringComparer.Ordinal).ThenBy(part => part.Declaration.SpanStart))
            ClassCoupling.Collect([part.Declaration], symbol, part.Model, strictBinding: true, bound: bound);
        return bound;
    }
}
