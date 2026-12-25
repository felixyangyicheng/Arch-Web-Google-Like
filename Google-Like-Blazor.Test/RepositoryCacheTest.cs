using Google_Like_Blazor.Services;
using Google_Like_Blazor.Utils;

namespace Google_Like_Blazor.Test;

public class RepositoryCacheTest
{
    [Fact]
    public async Task GetFiles_StoresResultInCache_SecondCallDoesNotHitRepo()
    {
        var repo = new FakeFileRepo();
        var cache = new RepositoryCache(repo, new MemoryCacheConfig());

        var first = await cache.GetFiles("tennis");
        var second = await cache.GetFiles("tennis");

        Assert.Equal(1, repo.SearchInContentCalls);
        Assert.Equal(first.Count, second.Count);
    }

    [Fact]
    public async Task GetFilesCount_UsesFileNameSearch_AndCaches()
    {
        var repo = new FakeFileRepo();
        var cache = new RepositoryCache(repo, new MemoryCacheConfig());

        var count = await cache.GetFilesCount();
        var count2 = await cache.GetFilesCount();

        Assert.Equal(2, count);       // both fixture files contain "pdf" in name
        Assert.Equal(count, count2);
        Assert.Equal(1, repo.SearchInFileNameCalls);
    }

    [Fact]
    public async Task GetFiles_DifferentKeywords_AreSeparateEntries()
    {
        var repo = new FakeFileRepo();
        var cache = new RepositoryCache(repo, new MemoryCacheConfig());

        var tennis = await cache.GetFiles("tennis");
        var football = await cache.GetFiles("football");

        Assert.Equal(2, repo.SearchInContentCalls);
        Assert.Single(tennis);            // content search matches TextToPreview only
        Assert.Empty(football);           // "football" is in a file NAME, not in content
    }
}
