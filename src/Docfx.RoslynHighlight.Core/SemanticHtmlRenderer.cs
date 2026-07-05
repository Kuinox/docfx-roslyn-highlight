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
            builder
                .Append("<span class=\"rh rh-")
                .Append(WebUtility.HtmlEncode(token.Classification))
                .Append("\">");
            AppendEncoded(builder, text);
            builder.Append("</span>");

            position = token.Start + token.Length;
        }

        AppendEncoded(builder, source[position..]);
        return builder.ToString();
    }

    static void AppendEncoded(StringBuilder builder, string text) => builder.Append(WebUtility.HtmlEncode(text));
}
