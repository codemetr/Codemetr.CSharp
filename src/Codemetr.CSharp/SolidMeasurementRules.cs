using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal static class SolidMeasurementRules
{
    internal static IReadOnlyList<SolidObservation> Measure(char principle, SolidInputScope scope, CSharpCompilation source,
        AnalysisResult result, DependencyBoundary[] boundaries, bool fullScope, CancellationToken token) => principle switch
    {
        'S' when scope.Coverage.Context == "source" => SolidAnalysis.Responsibility(result with
        {
            Cohesion = CohesionAnalysis.Measure(source, result.WholeTypes, result.Cohesion)
        }),
        'S' => ProjectResponsibility(scope.Declarations),
        'O' or 'L' or 'I' => Relational(principle, scope, token),
        'D' when scope.Coverage.Context == "source" => DependencyDirection.Measure(scope.Declarations, result, boundaries, fullScope),
        _ => ProjectBoundaries(scope, boundaries, fullScope)
    };

    static IReadOnlyList<SolidObservation> Relational(char principle, SolidInputScope scope, CancellationToken token)
    {
        IReadOnlyList<SolidObservation> MeasureBatch(IReadOnlyList<SolidDeclaration> parts) => principle switch
        {
            'O' => VariantDispatch.Measure(parts, token),
            'I' => InterfaceUsage.Measure(parts),
            _ => RejectedContract.Measure(parts)
        };
        if (scope.ConflictingAssemblies.Length == 0) return MeasureBatch(scope.Declarations);
        return scope.Declarations.GroupBy(part => part.Model.Compilation).SelectMany(project =>
                MeasureBatch(project.ToArray()).Select(row => row with { Context = project.First().Context }))
            .OrderBy(row => row.Subject, StringComparer.Ordinal).ThenBy(row => row.Context, StringComparer.Ordinal).ToArray();
    }

    static SolidObservation[] ProjectResponsibility(IReadOnlyList<SolidDeclaration> declarations)
    {
        var rows = new List<SolidObservation>();
        foreach (var project in declarations.Where(item => item.Selected && item.Syntax is BaseTypeDeclarationSyntax)
                     .GroupBy(item => item.Model.Compilation))
        {
            foreach (var parts in project.GroupBy(item => item.Symbol, SymbolEqualityComparer.Default))
            {
                var first = parts.First();
                var type = first.Symbol.ToDisplayString();
                var metric = CohesionAnalysis.MeasureResponsibility((CSharpCompilation)project.Key, type,
                    parts.Select(item => item.Syntax).OfType<TypeDeclarationSyntax>().ToArray());
                var evidence = metric.Groups.Select(group => first.At(first.Syntax, string.Join(", ", group))).ToArray();
                var status = !metric.Applicable ? "unavailable" : evidence.Length > 1 ? "review" : "observed";
                rows.Add(new(type, status, metric.Reason, evidence) { Context = first.Context });
            }
        }
        return rows.OrderBy(row => row.Subject, StringComparer.Ordinal).ThenBy(row => row.Context, StringComparer.Ordinal).ToArray();
    }

    static IReadOnlyList<SolidObservation> ProjectBoundaries(SolidInputScope scope, DependencyBoundary[] rules, bool fullScope)
    {
        var rows = DependencyDirection.Measure(scope.Declarations, rules, fullScope);
        return !scope.Coverage.BindingComplete
            ? [.. rows, new("Project context", "unavailable", "Incomplete selected compiler inputs; see solidCoverage.d", [])] : rows;
    }
}
