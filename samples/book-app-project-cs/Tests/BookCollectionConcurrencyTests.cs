using BookApp.Services;

namespace BookApp.Tests;

public class BookCollectionConcurrencyTests : IDisposable
{
    private readonly string _tempFile;

    public BookCollectionConcurrencyTests()
    {
        _tempFile = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString() + ".json");
        File.WriteAllText(_tempFile, "[]");
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile)) File.Delete(_tempFile);
    }

    [Fact]
    public void ConcurrentAdds_ShouldNotLoseData()
    {
        var collection = new BookCollection(_tempFile);
        var items = 100;

        Parallel.For(0, items, i =>
        {
            collection.AddBook($"Title {i}", "Author", 2000 + (i % 20));
        });

        // Allow a brief moment for background IO to finish (SaveBooks is synchronous but be defensive)
        Thread.Sleep(100);

        Assert.Equal(items, collection.Books.Count);
    }

    [Fact]
    public void ConstructorRejectsAbsoluteOutsideBase_ShouldThrow()
    {
        // create a path outside of AppContext.BaseDirectory
        var outside = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".json");
        File.WriteAllText(outside, "[]");

        Assert.Throws<ArgumentException>(() => new BookCollection(outside));

        File.Delete(outside);
    }
}
