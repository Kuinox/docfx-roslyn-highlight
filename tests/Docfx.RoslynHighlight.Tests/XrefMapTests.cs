using Docfx.RoslynHighlight.Core;

namespace Docfx.RoslynHighlight.Tests;

public sealed class XrefMapTests
{
    [Fact]
    public async Task LoadAsync_IndexesReferencesByCommentId()
    {
        using TempDirectory temp = new();
        string path = Path.Combine(temp.Path, "xrefmap.yml");
        await File.WriteAllTextAsync(path, """
            ### YamlMime:XRefMap
            references:
            - uid: Sample.Widget
              name: Widget
              href: api/Sample.Widget.html
              commentId: T:Sample.Widget
            - uid: Sample.Widget.Run
              name: Run()
              href: api/Sample.Widget.html#Sample_Widget_Run
              commentId: M:Sample.Widget.Run
            """);

        XrefMap map = await XrefMap.LoadAsync(path);

        Assert.True(map.TryGetHref("T:Sample.Widget", out string? typeHref));
        Assert.Equal("api/Sample.Widget.html", typeHref);
        Assert.True(map.TryGetHref("M:Sample.Widget.Run", out string? methodHref));
        Assert.Equal("api/Sample.Widget.html#Sample_Widget_Run", methodHref);
        Assert.True(map.TryGetEntryByUid("Sample.Widget.Run", out XrefMapEntry? methodEntry));
        Assert.Equal("M:Sample.Widget.Run", methodEntry.CommentId);
        Assert.True(map.TryGetUniqueTypeEntry("Widget", out XrefMapEntry? typeEntry));
        Assert.Equal("T:Sample.Widget", typeEntry.CommentId);
    }

    [Fact]
    public async Task LoadAsync_ReturnsEmptyMapForMissingFile()
    {
        XrefMap map = await XrefMap.LoadAsync(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "xrefmap.yml"));

        Assert.False(map.TryGetHref("T:Sample.Widget", out _));
    }
}
