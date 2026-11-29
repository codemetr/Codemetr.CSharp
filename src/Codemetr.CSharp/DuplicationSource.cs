using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Codemetr.CSharp;

/// <summary>Normalized token IDs and their locations in one source file.</summary>
internal sealed record DuplicationSource(string Path, int[] Tokens, TextSpan[] Spans, TextLineCollection Lines)
{
    internal static DuplicationSource Read(SyntaxTree tree, Dictionary<(int Kind, string? Text), int> vocabulary, CancellationToken cancellationToken)
    {
        var tokens = new List<int>();
        var spans = new List<TextSpan>();
        var root = tree.GetRoot(cancellationToken);
        foreach (var token in root.DescendantTokens(descendIntoChildren: node => node is not (UsingDirectiveSyntax or AttributeListSyntax)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (token.Span.IsEmpty) continue;
            var key = (token.RawKind, IsLiteralContent(token.Kind()) ? null : token.Text);
            if (!vocabulary.TryGetValue(key, out var id))
                vocabulary.Add(key, id = vocabulary.Count + 1);
            tokens.Add(id);
            spans.Add(token.Span);
        }

        return new DuplicationSource(tree.FilePath, tokens.ToArray(), spans.ToArray(), tree.GetText(cancellationToken).Lines);
    }

    internal CloneOccurrence Locate(int start, int count)
    {
        var first = Lines.GetLinePosition(Spans[start].Start);
        var last = Lines.GetLinePosition(Spans[start + count - 1].End - 1);
        return new CloneOccurrence(Path, first.Line + 1, first.Character + 1, last.Line + 1, last.Character + 1);
    }

    static bool IsLiteralContent(SyntaxKind kind) => kind is SyntaxKind.NumericLiteralToken or SyntaxKind.CharacterLiteralToken
        or SyntaxKind.StringLiteralToken or SyntaxKind.Utf8StringLiteralToken or SyntaxKind.SingleLineRawStringLiteralToken
        or SyntaxKind.MultiLineRawStringLiteralToken or SyntaxKind.Utf8SingleLineRawStringLiteralToken
        or SyntaxKind.Utf8MultiLineRawStringLiteralToken or SyntaxKind.InterpolatedStringTextToken;
}
