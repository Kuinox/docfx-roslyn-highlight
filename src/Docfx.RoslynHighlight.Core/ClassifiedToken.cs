namespace Docfx.RoslynHighlight.Core;

public sealed class ClassifiedToken
{
    public ClassifiedToken(
        int start,
        int length,
        string classification,
        string? documentationCommentId = null,
        string? href = null)
    {
        Start = start;
        Length = length;
        Classification = classification;
        DocumentationCommentId = documentationCommentId;
        Href = href;
    }

    public int Start { get; }

    public int Length { get; }

    public string Classification { get; }

    public string? DocumentationCommentId { get; }

    public string? Href { get; }

    public ClassifiedToken WithStart(int start) => new(start, Length, Classification, DocumentationCommentId, Href);

    public ClassifiedToken WithHref(string href) => new(Start, Length, Classification, DocumentationCommentId, href);
}
