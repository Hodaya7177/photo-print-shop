using System.Net;
using Microsoft.EntityFrameworkCore;
using PrintShop.Api.Data;
using PrintShop.Api.Orders;

namespace PrintShop.Tests;

public class OrderTests
{
    [Fact]
    public async Task Valid_order_becomes_Ready()
    {
        using var database = new TestDatabase();
        await using var app = new TestApp(database);
        var client = app.CreateClient();

        var orderId = await TestApp.CreateOrder(client, "beach.jpg", copies: 2);

        await TestApp.WaitForStatus(client, orderId, OrderStatus.Ready);
        Assert.Equal([1, 2], await database.GetSavedCopies());
    }

    [Theory]
    [InlineData("corrupted.jpg")]
    [InlineData("corrupted.png")]
    public async Task Corrupted_file_fails_the_order_and_the_next_order_is_printed(string fileName)
    {
        using var database = new TestDatabase();
        await using var app = new TestApp(database);
        var client = app.CreateClient();

        var badOrderId = await TestApp.CreateOrder(client, fileName, copies: 1);
        var goodOrderId = await TestApp.CreateOrder(client, "beach.jpg", copies: 1);

        var badOrder = await TestApp.WaitForStatus(client, badOrderId, OrderStatus.Failed);
        Assert.Contains(fileName, badOrder.FailureReason);
        Assert.False(badOrder.CanRetry);

        await TestApp.WaitForStatus(client, goodOrderId, OrderStatus.Ready);
    }

    [Theory]
    [InlineData("notes.pdf")]
    [InlineData("beach.jpg.exe")]
    [InlineData("beach")]
    public async Task File_that_is_not_an_image_is_rejected(string fileName)
    {
        using var database = new TestDatabase();
        await using var app = new TestApp(database);

        var response = await TestApp.SendOrder(app.CreateClient(), Guid.NewGuid(), fileName, copies: 1);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("is not a supported image", await response.Content.ReadAsStringAsync());

        using var db = database.CreateContext();
        Assert.Equal(0, await db.Orders.CountAsync());
    }

    [Theory]
    [InlineData("beach.png")]
    [InlineData("BEACH.JPG")]
    public async Task Other_image_names_are_accepted(string fileName)
    {
        using var database = new TestDatabase();
        await using var app = new TestApp(database);

        var response = await TestApp.SendOrder(app.CreateClient(), Guid.NewGuid(), fileName, copies: 1);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Same_request_sent_20_times_in_parallel_creates_one_order()
    {
        using var database = new TestDatabase();
        await using var app = new TestApp(database);
        var client = app.CreateClient();
        var requestId = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => TestApp.SendOrder(client, requestId, "beach.jpg", copies: 1)));

