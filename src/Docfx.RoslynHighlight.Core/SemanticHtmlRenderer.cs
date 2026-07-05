using System.Net;
using System.Text;

namespace Docfx.RoslynHighlight.Core;

public static class SemanticHtmlRenderer
{
    public static string Render(string source, IReadOnlyList<ClassifiedToken> tokens)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(tokens);

        StringBuilder builder = new(source.Length);
        int position = 0;

        foreach (ClassifiedToken token in tokens.OrderBy(token => token.Start))
        {
            if (token.Start < position || token.Start > source.Length)
                continue;

            if (token.Length <= 0 || token.Start + token.Length > source.Length)
                continue;

            AppendEncoded(builder, source[position..token.Start]);

            string text = source.Substring(token.Start, token.Length);
            AppendToken(builder, token, text);

            position = token.Start + token.Length;
        }

        AppendEncoded(builder, source[position..]);
        return builder.ToString();
    }

    static void AppendToken(StringBuilder builder, ClassifiedToken token, string text)
    {
        string classification = WebUtility.HtmlEncode(token.Classification);

        if (!string.IsNullOrWhiteSpace(token.Href))
        {
            builder
                .Append("<a class=\"rh rh-symbol rh-")
                .Append(classification)
                .Append("\" href=\"")
                .Append(WebUtility.HtmlEncode(token.Href))
                .Append("\">");
            AppendEncoded(builder, text);
            builder.Append("</a>");
            return;
        }

        builder
            .Append("<span class=\"rh rh-")
            .Append(classification)
            .Append("\">");
        AppendEncoded(builder, text);
        builder.Append("</span>");
    }

    static void AppendEncoded(StringBuilder builder, string text) => builder.Append(WebUtility.HtmlEncode(text));
}
