using AngleSharp.Dom;

namespace Docfx.RoslynHighlight.Core;

static class CodeBlockLanguage
{
    public static string? Detect(IElement codeBlock)
    {
        foreach (string className in codeBlock.ClassList)
        {
            string normalized = className.Trim().ToLowerInvariant();

            if (normalized is "csharp" or "cs")
                return "csharp";

            if (normalized.StartsWith("lang-", StringComparison.Ordinal))
                return normalized["lang-".Length..];

            if (normalized.StartsWith("language-", StringComparison.Ordinal))
                return normalized["language-".Length..];
        }

        return null;
    }

    public static bool IsCSharp(string? language) => language is "csharp" or "cs";

    public static bool IsInvisibleCSharp(string? language) =>
        language is "csharp-invisible" or "cs-invisible";
}
