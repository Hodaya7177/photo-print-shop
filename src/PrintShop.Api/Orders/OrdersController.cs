using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PrintShop.Api.Data;
using PrintShop.Api.Printing;

namespace PrintShop.Api.Orders;

[ApiController]
[Route("orders")]
[Produces("application/json")]
public class OrdersController(PrintShopDbContext db, FaultFlag faultFlag) : ControllerBase
{
    // SQLite's extended error code for a unique index violation (SQLITE_CONSTRAINT_UNIQUE).
    private const int SqliteUniqueViolation = 2067;

    /// <summary>Creates an order. A repeated requestId returns the existing order.</summary>
    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderResponse>> Create(CreateOrderRequest request)
    {
        foreach (var (field, message) in OrderValidator.Validate(request))
            ModelState.AddModelError(field, message);
        //The order containes invalid fields
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        // The "!" marks are safe: the validator already checked these fields.
        var order = new Order
        {
            RequestId = request.RequestId!.Value,
            CustomerName = request.CustomerName!,
            Status = OrderStatus.Received,
            CreatedAt = DateTimeOffset.UtcNow,
            Photos = request.Photos!.Select(p => new OrderPhoto
            {
                FileName = p!.FileName!,
                Size = p.Size!,
                Copies = p.Copies
            }).ToList()
        };

        db.Orders.Add(order);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsDuplicateRequestId(ex))
        {
            // Another request with the same requestId was saved first. Return that order.
            // Clear() makes the context forget the order that we failed to save.
            db.ChangeTracker.Clear();
            var existing = await db.Orders.AsNoTracking()
                .Include(o => o.Photos)
                .SingleAsync(o => o.RequestId == order.RequestId);
            return Ok(OrderResponse.FromOrder(existing, faultFlag.IsSet));
        }

        //return 201 response.
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, OrderResponse.FromOrder(order, faultFlag.IsSet));
    }

    /// <summary>Returns one order and its current status.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(int id)
    {
        var order = await FindOrder(id);
        return order is null ? NotFound() : OrderResponse.FromOrder(order, faultFlag.IsSet);
    }

    /// <summary>Returns all orders, with an optional filter by status.</summary>
    [HttpGet]
    [ProducesResponseType<List<OrderResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<OrderResponse>>> GetAll(OrderStatus? status)
    {
        // An unknown status never gets here: [ApiController] already returned 400.
        var query = db.Orders.AsNoTracking().Include(o => o.Photos).AsQueryable();

        if (status is not null)
            query = query.Where(o => o.Status == status);

        var orders = await query.OrderBy(o => o.Id).ToListAsync();
        return orders.Select(order => OrderResponse.FromOrder(order, faultFlag.IsSet)).ToList();
    }

    /// <summary>Puts an order that failed because of a technical problem back in the queue.</summary>
    [HttpPost("{id:int}/retry")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Retry(int id)
    {
        // One UPDATE statement that checks and changes together. After a double click,
        // the second request changes nothing, even if the worker already took the order.
        var updated = await db.Orders
            .Where(o => o.Id == id && o.Status == OrderStatus.Failed && o.CanRetry)
            .ExecuteUpdateAsync(set => set
                .SetProperty(o => o.Status, OrderStatus.Received)
                .SetProperty(o => o.CanRetry, false)
                .SetProperty(o => o.Attempts, 0)
                .SetProperty(o => o.FailureReason, (string?)null)
                .SetProperty(o => o.CompletedAt, (DateTimeOffset?)null));

        var order = await FindOrder(id);

        if (order is null)
            return NotFound();

        if (updated == 0 && order.Status is OrderStatus.Ready or OrderStatus.Failed)
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "This order cannot be retried.");

        return OrderResponse.FromOrder(order, faultFlag.IsSet);
    }

    private Task<Order?> FindOrder(int id) =>
        db.Orders.AsNoTracking().Include(o => o.Photos).SingleOrDefaultAsync(o => o.Id == id);

    // Only this specific error means "duplicate order". Other database errors are not hidden.
    private static bool IsDuplicateRequestId(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation } sqliteError
        && sqliteError.Message.Contains("Orders.RequestId");
}
