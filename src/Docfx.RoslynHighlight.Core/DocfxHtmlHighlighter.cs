using System.Text;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.FileSystemGlobbing;

namespace Docfx.RoslynHighlight.Core;

public sealed class DocfxHtmlHighlighter
{
    const string InlineStyleId = "docfx-roslyn-highlight-style";
    const string ExternalStyleId = "docfx-roslyn-highlight-css";
    const string ExternalStyleFileName = "docfx-roslyn-highlight.css";

    readonly ICSharpCodeClassifierFactory classifierFactory;

    public DocfxHtmlHighlighter()
        : this(new ProjectCSharpCodeClassifierFactory())
    {
    }

    public DocfxHtmlHighlighter(ICSharpCodeClassifierFactory classifierFactory)
    {
        this.classifierFactory = classifierFactory;
    }

    public async Task<HighlightReport> HighlightAsync(HighlightOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateOptions(options);

        string sitePath = Path.GetFullPath(options.SitePath);
        string projectPath = Path.GetFullPath(options.ProjectPath);
        string[] files = GetHtmlFiles(sitePath, options.IncludePatterns).ToArray();

        HighlightReport report = new()
        {
            SitePath = sitePath,
            ProjectPath = projectPath,
            StartedAt = DateTimeOffset.UtcNow
        };

        if (files.Length == 0)
        {
            report.CompletedAt = DateTimeOffset.UtcNow;
            return report;
        }

        using ICSharpCodeClassifier classifier = await classifierFactory.CreateAsync(projectPath, cancellationToken);
        string css = ThemeStylesheet.Create(options.Theme);
        bool wroteExternalCss = false;

        foreach (string filePath in files)
        {
            FileHighlightResult fileResult = await HighlightFileAsync(
                sitePath,
                filePath,
                classifier,
                css,
                options.CssMode,
                cancellationToken);

            report.Files.Add(fileResult);
            report.FilesProcessed++;
            report.BlocksProcessed += fileResult.ProcessedBlocks;
            report.BlocksSkipped += fileResult.SkippedBlocks;
            report.BlocksFailed += fileResult.FailedBlocks;

            if (fileResult.Changed)
                report.FilesChanged++;

            foreach (CodeBlockHighlightResult block in fileResult.Blocks.Where(block => block.Status == CodeBlockStatus.Failed))
            {
                report.Warnings.Add(new HighlightWarning
                {
                    FilePath = fileResult.Path,
                    CodeBlockIndex = block.Index,
                    Message = block.Reason ?? "The C# code block could not be classified."
                });
            }

            if (options.CssMode == CssMode.External && fileResult.ProcessedBlocks > 0)
                wroteExternalCss = true;
        }

        if (options.CssMode == CssMode.External && wroteExternalCss)
            await File.WriteAllTextAsync(Path.Combine(sitePath, ExternalStyleFileName), css, new UTF8Encoding(false), cancellationToken);

        report.CompletedAt = DateTimeOffset.UtcNow;
        return report;
    }

    static void ValidateOptions(HighlightOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.SitePath))
            throw new ArgumentException("A site path is required.", nameof(options));

        if (string.IsNullOrWhiteSpace(options.ProjectPath))
            throw new ArgumentException("A project path is required.", nameof(options));

        if (!Directory.Exists(options.SitePath))
            throw new DirectoryNotFoundException($"The DocFX site directory does not exist: {options.SitePath}");

        if (!File.Exists(options.ProjectPath))
            throw new FileNotFoundException("The C# project file does not exist.", options.ProjectPath);
    }

    static IEnumerable<string> GetHtmlFiles(string sitePath, IReadOnlyList<string> includePatterns)
    {
        Matcher matcher = new(StringComparison.OrdinalIgnoreCase);
        IReadOnlyList<string> patterns = includePatterns.Count == 0 ? HighlightOptions.DefaultIncludePatterns : includePatterns;

        foreach (string pattern in patterns)
            matcher.AddInclude(pattern);

        return matcher.GetResultsInFullPath(sitePath).Order(StringComparer.OrdinalIgnoreCase);
    }

    static async Task<FileHighlightResult> HighlightFileAsync(
        string sitePath,
        string filePath,
        ICSharpCodeClassifier classifier,
        string css,
        CssMode cssMode,
        CancellationToken cancellationToken)
    {
        string originalHtml = await File.ReadAllTextAsync(filePath, cancellationToken);
        HtmlParser parser = new();
        IHtmlDocument document = await parser.ParseDocumentAsync(originalHtml, cancellationToken);
        IHtmlCollection<IElement> codeBlocks = document.QuerySelectorAll("pre code");

        FileHighlightResult result = new()
        {
            Path = Path.GetRelativePath(sitePath, filePath)
        };

        bool processedAny = false;
        int index = 0;

        foreach (IElement codeBlock in codeBlocks)
        {
            string? language = CodeBlockLanguage.Detect(codeBlock);

            if (!CodeBlockLanguage.IsCSharp(language))
            {
                result.SkippedBlocks++;
                result.Blocks.Add(new CodeBlockHighlightResult
                {
                    Index = index++,
                    Language = language,
                    Status = CodeBlockStatus.Skipped,
                    Reason = "The code block is not C#."
                });
                continue;
            }

            try
            {
                string source = codeBlock.TextContent;
                CSharpClassificationResult classification = await classifier.ClassifyAsync(source, cancellationToken);
                codeBlock.InnerHtml = SemanticHtmlRenderer.Render(source, classification.Tokens);
                codeBlock.ClassList.Remove("hljs");
                codeBlock.ClassList.Add("rh-code");
                codeBlock.ClassList.Add("nohighlight");
                codeBlock.SetAttribute("data-highlighted", "yes");
                result.ProcessedBlocks++;
                processedAny = true;
                result.Blocks.Add(new CodeBlockHighlightResult
                {
                    Index = index++,
                    Language = language,
                    Status = CodeBlockStatus.Processed
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result.FailedBlocks++;
                result.Blocks.Add(new CodeBlockHighlightResult
                {
                    Index = index++,
                    Language = language,
                    Status = CodeBlockStatus.Failed,
                    Reason = ex.Message
                });
            }
        }

        if (!processedAny)
            return result;

        InjectStylesheet(sitePath, filePath, document, css, cssMode);

        string updatedHtml = document.ToHtml();
        result.Changed = updatedHtml != originalHtml;

        if (result.Changed)
            await File.WriteAllTextAsync(filePath, updatedHtml, new UTF8Encoding(false), cancellationToken);

        return result;
    }

    static void InjectStylesheet(string sitePath, string filePath, IHtmlDocument document, string css, CssMode cssMode)
    {
        if (document.Head is null)
            return;

        if (cssMode == CssMode.Inject)
        {
            IElement style = document.GetElementById(InlineStyleId) ?? document.CreateElement("style");
            style.Id = InlineStyleId;
            style.TextContent = css;

            if (style.ParentElement is null)
                document.Head.AppendChild(style);

            return;
        }

        string cssPath = Path.Combine(sitePath, ExternalStyleFileName);
        string href = Path.GetRelativePath(Path.GetDirectoryName(filePath)!, cssPath).Replace('\\', '/');
        IElement link = document.GetElementById(ExternalStyleId) ?? document.CreateElement("link");
        link.Id = ExternalStyleId;
        link.SetAttribute("rel", "stylesheet");
        link.SetAttribute("href", href);

        if (link.ParentElement is null)
            document.Head.AppendChild(link);
    }
}
