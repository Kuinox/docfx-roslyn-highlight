using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis.MSBuild;

namespace Docfx.RoslynHighlight.Core;

public sealed class ProjectCSharpCodeClassifierFactory : ICSharpCodeClassifierFactory
{
    static readonly object RegistrationLock = new();

    public async Task<ICSharpCodeClassifier> CreateAsync(string projectPath, CancellationToken cancellationToken = default)
    {
        RegisterMSBuild();

        MSBuildWorkspace workspace = MSBuildWorkspace.Create();
        Microsoft.CodeAnalysis.Project project = await workspace.OpenProjectAsync(projectPath, cancellationToken: cancellationToken);
        return new RoslynCSharpCodeClassifier(workspace, project);
    }

    static void RegisterMSBuild()
    {
        if (MSBuildLocator.IsRegistered)
            return;

        lock (RegistrationLock)
        {
            if (!MSBuildLocator.IsRegistered)
                MSBuildLocator.RegisterDefaults();
        }
    }
}
