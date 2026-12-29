using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PrintShop.Api.Data;

namespace PrintShop.Api.Printing;

// Runs in the background and prints the orders, one at a time, from the oldest to the newest.
public class PrinterWorker(
    IServiceScopeFactory scopeFactory,
    IPrinter printer,
    FaultFlag faultFlag,
    IOptions<PrinterSettings> options,
    ILogger<PrinterWorker> logger) : BackgroundService
{
    private const int MaxAttempts = 3;
    private const string CorruptedName = "corrupted";

    private readonly PrinterSettings _settings = options.Value;

    //This func manages the process of the orders while the service is on
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var checkedForInterruptedOrder = false;

        //While the service is still open, continue to handle the orders
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Once per start. Check if there is an order that interrupted while printing
                if (!checkedForInterruptedOrder)
                {
                    //Mark all the waiting orders as delayed
                    await MarkDelayedOrders();
                    checkedForInterruptedOrder = true;
                }

                var foundOrder = await ProcessNextOrder(stoppingToken);

                if (!foundOrder)
                    await Task.Delay(_settings.PollingInterval, stoppingToken);
            }
            // An error must not end the loop: the same order is tried again after the delay.
            // When the service is stopping it is not a fault, so the loop just ends.
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "The printer worker failed. Trying again in {Delay}.", _settings.RetryDelay);
                faultFlag.Set();
                await Task.Delay(_settings.RetryDelay, stoppingToken);
            }
        }
    }

    // An order that is already Printing when the service starts was interrupted by a crash or a stop.
    // All the unfinished orders are late because of it, so all of them get the delay notice.
    private async Task MarkDelayedOrders()
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PrintShopDbContext>();

        if (await db.Orders.AnyAsync(o => o.Status == OrderStatus.Printing))
        {
            await db.Orders
                .Where(o => o.Status == OrderStatus.Received || o.Status == OrderStatus.Printing)
                .ExecuteUpdateAsync(set => set.SetProperty(o => o.DelayedByFault, true));
        }
    }
    /// <summary>
    /// The func retrieve the oldest order in the queue(db), check if it has copies to print,
    /// and attempts are less than 3, print and finish this order (status is ready)
    /// </summary>
    /// <param name="stoppingToken"></param>
    /// <returns>false when there is no order to print.</returns>
    private async Task<bool> ProcessNextOrder(CancellationToken stoppingToken)
    {
        // The worker lives as long as the service, but a DbContext must be short-lived.
        // So each order gets a new scope with a new DbContext.
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PrintShopDbContext>();

        var order = await db.Orders
            .Include(o => o.Photos)
            .ThenInclude(p => p.PrintedCopies)
            .Where(o => o.Status == OrderStatus.Received || o.Status == OrderStatus.Printing)
            .OrderBy(o => o.Id)
            .AsSplitQuery() // One simple query per table, instead of one big join.
            .FirstOrDefaultAsync();

        if (order is null)
        {
            faultFlag.Clear();
            return false;
        }

        // Checked before the attempts limit: an order that is fully printed must not become Failed.
        if (order.Photos.All(p => p.PrintedCopies.Count == p.Copies))
        {
            await FinishOrder(db, order, OrderStatus.Ready);
            return true;
        }

        if (order.Attempts >= MaxAttempts)
        {
            order.CanRetry = true;
            order.FailureReason = "We could not print your order because of a technical problem. " +
                                  "Please try again later, or contact the shop.";
            await FinishOrder(db, order, OrderStatus.Failed);
            return true;
        }

        order.Status = OrderStatus.Printing;
        order.StartedAt ??= DateTimeOffset.UtcNow;
        order.Attempts++;
        await db.SaveChangesAsync();

        // Checked before the first copy, so a bad order is never half printed.
        // The name without the extension: corrupted.jpg and corrupted.png both fail.
        var corruptedPhoto = order.Photos.FirstOrDefault(
            p => Path.GetFileNameWithoutExtension(p.FileName) == CorruptedName);

        if (corruptedPhoto is not null)
        {
            order.FailureReason = $"The file {corruptedPhoto.FileName} is damaged and cannot be printed.";
            await FinishOrder(db, order, OrderStatus.Failed);
            return true;
        }

        await PrintMissingCopies(db, order, stoppingToken);
        await FinishOrder(db, order, OrderStatus.Ready);
        return true;
    }

    //Review all the ordered copies, and print only those that are not yet printed.
    private async Task PrintMissingCopies(PrintShopDbContext db, Order order, CancellationToken stoppingToken)
    {
        foreach (var photo in order.Photos)
        {
            for (var copyNumber = 1; copyNumber <= photo.Copies; copyNumber++)
            {
                //This copy is already in the printedCopies table
                if (photo.PrintedCopies.Any(c => c.CopyNumber == copyNumber))
                    continue;

                //First print, than register in the PrintedCopies table
                await printer.PrintCopyAsync(photo, copyNumber, stoppingToken);

                photo.PrintedCopies.Add(new PrintedCopy
                {
                    CopyNumber = copyNumber,
                    PrintedAt = DateTimeOffset.UtcNow
                });
                order.Attempts = 0;

                // No stoppingToken here: a copy that was printed must be saved, even during a stop.
                await db.SaveChangesAsync();
                faultFlag.Clear();
            }
        }
    }

    private async Task FinishOrder(PrintShopDbContext db, Order order, OrderStatus status)
    {
        order.Status = status;
        order.CompletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        faultFlag.Clear();

        logger.LogInformation("Order {OrderId} is {Status}.", order.Id, status);
    }
}
