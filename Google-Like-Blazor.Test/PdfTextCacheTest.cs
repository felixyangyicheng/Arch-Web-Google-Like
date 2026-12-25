using Google_Like_Blazor.Utils;

namespace Google_Like_Blazor.Test;

public class PdfTextCacheTest
{
    [Fact]
    public void Set_ThenTryGet_ReturnsCachedPages()
    {
        var cache = new PdfTextCache();
        cache.Set("id1", new[] { "page one", "page two" });

        Assert.True(cache.TryGet("id1", out var pages));
        Assert.Equal(2, pages.Length);
        Assert.Equal("page one", pages[0]);
    }

    [Fact]
    public void TryGet_UnknownId_ReturnsFalseAndEmpty()
    {
        var cache = new PdfTextCache();

        Assert.False(cache.TryGet("missing", out var pages));
        Assert.Empty(pages);
    }

    [Fact]
    public void Remove_InvalidatesEntry()
    {
        var cache = new PdfTextCache();
        cache.Set("id1", new[] { "text" });

        cache.Remove("id1");

        Assert.False(cache.TryGet("id1", out _));
    }

    [Fact]
    public void Count_ReflectsEntries()
    {
        var cache = new PdfTextCache();
        cache.Set("a", new[] { "1" });
        cache.Set("b", new[] { "2" });

        Assert.Equal(2, cache.Count);
    }
}
