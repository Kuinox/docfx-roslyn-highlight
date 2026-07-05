using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight.Tests;

public sealed class SemanticHtmlRendererTests
{
    [Fact]
    public void Render_EncodesTextAndWrapsClassifiedTokens()
    {
        string source = "Widget value = x < y;";

        string html = SemanticHtmlRenderer.Render(source,
        [
            new ClassifiedToken(0, "Widget".Length, "class-name"),
            new ClassifiedToken(source.IndexOf("<", StringComparison.Ordinal), 1, "operator")
        ]);

        Assert.Contains("<span class=\"rh rh-class-name\">Widget</span>", html);
        Assert.Contains("<span class=\"rh rh-operator\">&lt;</span>", html);
    }

    [Fact]
    public void Render_RendersLinkedTokensAsAnchors()
    {
        string source = "Widget value;";

        string html = SemanticHtmlRenderer.Render(source,
        [
            new ClassifiedToken(0, "Widget".Length, "class-name", "T:Sample.Widget", "../api/Sample.Widget.html#Sample_Widget")
        ]);

        Assert.Contains("<a class=\"rh rh-symbol rh-class-name\" href=\"../api/Sample.Widget.html#Sample_Widget\">Widget</a>", html);
    }

    [Fact]
    public void Render_EncodesLinkedTokenHref()
    {
        string source = "Widget";

        string html = SemanticHtmlRenderer.Render(source,
        [
            new ClassifiedToken(0, source.Length, "class-name", "T:Sample.Widget", "../api/Sample.Widget.html?x=1&name=\"Widget\"")
        ]);

        Assert.Contains("href=\"../api/Sample.Widget.html?x=1&amp;name=&quot;Widget&quot;\"", html);
    }
}
