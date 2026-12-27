namespace PrintShop.Api.Data;

public class Order
{
    // Grows with every new order, so the lowest Id is the oldest order.
    public int Id { get; set; }

    // Created by the website, one per order. Unique in the database.
    public Guid RequestId { get; set; }

    public string CustomerName { get; set; } = "";
    public OrderStatus Status { get; set; }

    // Shown to the customer when the order is Failed.
    public string? FailureReason { get; set; }

    // True only when the order failed because of a problem on our side.
    public bool CanRetry { get; set; }

    // Attempts in a row that did not print any copy.
    public int Attempts { get; set; }

    // True when a restart interrupted the printing while this order was unfinished.
    public bool DelayedByFault { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public List<OrderPhoto> Photos { get; set; } = [];
}
