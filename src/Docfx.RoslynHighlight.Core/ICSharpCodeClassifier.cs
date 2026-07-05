namespace Docfx.RoslynHighlight.Core;

public interface ICSharpCodeClassifier : IDisposable
{
    Task<CSharpClassificationResult> ClassifyAsync(string source, CancellationToken cancellationToken = default);
}
