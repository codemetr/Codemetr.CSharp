using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal static class DependencyDirection
{
    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations, AnalysisResult result,
        DependencyBoundary[] rules, bool fullScope = false)
    {
        var rows = Measure(declarations, rules, fullScope);
        if (rules.Length == 0 || !Incomplete(result)) return rows;
        return [.. rows, new("Source context", "unavailable",
            "Input contains compilation errors, inactive source or unmeasured partial declarations; inspect completeness and parseErrors", [])];
    }

    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations,
        DependencyBoundary[] rules, bool fullScope)
    {
        if (rules.Length == 0) return [new("Configuration", "unavailable", "No dependencyBoundaries configured", [])];
        var rows = new List<SolidObservation>();
        foreach (var rule in rules.Distinct())
        {
            var subject = rule.FromNamespace + " -> " + rule.ForbiddenNamespace;
            var sources = declarations.Where(item => item.Selected &&
                DependencyBoundary.Matches(item.Symbol.ContainingNamespace.ToDisplayString(), rule.FromNamespace)).ToArray();
            var evidence = sources.SelectMany(item => ForbiddenReferences(item, rule)).Distinct().ToArray();
            var count = sources.Select(source => source.Symbol).Distinct(SymbolEqualityComparer.Default).Count();
            var status = count == 0 && fullScope ? "unavailable" : evidence.Length > 0 ? "violation" : "observed";
            rows.Add(new(subject, status,
                $"Static references into the forbidden namespace across {count} selected source type(s)", evidence));
        }
        return rows;
    }

    static bool Incomplete(AnalysisResult result) => result.ParseErrors.Count > 0 || result.Completeness is
        { CompilationErrorCount: > 0 } or { ContextFilesWithLimits.Count: > 0 } or { UnmeasuredPartialDeclarations.Count: > 0 };

    static IEnumerable<SolidEvidence> ForbiddenReferences(SolidDeclaration declaration, DependencyBoundary rule)
    {
        foreach (var node in declaration.Nodes())
        {
            var type = node switch
            {
                SimpleNameSyntax name when declaration.Model.GetSymbolInfo(name).Symbol is { } symbol =>
                    ClassCoupling.ReferencedType(symbol, name, declaration.Model),
                PredefinedTypeSyntax keyword => declaration.Model.GetTypeInfo(keyword).Type,
                ImplicitObjectCreationExpressionSyntax creation when declaration.Model.GetSymbolInfo(creation).Symbol is IMethodSymbol ctor =>
                    ctor.ContainingType,
                _ => null,
            };
            if (type is null) continue;
            foreach (var target in NamedTypes(type).Where(target =>
                DependencyBoundary.Matches(target.ContainingNamespace.ToDisplayString(), rule.ForbiddenNamespace)))
                yield return declaration.At(node, declaration.Symbol.ToDisplayString() + " uses " + target.ToDisplayString());
        }
    }

    static IEnumerable<INamedTypeSymbol> NamedTypes(ITypeSymbol? symbol)
    {
        if (symbol is IArrayTypeSymbol array) return NamedTypes(array.ElementType);
        if (symbol is IPointerTypeSymbol pointer) return NamedTypes(pointer.PointedAtType);
        if (symbol is not INamedTypeSymbol named || named.TypeKind == TypeKind.Error) return [];
        return named.TypeArguments.SelectMany(NamedTypes).Prepend(named);
    }
}
