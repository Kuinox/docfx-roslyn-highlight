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
    public async Task HighlightAsync_LinksTokensFromXrefMapWithRelativeHref()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        string articlePath = System.IO.Path.Combine(sitePath, "articles", "reading");
        Directory.CreateDirectory(articlePath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(articlePath, "index.html");
        string xrefMapPath = System.IO.Path.Combine(sitePath, "xrefmap.yml");
        await File.WriteAllTextAsync(htmlPath, """
            <html><head></head><body><pre><code class="lang-csharp">Widget widget;</code></pre></body></html>
            """);
        await File.WriteAllTextAsync(xrefMapPath, """
            references:
            - uid: Sample.Widget
              href: api/Sample.Widget.html#Sample_Widget
              commentId: T:Sample.Widget
            """);

        FakeClassifier classifier = new(source =>
            new CSharpClassificationResult(
            [
                new ClassifiedToken(0, "Widget".Length, "class-name", "T:Sample.Widget")
            ]));

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(classifier));
        await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath
        });

        string html = await File.ReadAllTextAsync(htmlPath);

        Assert.Contains("<a class=\"rh rh-symbol rh-class-name\" href=\"../../api/Sample.Widget.html#Sample_Widget\">Widget</a>", html);
    }

    [Fact]
    public async Task HighlightAsync_LinksApiSignatureTokenFromContextUid()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        string apiPath = System.IO.Path.Combine(sitePath, "api");
        Directory.CreateDirectory(apiPath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(apiPath, "Sample.Widget.html");
        await File.WriteAllTextAsync(htmlPath, """
            <html><head></head><body>
            <article data-uid="Sample.Widget">
            <h3 data-uid="Sample.Widget.Run">Run()</h3>
            <div><pre><code class="lang-csharp">public void Run()</code></pre></div>
            </article>
            </body></html>
            """);
        await File.WriteAllTextAsync(System.IO.Path.Combine(sitePath, "xrefmap.yml"), """
            references:
            - uid: Sample.Widget.Run
              name: Run()
              href: api/Sample.Widget.html#Sample_Widget_Run
              commentId: M:Sample.Widget.Run
            """);

        FakeClassifier classifier = new(source =>
            new CSharpClassificationResult(
            [
                new ClassifiedToken(source.IndexOf("Run", StringComparison.Ordinal), "Run".Length, "method-name")
            ]));

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(classifier));
        await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath
        });

        string html = await File.ReadAllTextAsync(htmlPath);

        Assert.Contains("<a class=\"rh rh-symbol rh-method-name\" href=\"Sample.Widget.html#Sample_Widget_Run\">Run</a>", html);
    }

    [Fact]
    public async Task HighlightAsync_LinksUnambiguousTypeNameFromXrefMap()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        Directory.CreateDirectory(sitePath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(sitePath, "index.html");
        await File.WriteAllTextAsync(htmlPath, """
            <html><head></head><body><pre><code class="lang-csharp">Widget widget;</code></pre></body></html>
            """);
        await File.WriteAllTextAsync(System.IO.Path.Combine(sitePath, "xrefmap.yml"), """
            references:
            - uid: Sample.Widget
              name: Widget
              href: api/Sample.Widget.html
              commentId: T:Sample.Widget
            """);

        FakeClassifier classifier = new(source =>
            new CSharpClassificationResult(
            [
                new ClassifiedToken(0, "Widget".Length, "identifier")
            ]));

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(classifier));
        await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath
        });

        string html = await File.ReadAllTextAsync(htmlPath);

        Assert.Contains("<a class=\"rh rh-symbol rh-identifier\" href=\"api/Sample.Widget.html\">Widget</a>", html);
    }

    [Fact]
    public async Task HighlightAsync_KeepsSpanWhenXrefMapIsMissing()
    {
        using TempDirectory temp = new();
        string sitePath = System.IO.Path.Combine(temp.Path, "site");
        Directory.CreateDirectory(sitePath);
        string projectPath = CreateProjectFile(temp.Path);
        string htmlPath = System.IO.Path.Combine(sitePath, "index.html");
        await File.WriteAllTextAsync(htmlPath, """
            <html><head></head><body><pre><code class="lang-csharp">Widget widget;</code></pre></body></html>
            """);

        FakeClassifier classifier = new(source =>
            new CSharpClassificationResult(
            [
                new ClassifiedToken(0, "Widget".Length, "class-name", "T:Sample.Widget")
            ]));

        DocfxHtmlHighlighter highlighter = new(new FakeClassifierFactory(classifier));
        await highlighter.HighlightAsync(new HighlightOptions
        {
            SitePath = sitePath,
            ProjectPath = projectPath
        });

        string html = await File.ReadAllTextAsync(htmlPath);

        Assert.Contains("<span class=\"rh rh-class-name\">Widget</span>", html);
        Assert.DoesNotContain("<a class=\"rh rh-symbol", html);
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
        Assert.Contains("a.rh-symbol", css);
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
