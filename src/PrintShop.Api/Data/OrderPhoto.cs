namespace PrintShop.Api.Data;

public class OrderPhoto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string FileName { get; set; } = "";
    public string Size { get; set; } = "";

    // How many copies the customer ordered.
    public int Copies { get; set; }

    // The copies that were already printed.
    public List<PrintedCopy> PrintedCopies { get; set; } = [];
}
