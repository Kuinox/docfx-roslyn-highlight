namespace Docfx.RoslynHighlight.Core;

public interface ICSharpCodeClassifierFactory
{
    Task<ICSharpCodeClassifier> CreateAsync(string projectPath, CancellationToken cancellationToken = default);
}
