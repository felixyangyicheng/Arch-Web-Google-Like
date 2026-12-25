using Google_Like_Blazor.Utils;

namespace Google_Like_Blazor.Test;

public class MemoryStorageUtilityTest
{
    [Fact]
    public void Set_Over50Entries_EvictsOldestHalf()
    {
        var storage = new MemoryStorageUtility();
        for (int i = 0; i < 50; i++)
            storage.Set($"key{i}", i);

        storage.Set("key50", 50); // triggers eviction of first 25

        Assert.Equal(26, storage.Storage.Count); // 50 - 25 + 1
        Assert.False(storage.Storage.ContainsKey("key0"));
        Assert.True(storage.Storage.ContainsKey("key49"));
        Assert.True(storage.Storage.ContainsKey("key50"));
    }

    [Fact]
    public void Set_SameKey_OverwritesValue()
    {
        var storage = new MemoryStorageUtility();
        storage.Set("k", "old");
        storage.Set("k", "new");

        Assert.Equal("new", storage.Storage["k"]);
        Assert.Single(storage.Storage);
    }
}
