namespace Docfx.RoslynHighlight.Core;

public sealed class HighlightOptions
{
    public static readonly IReadOnlyList<string> DefaultIncludePatterns = ["**/*.html"];

    public required string SitePath { get; init; }

    public required string ProjectPath { get; init; }

    public IReadOnlyList<string> IncludePatterns { get; init; } = DefaultIncludePatterns;

    public CssMode CssMode { get; init; } = CssMode.Inject;

    public HighlightTheme Theme { get; init; } = HighlightTheme.Auto;

    public string? XrefMapPath { get; init; }

    public string? ReportPath { get; init; }

    public bool FailOnWarning { get; init; }
}
