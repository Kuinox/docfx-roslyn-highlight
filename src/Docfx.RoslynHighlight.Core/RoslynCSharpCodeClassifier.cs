using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Docfx.RoslynHighlight.Core;

public sealed class RoslynCSharpCodeClassifier : ICSharpCodeClassifier
{
    readonly Workspace? workspace;
    readonly Project project;
    int nextDocumentId;

    public RoslynCSharpCodeClassifier(Workspace? workspace, Project project)
    {
        this.workspace = workspace;
        this.project = project;
    }

    public async Task<CSharpClassificationResult> ClassifyAsync(string source, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        SnippetCandidate candidate = await SelectCandidateAsync(source, cancellationToken);
        Document document = project.AddDocument(
            $"DocfxRoslynHighlightSnippet_{Interlocked.Increment(ref nextDocumentId)}.cs",
            SourceText.From(candidate.Source));

        SyntaxNode root = await document.GetSyntaxRootAsync(cancellationToken) ?? throw new InvalidOperationException("Roslyn did not produce a syntax tree.");
        SemanticModel semanticModel = await document.GetSemanticModelAsync(cancellationToken) ?? throw new InvalidOperationException("Roslyn did not produce a semantic model.");

        List<ClassifiedToken> tokens = [];

        foreach (SyntaxToken token in root.DescendantTokens(descendIntoTrivia: true))
            AddTokenClassifications(tokens, token, semanticModel, candidate, cancellationToken);

        return new CSharpClassificationResult(Merge(tokens));
    }

    public void Dispose() => workspace?.Dispose();

    async Task<SnippetCandidate> SelectCandidateAsync(string source, CancellationToken cancellationToken)
    {
        SnippetCandidate[] candidates =
        [
            SnippetCandidate.FromSource(source),
            SnippetCandidate.FromMethodBody(source),
            SnippetCandidate.FromTypeBody(source)
        ];

        SnippetCandidate best = candidates[0];
        int bestDiagnostics = int.MaxValue;

        foreach (SnippetCandidate candidate in candidates)
        {
            Document document = project.AddDocument(
                $"DocfxRoslynHighlightProbe_{Interlocked.Increment(ref nextDocumentId)}.cs",
                SourceText.From(candidate.Source));

            SyntaxTree tree = await document.GetSyntaxTreeAsync(cancellationToken) ?? throw new InvalidOperationException("Roslyn did not produce a syntax tree.");
            int diagnostics = tree.GetDiagnostics(cancellationToken).Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);

            if (diagnostics == 0)
                return candidate;

            if (diagnostics < bestDiagnostics)
            {
                best = candidate;
                bestDiagnostics = diagnostics;
            }
        }

