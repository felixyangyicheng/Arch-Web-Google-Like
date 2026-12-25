using Microsoft.Extensions.Caching.Memory;

namespace Google_Like_Blazor.Utils;

/// <summary>
/// Caches extracted PDF text per file ID to avoid re-parsing PDFs on every search.
/// Uses <see cref="MemoryCache"/> with a byte-weighted size limit so memory is
/// bounded by actual payload, not by document count, plus sliding expiration so
/// recently-accessed documents stay hot while inactive ones are evicted.
/// </summary>
/// <remarks>
/// ⚡ This is the single biggest performance win for search: PdfPig parsing
/// is CPU-intensive and I/O-heavy. A cache hit skips it entirely.
/// </remarks>
public class PdfTextCache
{
    private readonly MemoryCache _cache;
    private const long DefaultMaxBytes = 128L * 1024 * 1024; // 128 MB

    public PdfTextCache(IOptions<PdfTextCacheOptions>? options = null)
    {
        var maxBytes = options?.Value.MaxCacheBytes ?? DefaultMaxBytes;
        _cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = maxBytes });
    }

    /// <summary>Try to get cached text pages for a file.</summary>
    public bool TryGet(string fileId, out string[] pages)
    {
        if (_cache.TryGetValue(fileId, out object? cached) && cached is string[] arr)
        {
            pages = arr;
            return true;
        }
        pages = Array.Empty<string>();
        return false;
    }

    /// <summary>Store extracted pages for a file.</summary>
    public void Set(string fileId, string[] pages)
    {
        // Approximate payload size (.NET strings are UTF-16 => 2 bytes/char).
        long size = 0;
        foreach (var page in pages)
            size += page.Length * 2L;
        _cache.Set(fileId, pages, new MemoryCacheEntryOptions
        {
            Size = size,
            SlidingExpiration = TimeSpan.FromMinutes(10),
            AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
        });
    }

    /// <summary>Invalidate cached text for a file (e.g. after update).</summary>
    public void Remove(string fileId) => _cache.Remove(fileId);

    /// <summary>Total entries currently cached.</summary>
    public int Count => _cache.Count;
}

/// <summary>Configuration for <see cref="PdfTextCache"/>.</summary>
public class PdfTextCacheOptions
{
    /// <summary>Maximum total bytes of cached text (default 128 MB).</summary>
    public long MaxCacheBytes { get; set; } = 128L * 1024 * 1024;
}
