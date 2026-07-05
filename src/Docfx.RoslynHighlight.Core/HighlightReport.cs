namespace Docfx.RoslynHighlight.Core;

public sealed class HighlightReport
{
    public string SitePath { get; set; } = "";

    public string ProjectPath { get; set; } = "";

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset CompletedAt { get; set; }

    public int FilesProcessed { get; set; }

    public int FilesChanged { get; set; }

    public int BlocksProcessed { get; set; }

    public int BlocksSkipped { get; set; }

    public int BlocksFailed { get; set; }

    public bool HasWarnings => BlocksFailed > 0 || Warnings.Count > 0;

    public List<FileHighlightResult> Files { get; } = [];

    public List<HighlightWarning> Warnings { get; } = [];
}