        return best;
    }

    static void AddTokenClassifications(
        List<ClassifiedToken> tokens,
        SyntaxToken token,
        SemanticModel semanticModel,
        SnippetCandidate candidate,
        CancellationToken cancellationToken)
    {
        AddTriviaClassifications(tokens, token.LeadingTrivia, candidate);
        AddTriviaClassifications(tokens, token.TrailingTrivia, candidate);

        string? classification = ClassifyToken(token, semanticModel, cancellationToken);

        if (classification is null)
            return;

        AddMapped(tokens, token.Span, classification, candidate);
    }

    static void AddTriviaClassifications(List<ClassifiedToken> tokens, SyntaxTriviaList triviaList, SnippetCandidate candidate)
    {
        foreach (SyntaxTrivia trivia in triviaList)
        {
            if (!IsCommentTrivia(trivia.Kind()))
                continue;

            AddMapped(tokens, trivia.Span, "comment", candidate);
        }
    }

    static string? ClassifyToken(SyntaxToken token, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        SyntaxKind kind = token.Kind();

        if (kind == SyntaxKind.IdentifierToken && IsContextualKeyword(token.Text))
            return "keyword";

        if (kind == SyntaxKind.IdentifierToken)
            return ClassifyIdentifier(token, semanticModel, cancellationToken);

        if (kind == SyntaxKind.NumericLiteralToken)
            return "number";

        if (IsStringToken(kind))
            return "string";

        if (kind.ToString().EndsWith("Keyword", StringComparison.Ordinal))
            return "keyword";

        if (IsOperatorToken(token))
            return "operator";

        if (IsPunctuationToken(token))
            return "punctuation";

        return null;
    }

    static string ClassifyIdentifier(SyntaxToken token, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        ISymbol? symbol = GetSymbol(token, semanticModel, cancellationToken);

        return symbol switch
        {
            INamedTypeSymbol namedType => ClassifyNamedType(namedType),
            IMethodSymbol method when method.MethodKind == MethodKind.ReducedExtension => "extension-method-name",
            IMethodSymbol => "method-name",
            IPropertySymbol => "property-name",
            IFieldSymbol => "field-name",
            IEventSymbol => "event-name",
            ILocalSymbol => "local-name",
            IParameterSymbol => "parameter-name",
            INamespaceSymbol => "namespace-name",
            _ => "identifier"
        };
    }

    static ISymbol? GetSymbol(SyntaxToken token, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        SyntaxNode? node = token.Parent;

        while (node is not null)
        {
            ISymbol? declaredSymbol = semanticModel.GetDeclaredSymbol(node, cancellationToken);

            if (declaredSymbol is not null)
                return declaredSymbol;

            SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(node, cancellationToken);

            if (symbolInfo.Symbol is not null)
                return symbolInfo.Symbol;

            if (node is MemberAccessExpressionSyntax or QualifiedNameSyntax)
                return null;

            node = node.Parent;
        }

        return null;
    }

    static string ClassifyNamedType(INamedTypeSymbol symbol) =>
        symbol.TypeKind switch
        {
            TypeKind.Class => "class-name",
            TypeKind.Struct => "struct-name",
            TypeKind.Interface => "interface-name",
            TypeKind.Enum => "enum-name",
            TypeKind.Delegate => "delegate-name",
            _ => "type-name"
        };

    static bool IsCommentTrivia(SyntaxKind kind) =>
        kind is SyntaxKind.SingleLineCommentTrivia
            or SyntaxKind.MultiLineCommentTrivia
            or SyntaxKind.SingleLineDocumentationCommentTrivia
            or SyntaxKind.MultiLineDocumentationCommentTrivia
            or SyntaxKind.DisabledTextTrivia;

    static bool IsStringToken(SyntaxKind kind) =>
        kind is SyntaxKind.StringLiteralToken
            or SyntaxKind.CharacterLiteralToken
            or SyntaxKind.InterpolatedStringTextToken
            or SyntaxKind.InterpolatedStringStartToken
            or SyntaxKind.InterpolatedVerbatimStringStartToken
            or SyntaxKind.InterpolatedStringEndToken;

    static bool IsContextualKeyword(string text) =>
        text is "var"
            or "dynamic"
            or "nameof"
            or "async"
            or "await"
            or "record"
            or "init"
            or "required"
            or "scoped"
            or "file"
            or "global";

    static bool IsOperatorToken(SyntaxToken token)
    {
        string text = token.Text;

        if (text.Length == 0)
            return false;

        return text.Any(character => "+-*/%=!<>&|^~?".Contains(character, StringComparison.Ordinal));
    }

    static bool IsPunctuationToken(SyntaxToken token)
    {
        string text = token.Text;

        if (text.Length == 0)
            return false;

        return text.All(character => "{}[]();,.:".Contains(character, StringComparison.Ordinal));
    }

    static void AddMapped(List<ClassifiedToken> tokens, TextSpan span, string classification, SnippetCandidate candidate)
    {
        if (!candidate.TryMap(span, out int start, out int length))
            return;

        tokens.Add(new ClassifiedToken(start, length, classification));
    }

    static IReadOnlyList<ClassifiedToken> Merge(List<ClassifiedToken> tokens)
    {
        List<ClassifiedToken> merged = [];
        int lastEnd = 0;

        foreach (ClassifiedToken token in tokens.OrderBy(token => token.Start).ThenByDescending(token => token.Length))
        {
            if (token.Length == 0 || token.Start < lastEnd)
                continue;

            merged.Add(token);
            lastEnd = token.Start + token.Length;
        }

        return merged;
    }
}
