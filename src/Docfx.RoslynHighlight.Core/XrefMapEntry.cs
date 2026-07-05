namespace Docfx.RoslynHighlight.Core;

public sealed class XrefMapEntry
{
    public XrefMapEntry(string uid, string? name, string commentId, string href)
    {
        Uid = uid;
        Name = name;
        CommentId = commentId;
        Href = href;
    }

    public string Uid { get; }

    public string? Name { get; }

    public string CommentId { get; }

    public string Href { get; }
}
