using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight.Tests;

sealed class ThrowingClassifier : ICSharpCodeClassifier
{
    public Task<CSharpClassificationResult> ClassifyAsync(string source, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("classification failed");

    public void Dispose()
    {
    }
}
