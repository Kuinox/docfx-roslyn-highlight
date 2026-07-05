using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight;

sealed class ParseResult
{
    ParseResult(HighlightOptions? options, string? error)
    {
        Options = options;
        Error = error;
    }

    public HighlightOptions? Options { get; }

    public string? Error { get; }

    public static ParseResult Success(HighlightOptions options) => new(options, null);

    public static ParseResult Failure(string error) => new(null, error);
}
