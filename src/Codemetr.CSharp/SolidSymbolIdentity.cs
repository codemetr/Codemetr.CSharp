using Microsoft.CodeAnalysis;

namespace Codemetr.CSharp;

/// <summary>Names shared between a source compilation and a consumer of its emitted assembly.</summary>
internal static class SolidSymbolIdentity
{
    internal static string Type(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => Type(array.ElementType) + "[" + new string(',', array.Rank - 1) + "]",
        INamedTypeSymbol named => NamedType(named),
        ITypeParameterSymbol parameter => ParameterType(parameter),
        _ => type.ContainingAssembly?.Identity + ":" + type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
    };

    static string NamedType(INamedTypeSymbol named)
    {
        var definition = named.OriginalDefinition;
        var owner = named.ContainingType is { } parent ? Type(parent)
            : named.ContainingAssembly?.Identity + ":" + named.ContainingNamespace.ToDisplayString();
        var file = definition.IsFileLocal ? "@" + SourceFile(definition) : "";
        var args = named.IsGenericType && !SymbolEqualityComparer.Default.Equals(named, definition)
            ? "<" + string.Join(",", named.TypeArguments.Select(Type)) + ">" : "";
        return owner + "." + definition.MetadataName + file + args;
    }

    static string ParameterType(ITypeParameterSymbol parameter)
    {
        if (parameter.DeclaringMethod is not { } method)
            return Type(parameter.DeclaringType!.OriginalDefinition) + "!" + parameter.Ordinal;
        var scope = Member(method);
        if (method.MethodKind == MethodKind.LocalFunction && method.Locations.FirstOrDefault() is { } location)
            scope += "@" + location.SourceTree?.FilePath + ":" + location.SourceSpan.Start;
        return scope + "!!" + parameter.Ordinal;
    }

    internal static string Member(ISymbol symbol)
    {
        var member = symbol.OriginalDefinition;
        return Type(member.ContainingType) + ":" + (member.GetDocumentationCommentId() ?? member.ToDisplayString());
    }

    internal static string Label(ISymbol symbol)
    {
        for (var type = symbol as INamedTypeSymbol ?? symbol.ContainingType; type is not null; type = type.ContainingType)
            if (type.IsFileLocal) return symbol.ToDisplayString() + " [" + SourceFile(type) + "]";
        return symbol.ToDisplayString();
    }

    internal static Dictionary<string, string> TypeLabels(IEnumerable<INamedTypeSymbol> symbols) => symbols
        .DistinctBy(Type).GroupBy(Label, StringComparer.Ordinal).SelectMany(group => group.Select(type =>
            new KeyValuePair<string, string>(Type(type), group.Count() == 1 ? group.Key : group.Key + " [" + type.ContainingAssembly.Identity + "]")))
        .ToDictionary(StringComparer.Ordinal);

    static string? SourceFile(INamedTypeSymbol type) => type.Locations.FirstOrDefault(location => location.IsInSource)?.SourceTree?.FilePath;
}
