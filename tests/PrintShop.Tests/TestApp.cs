using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PrintShop.Api.Data;
using PrintShop.Api.Orders;
using PrintShop.Api.Printing;

namespace PrintShop.Tests;

// Runs the real service in memory, with a test database and short delays.
// Without a printer, it uses the service's own simulated printer.
public class TestApp(TestDatabase database, IPrinter? printer = null) : WebApplicationFactory<Program>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PrintShop", database.ConnectionString);
        builder.UseSetting("Printer:PrintDelay", "00:00:00.010");
        builder.UseSetting("Printer:PollingInterval", "00:00:00.050");
        builder.UseSetting("Printer:RetryDelay", "00:00:00.100");

        // The tests cause errors on purpose, so the log would only hide the test results.
        builder.ConfigureLogging(logging => logging.ClearProviders());

        if (printer is not null)
            builder.ConfigureTestServices(services => services.AddSingleton(printer));
    }

    public static Task<HttpResponseMessage> SendOrder(
        HttpClient client, Guid requestId, string fileName, int copies) =>
        client.PostAsJsonAsync("/orders", new
        {
            requestId,
            customerName = "Dana Levi",
            photos = new[] { new { fileName, size = "10x15", copies } }
        });

    // Sends a new order and returns its id.
    public static async Task<int> CreateOrder(HttpClient client, string fileName, int copies)
    {
        var response = await SendOrder(client, Guid.NewGuid(), fileName, copies);
        response.EnsureSuccessStatusCode();
        return (await ReadOrder(response)).Id;
    }

    public static async Task<OrderResponse> ReadOrder(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;

    public static Task<OrderResponse> WaitForStatus(HttpClient client, int orderId, OrderStatus status) =>
        WaitForOrder(client, orderId, order => order.Status == status);

    // Asks for the order again and again until the condition is true. Fails after 10 seconds.
    public static async Task<OrderResponse> WaitForOrder(
        HttpClient client, int orderId, Func<OrderResponse, bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (true)
        {
            var order = await ReadOrder(await client.GetAsync($"/orders/{orderId}"));

            if (condition(order))
                return order;

            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"Waited too long. The last answer was: {order}");

            await Task.Delay(20);
        }
    }
}
