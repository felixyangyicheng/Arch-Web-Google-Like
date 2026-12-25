using System.Runtime.CompilerServices;
using Google_Like_Blazor.Data;
using Google_Like_Blazor.Services;

namespace Google_Like_Blazor.Test;

/// <summary>
/// In-memory stand-in for the MongoDB-backed repository.
/// Counts calls so caching behaviour can be asserted.
/// </summary>
public class FakeFileRepo : IFileRepo
{
    public int SearchInFileNameCalls { get; private set; }
    public int SearchInContentCalls { get; private set; }

    public List<FileViewModel> Fixtures { get; } = new()
    {
        new FileViewModel { Id = "1", FileName = "tennis.pdf", Type = "application/pdf", Content = Array.Empty<byte>(), TextToPreview = "match tennis ball" },
        new FileViewModel { Id = "2", FileName = "football.pdf", Type = "application/pdf", Content = Array.Empty<byte>(), TextToPreview = "other text" },
    };

    public Task<List<FileModel>> GetAsync() => Task.FromResult(Fixtures.Select(f => (FileModel)f).ToList());
    public Task<FileModel?> GetAsync(string id) => Task.FromResult<FileModel?>(Fixtures.FirstOrDefault(f => f.Id == id));
    public Task<List<FileModel>> SearchByNameAsync(string name) => Task.FromResult(Fixtures.Select(f => (FileModel)f).ToList());
    public Task<bool> CreateAsync(FileModel obj) => Task.FromResult(true);
    public Task<bool> UpdateAsync(string id, FileModel obj) => Task.FromResult(true);
    public Task RemoveAsync(string id) => Task.CompletedTask;
    public Task<FileModel?> GetByNameAsync(string name) => Task.FromResult<FileModel?>(Fixtures.FirstOrDefault(f => f.FileName == name));

    public Task<List<FileViewModel>> SearchInContent(string keyword)
    {
        SearchInContentCalls++;
        return Task.FromResult(Fixtures.Where(f => f.TextToPreview.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList());
    }

    public Task<List<FileViewModel>> SearchInContentParelle(string keyword) => SearchInContent(keyword);
    public Task<List<FileViewModel>> SearchInContentParelleDeep2(string keyword) => SearchInContent(keyword);
    public Task<List<FileViewModel>> SearchInContentTask(string keyword) => SearchInContent(keyword);

    public async IAsyncEnumerable<FileViewModel> SearchInContentAsyncEnum(string keyword,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        foreach (var vm in await SearchInContent(keyword))
            yield return vm;
    }

    public Task<List<FileViewModel>> SearchInFileName(string keyword)
    {
        SearchInFileNameCalls++;
        return Task.FromResult(Fixtures.Where(f => f.FileName.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList());
    }
}
