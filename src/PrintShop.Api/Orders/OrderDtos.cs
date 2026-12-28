using PrintShop.Api.Data;

namespace PrintShop.Api.Orders;

// The fields are nullable because the client may leave them out. OrderValidator checks them.
public class CreateOrderRequest
{
    /// <example>6f1c2a52-8d0e-4b57-9a43-2f3f0c1b7e11</example>
    public Guid? RequestId { get; set; }

    /// <example>Dana Levi</example>
    public string? CustomerName { get; set; }

    /// <example>[{ "fileName": "beach.jpg", "size": "10x15", "copies": 2 }, { "fileName": "family.jpg", "size": "20x30", "copies": 1 }]</example>
    public List<PhotoRequest?>? Photos { get; set; }
}

public class PhotoRequest
{
    public string? FileName { get; set; }
    public string? Size { get; set; }
    public int Copies { get; set; }
}

//Create the photo response structure
public record PhotoResponse(string FileName, string Size, int Copies);

//Create the order response structure
public record OrderResponse(
    int Id,
    Guid RequestId,
    string CustomerName,
    OrderStatus Status,
    string? FailureReason,
    bool CanRetry,
    string? Notice,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    List<PhotoResponse> Photos)
{
    public const string DelayNotice =
        "We are having a technical problem that is delaying your order. " +
        "We are working on it and are sorry for the delay.";

    //Static method that returns the response after the order creation request
    public static OrderResponse FromOrder(Order order, bool workerIsFailing)
    {
        var isUnfinished = order.Status is OrderStatus.Received or OrderStatus.Printing;

        return new OrderResponse(
            order.Id,
            order.RequestId,
            order.CustomerName,
            order.Status,
            order.FailureReason,
            order.CanRetry,
            //If the order is unfinished and delayed because of us -> the customer will get a message. else -> nothing
            isUnfinished && (order.DelayedByFault || workerIsFailing) ? DelayNotice : null,
            order.CreatedAt,
            order.StartedAt,
            order.CompletedAt,
            order.Photos.Select(p => new PhotoResponse(p.FileName, p.Size, p.Copies)).ToList());
    }
}
