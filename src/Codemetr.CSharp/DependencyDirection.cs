using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal static class DependencyDirection
{
    internal static IReadOnlyList<SolidObservation> Measure(IReadOnlyList<SolidDeclaration> declarations, AnalysisResult result,
        DependencyBoundary[] rules)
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
            rows.Add(new(subject, evidence.Length > 0 ? "violation" : "observed",
                $"Static references into the forbidden namespace across {count} selected source type(s)", evidence));
        }
        if (Incomplete(result)) rows.Add(new("Source context", "unavailable",
            "Input contains compilation errors, inactive source or unmeasured partial declarations; inspect completeness and parseErrors", []));
        return rows;
    }

    static bool Incomplete(AnalysisResult result) => result.ParseErrors.Count > 0 || result.Completeness is
        { CompilationErrorCount: > 0 } or { ContextFilesWithLimits.Count: > 0 } or { UnmeasuredPartialDeclarations.Count: > 0 };

    static IEnumerable<SolidEvidence> ForbiddenReferences(SolidDeclaration declaration, DependencyBoundary rule)
    {
        foreach (var name in declaration.Nodes().OfType<SimpleNameSyntax>())
        {
            var symbol = declaration.Model.GetSymbolInfo(name).Symbol;
            if (symbol is null) continue;
            var type = ClassCoupling.ReferencedType(symbol, name, declaration.Model);
            foreach (var target in NamedTypes(type).Where(target =>
                DependencyBoundary.Matches(target.ContainingNamespace.ToDisplayString(), rule.ForbiddenNamespace)))
                yield return SolidDeclaration.Evidence(name, declaration.Symbol.ToDisplayString() + " uses " + target.ToDisplayString());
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
