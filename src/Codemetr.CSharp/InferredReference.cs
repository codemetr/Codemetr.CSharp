using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Codemetr.CSharp;

internal static class InferredReference
{
    public static bool HasValidBinding(SimpleNameSyntax name, INamedTypeSymbol target, SemanticModel model)
    {
        if (name is not IdentifierNameSyntax { IsVar: true } identifier
            || !IsInferenceType(identifier) || IsExplicitType(identifier, target, model))
            return true;

        // GetSymbolInfo on var can expose a recovered type even when inference's expression failed.
        var expression = InferenceSource(identifier, model);
        return expression is not null && model.GetOperation(expression) is { } operation
            && !operation.DescendantsAndSelf().Any(part => part.Kind == OperationKind.Invalid);
    }

    static bool IsInferenceType(IdentifierNameSyntax name) => name.Parent switch
    {
        VariableDeclarationSyntax declaration => declaration.Type == name,
        ForEachStatementSyntax loop => loop.Type == name,
        DeclarationExpressionSyntax declaration => declaration.Type == name,
        _ => false,
    };

    static bool IsExplicitType(IdentifierNameSyntax name, INamedTypeSymbol target, SemanticModel model) =>
        model.GetAliasInfo(name) is not null || (target.Name == "var"
            && model.LookupNamespacesAndTypes(name.SpanStart, name: "var")
                .Any(symbol => SymbolEqualityComparer.Default.Equals(target, symbol)));

    static SyntaxNode? InferenceSource(IdentifierNameSyntax name, SemanticModel model) => name.Parent switch
    {
        VariableDeclarationSyntax { Variables: [{ Initializer.Value: { } value }] } => value,
        ForEachStatementSyntax loop when model.GetForEachStatementInfo(loop).GetEnumeratorMethod is not null => loop.Expression,
        DeclarationExpressionSyntax { Parent: ArgumentSyntax { Parent.Parent: { } call } } => call,
        _ => null,
    };
}
