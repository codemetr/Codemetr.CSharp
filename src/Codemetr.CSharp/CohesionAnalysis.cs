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
            var properties = fieldBased is null ? [] : StoredProperties(compilation, declarations).ToArray();
            result.Add(fieldBased is not null && properties.Length == 0 ? fieldBased[index]
                : MeasureType(compilation, type, declarations, properties));
        }
        return result;
    }

    static IEnumerable<IPropertySymbol> StoredProperties(CSharpCompilation compilation, TypeDeclarationSyntax[] declarations)
    {
        foreach (var declaration in declarations)
        {
            var model = compilation.GetSemanticModel(declaration.SyntaxTree);
            foreach (var property in declaration.Members.OfType<PropertyDeclarationSyntax>())
            {
                if (property.AccessorList is not { } list || list.Accessors.Any(a => a.Body is not null || a.ExpressionBody is not null))
                    continue;
                if (model.GetDeclaredSymbol(property) is { IsStatic: false, IsAbstract: false, IsExtern: false,
                        IsPartialDefinition: false, ContainingType.TypeKind: not TypeKind.Interface } symbol)
                    yield return symbol;
            }
        }
    }

    static CohesionMetrics MeasureType(CSharpCompilation compilation, TypeMetrics type, TypeDeclarationSyntax[] declarations,
        IPropertySymbol[] properties)
    {
        var methods = declarations.SelectMany(declaration => declaration.Members.OfType<MethodDeclarationSyntax>())
            .Where(method => method.Body is not null || method.ExpressionBody is not null)
            .Select(method => compilation.GetSemanticModel(method.SyntaxTree).GetDeclaredSymbol(method))
            .OfType<IMethodSymbol>().Where(method => !method.IsStatic).Select(MethodIdentity).ToArray();
        var fields = declarations.SelectMany(declaration => declaration.Members.OfType<FieldDeclarationSyntax>())
            .SelectMany(field => field.Declaration.Variables).Select(variable => compilation.GetSemanticModel(variable.SyntaxTree).GetDeclaredSymbol(variable))
            .OfType<IFieldSymbol>().Where(field => !field.IsStatic && !field.IsConst).ToArray();
        var state = fields.Cast<ISymbol>().Concat(properties).ToArray();
        if (state.Length == 0 || methods.Length < 2)
            return new(type.FullName, false, properties.Length > 0 ? "requires at least two implemented instance methods"
                : "requires explicit instance fields and at least two implemented instance methods", methods.Length, fields.Length, []);
        if (methods.GroupBy(method => method.ToDisplayString(), StringComparer.Ordinal).Any(group => group.Count() > 1))
            return new(type.FullName, false, "ambiguous duplicate method identities; semantic errors remain advisory", methods.Length, fields.Length, []);
        var references = methods.ToDictionary(method => (ISymbol)method, method => References(compilation, method, properties.Length > 0), SymbolEqualityComparer.Default);
        var edges = methods.ToDictionary(method => method.ToDisplayString(), method => methods.Where(other => !SymbolEqualityComparer.Default.Equals(method, other)
            && Connected(method, other, state, references)).Select(other => other.ToDisplayString()).Order(StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);
        var groups = GraphTraversal.ReachableGroups(edges.Keys.Order(StringComparer.Ordinal), edges,
            new HashSet<string>(StringComparer.Ordinal)).ToArray();
        var reason = properties.Length > 0 ? "own fields, stored auto-properties and direct this-calls"
            : "explicit own fields and direct this-calls; accessors, inherited state and static members excluded";
        return new(type.FullName, true, reason, methods.Length, fields.Length, groups);
    }

    static HashSet<ISymbol> References(CSharpCompilation compilation, IMethodSymbol method, bool includeProperties)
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
                if ((symbol is IFieldSymbol || (includeProperties && symbol is IPropertySymbol)) && UsesCurrentInstance(name, model))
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
