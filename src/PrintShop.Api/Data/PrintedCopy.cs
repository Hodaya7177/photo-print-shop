namespace PrintShop.Api.Data;

// One row for each copy that was printed. After a restart, the worker skips these copies.
public class PrintedCopy
{
    public int Id { get; set; }
    public int OrderPhotoId { get; set; }
    public int CopyNumber { get; set; }
    public DateTimeOffset PrintedAt { get; set; }
}
