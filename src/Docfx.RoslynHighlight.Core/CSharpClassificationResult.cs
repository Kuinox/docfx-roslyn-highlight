namespace Docfx.RoslynHighlight.Core;

public sealed class CSharpClassificationResult
{
    public CSharpClassificationResult(IReadOnlyList<ClassifiedToken> tokens)
    {
        Tokens = tokens;
    }

    public IReadOnlyList<ClassifiedToken> Tokens { get; }
}
