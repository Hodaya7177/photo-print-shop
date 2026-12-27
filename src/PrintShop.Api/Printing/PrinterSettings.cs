namespace PrintShop.Api.Printing;

// The values come from the "Printer" section in appsettings.json.
public class PrinterSettings
{
    // How long the simulated printer needs for one copy.
    public TimeSpan PrintDelay { get; set; }

    // How long the worker waits before it looks for orders again, when there is no work.
    public TimeSpan PollingInterval { get; set; }

    // How long the worker waits after an unexpected error, before it tries again.
    public TimeSpan RetryDelay { get; set; }
}
