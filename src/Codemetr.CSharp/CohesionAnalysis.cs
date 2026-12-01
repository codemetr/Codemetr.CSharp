using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Codemetr.CSharp;

/// <summary>State-based cohesion over available measurable parts, using exact symbols and this-receivers.</summary>
internal static class CohesionAnalysis
{
    public static IReadOnlyList<CohesionMetrics> Measure(CSharpCompilation compilation, IReadOnlyList<TypeMetrics> types,
        IReadOnlyList<CohesionMetrics>? fieldBased = null)
    {
        var trees = compilation.SyntaxTrees.ToLookup(tree => tree.FilePath, StringComparer.Ordinal);
        var result = new List<CohesionMetrics>();
        for (var index = 0; index < types.Count; index++)
        {
            var type = types[index];
            var locations = type.Declarations.Where(site => site.Measured).ToLookup(site => site.File, site => site.StartOffset);
            var declarations = locations.SelectMany(file => trees[file.Key].SelectMany(tree =>
                tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>().Where(node => file.Contains(node.SpanStart)))).ToArray();
            var additional = fieldBased is null ? [] : ResponsibilityState.Candidates(compilation, declarations).ToArray();
            result.Add(fieldBased is not null && additional.Length == 0 ? fieldBased[index]
                : MeasureType(compilation, type.FullName, declarations, additional));
        }
        return result;
    }

    internal static CohesionMetrics MeasureResponsibility(CSharpCompilation compilation, string typeName, TypeDeclarationSyntax[] declarations) =>
        MeasureType(compilation, typeName, declarations, ResponsibilityState.Candidates(compilation, declarations).ToArray());

    static CohesionMetrics MeasureType(CSharpCompilation compilation, string typeName, TypeDeclarationSyntax[] declarations,
        ISymbol[] additional)
    {
        var methods = declarations.SelectMany(declaration => declaration.Members.OfType<MethodDeclarationSyntax>())
            .Where(method => method.Body is not null || method.ExpressionBody is not null)
            .Select(method => compilation.GetSemanticModel(method.SyntaxTree).GetDeclaredSymbol(method))
            .OfType<IMethodSymbol>().Where(method => !method.IsStatic).Select(MethodIdentity).ToArray();
        var fields = declarations.SelectMany(declaration => declaration.Members.OfType<FieldDeclarationSyntax>())
            .SelectMany(field => field.Declaration.Variables).Select(variable => compilation.GetSemanticModel(variable.SyntaxTree).GetDeclaredSymbol(variable))
            .OfType<IFieldSymbol>().Where(field => !field.IsStatic && !field.IsConst).ToArray();
        var state = fields.Cast<ISymbol>().Concat(additional).ToArray();
        if (state.Length == 0 || methods.Length < 2)
            return new(typeName, false, additional.Length > 0 ? "requires at least two implemented instance methods"
                : "requires explicit instance fields and at least two implemented instance methods", methods.Length, fields.Length, []);
        if (methods.GroupBy(method => method.ToDisplayString(), StringComparer.Ordinal).Any(group => group.Count() > 1))
            return new(typeName, false, "ambiguous duplicate method identities; semantic errors remain advisory", methods.Length, fields.Length, []);
        var references = methods.ToDictionary(method => (ISymbol)method, method => References(compilation, method, additional.Length > 0), SymbolEqualityComparer.Default);
        if (state.All(member => member is IParameterSymbol) && !state.Any(member => references.Values.Any(used => used.Contains(member))))
            return new(typeName, false, "no captured primary-constructor parameter used by measured methods", methods.Length, fields.Length, []);
        var edges = methods.ToDictionary(method => method.ToDisplayString(), method => methods.Where(other => !SymbolEqualityComparer.Default.Equals(method, other)
            && Connected(method, other, state, references)).Select(other => other.ToDisplayString()).Order(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);
        var groups = GraphTraversal.ReachableGroups(edges.Keys.Order(StringComparer.Ordinal), edges,
            new HashSet<string>(StringComparer.Ordinal)).ToArray();
        var reason = additional.Length > 0 ? "own fields, stored auto-properties, captured primary-constructor parameters and direct this-calls"
            : "explicit own fields and direct this-calls; accessors, inherited state and static members excluded";
        return new(typeName, true, reason, methods.Length, fields.Length, groups);
    }

    static HashSet<ISymbol> References(CSharpCompilation compilation, IMethodSymbol method, bool includeAdditional)
    {
        var references = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var syntax in (method.PartialImplementationPart ?? method).DeclaringSyntaxReferences)
        {
            var root = syntax.GetSyntax();
            var model = compilation.GetSemanticModel(root.SyntaxTree);
            // Local functions and lambdas belong to the enclosing instance method for this metric.
            foreach (var name in root.DescendantNodes().OfType<SimpleNameSyntax>())
            {
                if (name.Parent is MemberAccessExpressionSyntax access && access.Name == name && access.Expression is not ThisExpressionSyntax) continue;
                if (name.Parent is MemberBindingExpressionSyntax) continue;
                if (IsNameof(name, model)) continue;
                var symbol = model.GetSymbolInfo(name).Symbol;
                if (includeAdditional && symbol is IParameterSymbol parameter && model.GetOperation(name) is IParameterReferenceOperation)
                    references.Add(parameter.OriginalDefinition);
                if ((symbol is IFieldSymbol || (includeAdditional && symbol is IPropertySymbol)) && UsesCurrentInstance(name, model))
                    references.Add(symbol.OriginalDefinition);
                if (symbol is IMethodSymbol called && IsThisCall(name, model)) references.Add(MethodIdentity(called.OriginalDefinition));
            }
        }
        return references;
    }

    static IMethodSymbol MethodIdentity(IMethodSymbol method) => method.PartialDefinitionPart ?? method;

    static bool UsesCurrentInstance(SimpleNameSyntax name, SemanticModel model) =>
        model.GetOperation(name.Parent is MemberAccessExpressionSyntax access && access.Name == name ? access : name) is
            IMemberReferenceOperation { Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } };

    static bool IsThisCall(SimpleNameSyntax name, SemanticModel model)
    {
        var invocation = name.Parent is MemberAccessExpressionSyntax access ? access.Parent : name.Parent;
        return invocation is InvocationExpressionSyntax && model.GetOperation(invocation) is
            IInvocationOperation { Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } };
    }

    static bool IsNameof(SimpleNameSyntax name, SemanticModel model) =>
        name.Ancestors().OfType<InvocationExpressionSyntax>().FirstOrDefault() is
            { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } expression }
        && model.GetSymbolInfo(expression).Symbol is null;

    static bool Connected(IMethodSymbol left, IMethodSymbol right, ISymbol[] state,
        Dictionary<ISymbol, HashSet<ISymbol>> references) => references[left].Contains(right) || references[right].Contains(left)
        || state.Any(member => references[left].Contains(member) && references[right].Contains(member));
}
