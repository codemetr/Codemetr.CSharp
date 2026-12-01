using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Codemetr.CSharp;

internal static class ResponsibilityState
{
    internal static IEnumerable<ISymbol> Candidates(CSharpCompilation compilation, IEnumerable<TypeDeclarationSyntax> declarations)
    {
        foreach (var declaration in declarations)
        {
            var model = compilation.GetSemanticModel(declaration.SyntaxTree);
            if (declaration is ClassDeclarationSyntax or StructDeclarationSyntax && declaration.ParameterList is { } primary)
                foreach (var parameter in primary.Parameters)
                    if (model.GetDeclaredSymbol(parameter) is { } symbol) yield return symbol;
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
}
