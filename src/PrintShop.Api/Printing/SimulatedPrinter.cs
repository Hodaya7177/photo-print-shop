using Microsoft.Extensions.Options;
using PrintShop.Api.Data;

namespace PrintShop.Api.Printing;

// There is no real printer in this project, so printing a copy is only a delay.
public class SimulatedPrinter(IOptions<PrinterSettings> options) : IPrinter
{
    public Task PrintCopyAsync(OrderPhoto photo, int copyNumber, CancellationToken cancellationToken) =>
        Task.Delay(options.Value.PrintDelay, cancellationToken);
}
