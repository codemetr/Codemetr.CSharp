using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal sealed record ReferenceLocation(string File, int Line);

/// <summary>Compare evidence before projection from compilation symbols onto graph names.</summary>
internal sealed class BoundTypeReferences(INamedTypeSymbol? source)
{
    INamedTypeSymbol? Source { get; } = source;
    Dictionary<INamedTypeSymbol, ReferenceLocation> Locations { get; } = new(SymbolEqualityComparer.Default);

    public void Record(INamedTypeSymbol target, SimpleNameSyntax name, SemanticModel model)
    {
        if (Locations.ContainsKey(target)
            || !SymbolEqualityComparer.Default.Equals(target.ContainingAssembly, model.Compilation.Assembly)
            || !InferredReference.HasValidBinding(name, target, model)) return;

        // Names are visited in source order. GetLineSpan keeps the physical line under #line.
        var line = name.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
        Locations.Add(target, new(name.SyntaxTree.FilePath, line));
    }

    public ReferenceLocation? LocationOf(INamedTypeSymbol target) => Locations.GetValueOrDefault(target);

    public static BoundTypeReferences Merge(IReadOnlyList<TypeMetrics> parts)
    {
        var merged = new BoundTypeReferences(parts[0].BoundReferences!.Source);
        foreach (var part in parts)
            foreach (var reference in part.BoundReferences!.Locations)
                merged.Locations.TryAdd(reference.Key, reference.Value);
        return merged;
    }

    public static IReadOnlyDictionary<string, Dictionary<string, ReferenceLocation>> Project(IReadOnlyList<TypeMetrics> uniqueTypes)
    {
        // The graph supplies its uniquely named vertices. Match references to their symbols before joining names.
        var names = new Dictionary<INamedTypeSymbol, string>(SymbolEqualityComparer.Default);
        foreach (var type in uniqueTypes)
            if (type.BoundReferences?.Source is { } symbol)
                names.Add(symbol, type.FullName);

        return uniqueTypes.ToDictionary(type => type.FullName, type => Outgoing(type, names), StringComparer.Ordinal);
    }

    static Dictionary<string, ReferenceLocation> Outgoing(TypeMetrics type, IReadOnlyDictionary<INamedTypeSymbol, string> names)
    {
        var edges = new Dictionary<string, ReferenceLocation>(StringComparer.Ordinal);
        foreach (var reference in type.BoundReferences!.Locations)
            if (names.TryGetValue(reference.Key, out var target) && target != type.FullName)
                edges.Add(target, reference.Value);
        return edges;
    }
}
