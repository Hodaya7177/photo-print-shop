using Microsoft.EntityFrameworkCore;
using PrintShop.Api.Data;

namespace PrintShop.Tests;

// A temporary SQLite file. Each test has its own file, so the tests cannot affect each other.
public class TestDatabase : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"printshop-test-{Guid.NewGuid()}.db");

    // Pooling=False closes the file after each use, so that it can be deleted at the end.
    public string ConnectionString => $"Data Source={_path};Pooling=False";

    // For preparing or checking the data directly, without the API.
    public PrintShopDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PrintShopDbContext>().UseSqlite(ConnectionString).Options);

    // The copy numbers that are saved in the database, for all the orders.
    public async Task<List<int>> GetSavedCopies()
    {
        using var db = CreateContext();
        return await db.PrintedCopies.OrderBy(c => c.Id).Select(c => c.CopyNumber).ToListAsync();
    }

    public void Dispose()
    {
        // SQLite can leave two helper files next to the database file.
        foreach (var file in new[] { _path, _path + "-wal", _path + "-shm" })
            File.Delete(file);
    }
}
