namespace Docfx.RoslynHighlight.Core;

public sealed class FileHighlightResult
{
    public string Path { get; set; } = "";

    public int ProcessedBlocks { get; set; }

    public int ProcessedInlineCode { get; set; }

    public int SkippedBlocks { get; set; }

    public int FailedBlocks { get; set; }

    public bool Changed { get; set; }

    public List<CodeBlockHighlightResult> Blocks { get; } = [];
}
