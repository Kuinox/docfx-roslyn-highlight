using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight.Tests;

public sealed class DocfxHtmlHighlighterTests
{
    [Fact]
    public async Task HighlightAsync_RewritesCSharpBlocksAndReportsSkippedBlocks()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        Directory.CreateDirectory(sitePath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(sitePath, "index.html");
        await File.WriteAllTextAsync(htmlPath, """
            <!doctype html>
            <html>
            <head><title>Sample</title></head>
            <body>
            <pre><code class="lang-csharp">Widget widget = new Widget();</code></pre>
            <pre><code class="lang-json">{ "value": 1 }</code></pre>
            </body>
            </html>
            """);

        FakeClassifier classifier = new(source =>
            new CSharpClassificationResult(
            [
                new ClassifiedToken(source.IndexOf("Widget", StringComparison.Ordinal), "Widget".Length, "class-name")
            ]));

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(classifier));
        HighlightReport report = await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath
        });

        string html = await File.ReadAllTextAsync(htmlPath);

        Assert.Equal(1, report.BlocksProcessed);
        Assert.Equal(1, report.BlocksSkipped);
        Assert.Equal(0, report.BlocksFailed);
        Assert.Equal(1, report.FilesChanged);
        Assert.Contains("rh-class-name", html);
        Assert.Contains("nohighlight", html);
        Assert.Contains("data-highlighted=\"yes\"", html);
        Assert.Contains("docfx-roslyn-highlight-style", html);
        Assert.Contains("lang-json", html);
    }

    [Fact]
    public async Task HighlightAsync_WritesExternalCssWhenRequested()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        string nestedPath = System.IO.Path.Combine(sitePath, "articles");
        Directory.CreateDirectory(nestedPath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(nestedPath, "index.html");
        await File.WriteAllTextAsync(htmlPath, """
            <html><head></head><body><pre><code class="language-csharp">Widget value;</code></pre></body></html>
            """);

        FakeClassifier classifier = new(source =>
            new CSharpClassificationResult(
            [
                new ClassifiedToken(0, "Widget".Length, "class-name")
            ]));

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(classifier));
        await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath,
            CssMode = CssMode.External
        });

        string html = await File.ReadAllTextAsync(htmlPath);
        string css = await File.ReadAllTextAsync(System.IO.Path.Combine(sitePath, "docfx-roslyn-highlight.css"));

        Assert.Contains("href=\"../docfx-roslyn-highlight.css\"", html);
        Assert.Contains(".rh-class-name", css);
        Assert.Contains("pre code.rh-code", css);
    }

    [Fact]
    public async Task HighlightAsync_RemovesHighlightJsClassFromProcessedBlocks()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        Directory.CreateDirectory(sitePath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(sitePath, "index.html");
        await File.WriteAllTextAsync(htmlPath, """
            <html><head></head><body><pre><code class="lang-csharp hljs">Widget value;</code></pre></body></html>
            """);

        FakeClassifier classifier = new(source =>
            new CSharpClassificationResult(
            [
                new ClassifiedToken(0, "Widget".Length, "class-name")
            ]));

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(classifier));
        await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath
        });

        string html = await File.ReadAllTextAsync(htmlPath);

        Assert.Contains("rh-code", html);
        Assert.Contains("nohighlight", html);
        Assert.DoesNotContain("hljs", html);
    }

    [Fact]
    public async Task HighlightAsync_KeepsOriginalBlockWhenClassificationFails()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        Directory.CreateDirectory(sitePath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(sitePath, "index.html");
        string originalHtml = "<html><head></head><body><pre><code class=\"lang-csharp\">Widget value;</code></pre></body></html>";
        await File.WriteAllTextAsync(htmlPath, originalHtml);

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(new ThrowingClassifier()));
        HighlightReport report = await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath
        });

        string html = await File.ReadAllTextAsync(htmlPath);

        Assert.Equal(1, report.BlocksFailed);
        Assert.Single(report.Warnings);
        Assert.Equal(originalHtml, html);
    }

    static string CreateProjectFile(string root)
    {
        string projectPath = System.IO.Path.Combine(root, "Sample.csproj");
        File.WriteAllText(projectPath, """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);
        return projectPath;
    }
}
