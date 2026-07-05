using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight.Tests;

sealed class FakeClassifier : ICSharpCodeClassifier
{
    readonly Func<string, CSharpClassificationResult> classify;

    public FakeClassifier(Func<string, CSharpClassificationResult> classify)
    {
        this.classify = classify;
    }

    public Task<CSharpClassificationResult> ClassifyAsync(string source, CancellationToken cancellationToken = default) =>
        Task.FromResult(classify(source));

    public void Dispose()
    {
    }
}
