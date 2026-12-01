using Microsoft.CodeAnalysis.CSharp;

namespace Codemetr.CSharp;

/// <summary>Forbidden static dependencies between two namespaces (including their dotted descendants).</summary>
public sealed record DependencyBoundary(string FromNamespace, string ForbiddenNamespace)
{
    internal static void Validate(DependencyBoundary[]? rules)
    {
        if (rules is null || rules.Any(rule => rule is null || !Valid(rule.FromNamespace) || !Valid(rule.ForbiddenNamespace)))
            throw new InvalidDataException("dependencyBoundaries requires fromNamespace and forbiddenNamespace as dotted identifiers");
    }

    static bool Valid(string? value) => !string.IsNullOrWhiteSpace(value)
        && value.Split('.').All(part => SyntaxFacts.IsValidIdentifier(part) && !part.StartsWith('@'));

    internal static bool Matches(string name, string prefix) =>
        name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal);
}
