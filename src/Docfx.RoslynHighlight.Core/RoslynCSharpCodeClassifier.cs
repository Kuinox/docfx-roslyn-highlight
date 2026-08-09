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
            SnippetCandidate.FromMethodBody(source, project.DefaultNamespace),
            SnippetCandidate.FromTypeBody(source, project.DefaultNamespace),
            SnippetCandidate.FromSource(source)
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

        if (!TryClassifyToken(token, semanticModel, cancellationToken, out string? classification, out string? documentationCommentId))
            return;

        AddMapped(tokens, token.Span, classification, documentationCommentId, candidate);
    }

    static void AddTriviaClassifications(List<ClassifiedToken> tokens, SyntaxTriviaList triviaList, SnippetCandidate candidate)
    {
        foreach (SyntaxTrivia trivia in triviaList)
        {
            if (!IsCommentTrivia(trivia.Kind()))
                continue;

            AddMapped(tokens, trivia.Span, "comment", null, candidate);
        }
    }

    static bool TryClassifyToken(
        SyntaxToken token,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out string classification,
        out string? documentationCommentId)
    {
        documentationCommentId = null;
        SyntaxKind kind = token.Kind();

        if (kind == SyntaxKind.IdentifierToken && IsContextualKeyword(token.Text))
        {
            classification = "keyword";
            return true;
        }

        if (kind == SyntaxKind.IdentifierToken)
        {
            classification = ClassifyIdentifier(token, semanticModel, cancellationToken, out documentationCommentId);
            return true;
        }

        if (kind == SyntaxKind.NumericLiteralToken)
        {
            classification = "number";
            return true;
        }

        if (IsStringToken(kind))
        {
            classification = "string";
            return true;
        }

        if (kind.ToString().EndsWith("Keyword", StringComparison.Ordinal))
        {
            classification = "keyword";
            return true;
        }

        if (IsOperatorToken(token))
        {
            classification = "operator";
            return true;
        }

        if (IsPunctuationToken(token))
        {
            classification = "punctuation";
            return true;
        }

        classification = "";
        return false;
    }

    static string ClassifyIdentifier(
        SyntaxToken token,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out string? documentationCommentId)
    {
        ISymbol? symbol = GetSymbol(token, semanticModel, cancellationToken);
        documentationCommentId = GetDocumentationCommentId(symbol);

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

        if (node is null)
            return null;

        ISymbol? declaredSymbol = GetDeclaredSymbol(token, semanticModel, cancellationToken);

        if (declaredSymbol is not null)
            return declaredSymbol;

        if (TryGetInvocationSymbol(node, semanticModel, cancellationToken, out ISymbol? invocationSymbol))
            return invocationSymbol;

        SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(node, cancellationToken);

        if (symbolInfo.Symbol is not null)
            return symbolInfo.Symbol;

        return symbolInfo.CandidateSymbols.Length == 1 ? symbolInfo.CandidateSymbols[0] : null;
    }

    static ISymbol? GetDeclaredSymbol(
        SyntaxToken token,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        SyntaxNode? declaration = token.Parent switch
        {
            VariableDeclaratorSyntax variable when variable.Identifier == token => variable,
            ParameterSyntax parameter when parameter.Identifier == token => parameter,
            TypeDeclarationSyntax type when type.Identifier == token => type,
            EnumDeclarationSyntax enumDeclaration when enumDeclaration.Identifier == token => enumDeclaration,
            DelegateDeclarationSyntax delegateDeclaration when delegateDeclaration.Identifier == token => delegateDeclaration,
            MethodDeclarationSyntax method when method.Identifier == token => method,
            ConstructorDeclarationSyntax constructor when constructor.Identifier == token => constructor,
            PropertyDeclarationSyntax property when property.Identifier == token => property,
            EventDeclarationSyntax eventDeclaration when eventDeclaration.Identifier == token => eventDeclaration,
            EnumMemberDeclarationSyntax enumMember when enumMember.Identifier == token => enumMember,
            LocalFunctionStatementSyntax localFunction when localFunction.Identifier == token => localFunction,
            TypeParameterSyntax typeParameter when typeParameter.Identifier == token => typeParameter,
            _ => null
        };

        return declaration is null ? null : semanticModel.GetDeclaredSymbol(declaration, cancellationToken);
    }

    static bool TryGetInvocationSymbol(
        SyntaxNode node,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out ISymbol? symbol)
    {
        symbol = null;
        InvocationExpressionSyntax? invocation = node.Parent switch
        {
            InvocationExpressionSyntax directInvocation => directInvocation,
            MemberAccessExpressionSyntax memberAccess when memberAccess.Name == node => memberAccess.Parent as InvocationExpressionSyntax,
            MemberBindingExpressionSyntax memberBinding when memberBinding.Name == node => memberBinding.Parent as InvocationExpressionSyntax,
            _ => null
        };

        if (invocation is null)
            return false;

        SymbolInfo symbolInfo = semanticModel.GetSymbolInfo(invocation, cancellationToken);
        symbol = symbolInfo.Symbol ?? (symbolInfo.CandidateSymbols.Length == 1 ? symbolInfo.CandidateSymbols[0] : null);
        return symbol is not null;
    }

    static string? GetDocumentationCommentId(ISymbol? symbol)
    {
        ISymbol? documentableSymbol = symbol switch
        {
            INamedTypeSymbol namedType => namedType.OriginalDefinition,
            IMethodSymbol { MethodKind: MethodKind.ReducedExtension, ReducedFrom: not null } method => method.ReducedFrom.OriginalDefinition,
            IMethodSymbol method => method.OriginalDefinition,
            IPropertySymbol property => property.OriginalDefinition,
            IFieldSymbol field => field.OriginalDefinition,
            IEventSymbol eventSymbol => eventSymbol.OriginalDefinition,
            _ => null
        };

        return documentableSymbol is null ? null : NormalizeDocumentationCommentId(DocumentationCommentId.CreateDeclarationId(documentableSymbol));
    }

    static string? NormalizeDocumentationCommentId(string? documentationCommentId)
    {
        if (string.IsNullOrWhiteSpace(documentationCommentId))
            return documentationCommentId;

        int returnTypeIndex = documentationCommentId.LastIndexOf('~');
        return returnTypeIndex < 0 ? documentationCommentId : documentationCommentId[..returnTypeIndex];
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

    static void AddMapped(
        List<ClassifiedToken> tokens,
        TextSpan span,
        string classification,
        string? documentationCommentId,
        SnippetCandidate candidate)
    {
        if (!candidate.TryMap(span, out int start, out int length))
            return;

        tokens.Add(new ClassifiedToken(start, length, classification, documentationCommentId));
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