        Assert.All(responses, response => Assert.True(response.IsSuccessStatusCode));
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);

        var orders = await Task.WhenAll(responses.Select(TestApp.ReadOrder));
        Assert.Single(orders.Select(order => order.Id).Distinct());

        using var db = database.CreateContext();
        Assert.Equal(1, await db.Orders.CountAsync());
    }

    [Fact]
    public async Task After_a_restart_only_the_missing_copies_are_printed()
    {
        using var database = new TestDatabase();

        // The state after a crash: 3 copies were ordered and 1 was printed.
        var order = new Order
        {
            RequestId = Guid.NewGuid(),
            CustomerName = "Dana Levi",
            Status = OrderStatus.Printing,
            CreatedAt = DateTimeOffset.UtcNow,
            StartedAt = DateTimeOffset.UtcNow,
            Photos =
            [
                new OrderPhoto
                {
                    FileName = "beach.jpg",
                    Size = "10x15",
                    Copies = 3,
                    PrintedCopies = [new PrintedCopy { CopyNumber = 1, PrintedAt = DateTimeOffset.UtcNow }]
                }
            ]
        };
        using (var db = database.CreateContext())
        {
            await db.Database.MigrateAsync();
            db.Orders.Add(order);
            await db.SaveChangesAsync();
        }

        var printer = new FakePrinter();
        await using var app = new TestApp(database, printer);
        var client = app.CreateClient();

        // The printer is still waiting, so the order cannot finish before this check.
        var delayed = await TestApp.WaitForOrder(client, order.Id, o => o.Notice is not null);
        Assert.Equal(OrderResponse.DelayNotice, delayed.Notice);
        Assert.Equal(OrderStatus.Printing, delayed.Status);

        printer.Allow(copies: 2);

        var ready = await TestApp.WaitForStatus(client, order.Id, OrderStatus.Ready);
        Assert.Null(ready.Notice);
        Assert.Equal([2, 3], printer.Calls.ToArray());
        Assert.Equal([1, 2, 3], await database.GetSavedCopies());
    }

    [Fact]
    public async Task Temporary_fault_shows_the_notice_and_the_order_still_becomes_Ready()
    {
        using var database = new TestDatabase();
        var printer = new FakePrinter(failures: 1);
        await using var app = new TestApp(database, printer);
        var client = app.CreateClient();

        var orderId = await TestApp.CreateOrder(client, "beach.jpg", copies: 2);

        // The second attempt waits for the test, so the notice stays until we allow the printing.
        var delayed = await TestApp.WaitForOrder(client, orderId, o => o.Notice is not null);
        Assert.Equal(OrderResponse.DelayNotice, delayed.Notice);

        printer.Allow(copies: 2);

        var ready = await TestApp.WaitForStatus(client, orderId, OrderStatus.Ready);
        Assert.Null(ready.Notice);
        Assert.Equal([1, 2], await database.GetSavedCopies());
    }

    [Fact]
    public async Task Order_that_failed_after_3_attempts_can_be_retried()
    {
        using var database = new TestDatabase();
        var printer = new FakePrinter(failures: 3);
        await using var app = new TestApp(database, printer);
        var client = app.CreateClient();

        var orderId = await TestApp.CreateOrder(client, "beach.jpg", copies: 2);

        var failed = await TestApp.WaitForStatus(client, orderId, OrderStatus.Failed);
        Assert.True(failed.CanRetry);
        Assert.NotNull(failed.FailureReason);
        Assert.Equal(3, printer.Calls.Count);

        printer.Allow(copies: 2);
        var retry = await client.PostAsync($"/orders/{orderId}/retry", null);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);

        await TestApp.WaitForStatus(client, orderId, OrderStatus.Ready);
        Assert.Equal([1, 2], await database.GetSavedCopies());

        // An order that is Ready cannot be retried.
        var secondRetry = await client.PostAsync($"/orders/{orderId}/retry", null);
        Assert.Equal(HttpStatusCode.Conflict, secondRetry.StatusCode);
    }

    [Fact]
    public async Task Normal_stop_in_the_middle_of_an_order_is_not_a_failure()
    {
        using var database = new TestDatabase();
        int orderId;

        var firstPrinter = new FakePrinter();
        await using (var app = new TestApp(database, firstPrinter))
        {
            var client = app.CreateClient();
            orderId = await TestApp.CreateOrder(client, "beach.jpg", copies: 2);

            // Copy 1 is printed. The service stops while copy 2 is still in the printer.
            firstPrinter.Allow(copies: 1);
            await TestApp.WaitForOrder(client, orderId, _ => firstPrinter.Calls.Contains(2));
        }

        using (var db = database.CreateContext())
        {
            var order = await db.Orders.SingleAsync();
            Assert.Equal(OrderStatus.Printing, order.Status);
        }
        Assert.Equal([1], await database.GetSavedCopies());

        var secondPrinter = new FakePrinter();
        secondPrinter.Allow(copies: 1);
        await using var restartedApp = new TestApp(database, secondPrinter);

        await TestApp.WaitForStatus(restartedApp.CreateClient(), orderId, OrderStatus.Ready);
        Assert.Equal([2], secondPrinter.Calls.ToArray());
        Assert.Equal([1, 2], await database.GetSavedCopies());
    }
}
