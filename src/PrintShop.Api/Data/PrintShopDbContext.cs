using Microsoft.EntityFrameworkCore;

namespace PrintShop.Api.Data;

public class PrintShopDbContext(DbContextOptions<PrintShopDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderPhoto> OrderPhotos => Set<OrderPhoto>();
    public DbSet<PrintedCopy> PrintedCopies => Set<PrintedCopy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // This index is what really prevents duplicate orders.
        modelBuilder.Entity<Order>().HasIndex(o => o.RequestId).IsUnique();

        // Save the status as text, so the database is easy to read.
        modelBuilder.Entity<Order>().Property(o => o.Status).HasConversion<string>();

        // The same copy cannot be saved twice.
        modelBuilder.Entity<PrintedCopy>().HasIndex(c => new { c.OrderPhotoId, c.CopyNumber }).IsUnique();
    }
}
