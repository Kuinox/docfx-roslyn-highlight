using Microsoft.CodeAnalysis.Text;

namespace Docfx.RoslynHighlight.Core;

sealed class SnippetCandidate
{
    SnippetCandidate(string source, int start, int length)
    {
        Source = source;
        Start = start;
        Length = length;
    }

    public string Source { get; }

    int Start { get; }

    int Length { get; }

    public static SnippetCandidate FromSource(string source) => new(source, 0, source.Length);

    public static SnippetCandidate FromMethodBody(string source)
    {
        const string prefix = "internal static class __DocfxRoslynHighlightSnippetHost { static void M() {\n";
        const string suffix = "\n} }";
        return new SnippetCandidate(prefix + source + suffix, prefix.Length, source.Length);
    }

    public static SnippetCandidate FromTypeBody(string source)
    {
        const string prefix = "internal static class __DocfxRoslynHighlightSnippetHost {\n";
        const string suffix = "\n}";
        return new SnippetCandidate(prefix + source + suffix, prefix.Length, source.Length);
    }

    public bool TryMap(TextSpan span, out int start, out int length)
    {
        int sourceEnd = Start + Length;
        int spanEnd = span.Start + span.Length;

        if (span.Start < Start || spanEnd > sourceEnd)
        {
            start = 0;
            length = 0;
            return false;
        }

        start = span.Start - Start;
        length = span.Length;
        return true;
    }
}
