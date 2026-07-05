namespace Docfx.RoslynHighlight.Core;

public sealed class CodeBlockHighlightResult
{
    public int Index { get; set; }

    public CodeBlockStatus Status { get; set; }

    public string? Language { get; set; }

    public string? Reason { get; set; }
}
