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
}
