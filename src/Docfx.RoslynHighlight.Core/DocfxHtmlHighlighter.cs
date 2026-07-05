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
        XrefMap xrefMap = await XrefMap.LoadAsync(ResolveXrefMapPath(options, sitePath), cancellationToken);
        bool wroteExternalCss = false;

        foreach (string filePath in files)
        {
            FileHighlightResult fileResult = await HighlightFileAsync(
                sitePath,
                filePath,
                classifier,
                xrefMap,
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

    static string? ResolveXrefMapPath(HighlightOptions options, string sitePath)
    {
        if (!string.IsNullOrWhiteSpace(options.XrefMapPath))
            return Path.GetFullPath(options.XrefMapPath);

        string defaultPath = Path.Combine(sitePath, "xrefmap.yml");
        return File.Exists(defaultPath) ? defaultPath : null;
    }

    static async Task<FileHighlightResult> HighlightFileAsync(
        string sitePath,
        string filePath,
        ICSharpCodeClassifier classifier,
        XrefMap xrefMap,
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
                XrefMapEntry? contextEntry = GetContextEntry(codeBlock, xrefMap);
                CSharpClassificationResult classification = await classifier.ClassifyAsync(source, cancellationToken);
                IReadOnlyList<ClassifiedToken> tokens = ResolveTokenLinks(sitePath, filePath, source, classification.Tokens, xrefMap, contextEntry);
                codeBlock.InnerHtml = SemanticHtmlRenderer.Render(source, tokens);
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

    static IReadOnlyList<ClassifiedToken> ResolveTokenLinks(
        string sitePath,
        string filePath,
        string source,
        IReadOnlyList<ClassifiedToken> tokens,
        XrefMap xrefMap,
        XrefMapEntry? contextEntry)
    {
        List<ClassifiedToken> linkedTokens = new(tokens.Count);

        foreach (ClassifiedToken token in tokens)
        {
            string text = source.Substring(token.Start, token.Length);

            if (TryResolveTokenEntry(token, text, xrefMap, contextEntry, out XrefMapEntry? entry))
            {
                linkedTokens.Add(token.WithHref(ToRelativeHref(sitePath, filePath, entry.Href)));
                continue;
            }

            linkedTokens.Add(token);
        }

        return linkedTokens;
    }

    static bool TryResolveTokenEntry(
        ClassifiedToken token,
        string text,
        XrefMap xrefMap,
        XrefMapEntry? contextEntry,
        out XrefMapEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(token.DocumentationCommentId)
            && xrefMap.TryGetEntryByCommentId(token.DocumentationCommentId, out entry!))
            return true;

        if (contextEntry is not null && IsContextToken(token, text, contextEntry))
        {
            entry = contextEntry;
            return true;
        }

        if (IsPotentialTypeToken(token, text) && xrefMap.TryGetUniqueTypeEntry(text, out entry!))
            return true;

        entry = null!;
        return false;
    }

    static XrefMapEntry? GetContextEntry(IElement codeBlock, XrefMap xrefMap)
    {
        string? uid = FindNearestUid(codeBlock);
        return uid is not null && xrefMap.TryGetEntryByUid(uid, out XrefMapEntry? entry) ? entry : null;
    }

    static string? FindNearestUid(IElement element)
    {
        IElement? current = element;

        while (current is not null)
        {
            string? uid = current.GetAttribute("data-uid");

            if (!string.IsNullOrWhiteSpace(uid))
                return uid;

            for (IElement? previous = current.PreviousElementSibling; previous is not null; previous = previous.PreviousElementSibling)
            {
                uid = FindLastUid(previous);

                if (!string.IsNullOrWhiteSpace(uid))
                    return uid;
            }

            current = current.ParentElement;
        }

        return null;
    }

    static string? FindLastUid(IElement element)
    {
        string? lastUid = element.GetAttribute("data-uid");

        foreach (IElement descendant in element.QuerySelectorAll("[data-uid]"))
            lastUid = descendant.GetAttribute("data-uid");

        return lastUid;
    }

    static bool IsContextToken(ClassifiedToken token, string text, XrefMapEntry entry)
    {
        string? identifier = GetEntryIdentifier(entry);

        if (!string.Equals(text, identifier, StringComparison.Ordinal))
            return false;

        if (entry.CommentId.StartsWith("T:", StringComparison.Ordinal))
            return IsTypeClassification(token.Classification) || token.Classification == "identifier";

        if (entry.CommentId.StartsWith("M:", StringComparison.Ordinal))
            return token.Classification is "method-name" or "extension-method-name" or "identifier";

        if (entry.CommentId.StartsWith("P:", StringComparison.Ordinal))
            return token.Classification is "property-name" or "identifier";

        if (entry.CommentId.StartsWith("F:", StringComparison.Ordinal))
            return token.Classification is "field-name" or "identifier";

        if (entry.CommentId.StartsWith("E:", StringComparison.Ordinal))
            return token.Classification is "event-name" or "identifier";

        return false;
    }

    static bool IsPotentialTypeToken(ClassifiedToken token, string text) =>
        !string.IsNullOrWhiteSpace(text)
            && char.IsUpper(text[0])
            && (IsTypeClassification(token.Classification) || token.Classification == "identifier");

    static bool IsTypeClassification(string classification) =>
        classification is "class-name"
            or "struct-name"
            or "interface-name"
            or "enum-name"
            or "delegate-name"
            or "type-name";

    static string? GetEntryIdentifier(XrefMapEntry entry)
    {
        string identifier = entry.Name ?? entry.Uid;
        int parenthesisIndex = identifier.IndexOf('(', StringComparison.Ordinal);

        if (parenthesisIndex >= 0)
            identifier = identifier[..parenthesisIndex];

        int dotIndex = identifier.LastIndexOf('.');

        if (dotIndex >= 0)
            identifier = identifier[(dotIndex + 1)..];

        int genericIndex = identifier.IndexOf('<', StringComparison.Ordinal);

        if (genericIndex >= 0)
            identifier = identifier[..genericIndex];

        int arityIndex = identifier.IndexOf('`', StringComparison.Ordinal);

        if (arityIndex >= 0)
            identifier = identifier[..arityIndex];

        if (identifier == "#ctor")
        {
            string uid = entry.Uid;
            int constructorIndex = uid.IndexOf(".#ctor", StringComparison.Ordinal);

            if (constructorIndex >= 0)
                return GetEntryIdentifier(new XrefMapEntry(uid[..constructorIndex], null, "T:" + uid[..constructorIndex], entry.Href));
        }

        return string.IsNullOrWhiteSpace(identifier) ? null : identifier;
    }

    static string ToRelativeHref(string sitePath, string filePath, string href)
    {
        if (Uri.TryCreate(href, UriKind.Absolute, out Uri? uri) && uri.IsAbsoluteUri)
            return href;

        int fragmentIndex = href.IndexOf('#', StringComparison.Ordinal);
        string path = fragmentIndex < 0 ? href : href[..fragmentIndex];
        string fragment = fragmentIndex < 0 ? "" : href[fragmentIndex..];

        if (string.IsNullOrWhiteSpace(path))
            return href;

        string targetPath = Path.GetFullPath(Path.Combine(sitePath, path.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar)));
        string sourceDirectory = Path.GetDirectoryName(filePath)!;
        string relativePath = Path.GetRelativePath(sourceDirectory, targetPath).Replace('\\', '/');
        return relativePath + fragment;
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
