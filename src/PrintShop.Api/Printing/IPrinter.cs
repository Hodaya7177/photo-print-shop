using PrintShop.Api.Data;

namespace PrintShop.Api.Printing;

public interface IPrinter
{
    // Prints one copy of one photo. Throws if the printer has a problem.
    Task PrintCopyAsync(OrderPhoto photo, int copyNumber, CancellationToken cancellationToken);
}
