namespace Docfx.RoslynHighlight.Core;

public sealed class HighlightWarning
{
    public string FilePath { get; set; } = "";

    public int? CodeBlockIndex { get; set; }

    public string Message { get; set; } = "";
}
