using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight.Tests;

sealed class FakeClassifierFactory : ICSharpCodeClassifierFactory
{
    readonly ICSharpCodeClassifier classifier;

    public FakeClassifierFactory(ICSharpCodeClassifier classifier)
    {
        this.classifier = classifier;
    }

    public Task<ICSharpCodeClassifier> CreateAsync(string projectPath, CancellationToken cancellationToken = default) =>
        Task.FromResult(classifier);
}
