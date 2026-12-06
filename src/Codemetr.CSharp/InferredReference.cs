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
            || InferenceSite(identifier) is not { } site || IsExplicitType(identifier, target, model))
            return true;

        // GetSymbolInfo on var can expose a recovered type even when inference's expression failed.
        var expression = InferenceSource(site, model);
        if (expression is RefExpressionSyntax reference) expression = reference.Expression;
        return expression is not null && model.GetOperation(expression) is { } operation
            && !operation.DescendantsAndSelf().Any(part => part.Kind == OperationKind.Invalid);
    }

    static SyntaxNode? InferenceSite(TypeSyntax type) => type.Parent switch
    {
        RefTypeSyntax reference when reference.Type == type => InferenceSite(reference),
        ScopedTypeSyntax scoped when scoped.Type == type => InferenceSite(scoped),
        VariableDeclarationSyntax declaration when declaration.Type == type => declaration,
        ForEachStatementSyntax loop when loop.Type == type => loop,
        DeclarationExpressionSyntax declaration when declaration.Type == type => declaration,
        _ => null,
    };

    static bool IsExplicitType(IdentifierNameSyntax name, INamedTypeSymbol target, SemanticModel model) =>
        model.GetAliasInfo(name) is not null || (target.Name == "var"
            && model.LookupNamespacesAndTypes(name.SpanStart, name: "var")
                .Any(symbol => SymbolEqualityComparer.Default.Equals(target, symbol)));

    static SyntaxNode? InferenceSource(SyntaxNode site, SemanticModel model) => site switch
    {
        VariableDeclarationSyntax { Variables: [{ Initializer.Value: { } value }] } => value,
        ForEachStatementSyntax loop when model.GetForEachStatementInfo(loop).GetEnumeratorMethod is not null => loop.Expression,
        DeclarationExpressionSyntax { Parent: ArgumentSyntax { Parent.Parent: { } call } } => call,
        _ => null,
    };
}
