using System.Collections.Concurrent;
using PrintShop.Api.Data;
using PrintShop.Api.Printing;

namespace PrintShop.Tests;

// A printer that the test controls: it can fail, and it prints only when the test allows it.
public class FakePrinter(int failures = 0) : IPrinter
{
    private readonly SemaphoreSlim _allowedCopies = new(0);
    private int _failuresLeft = failures;

    // The copy numbers that the worker asked to print, including attempts that failed.
    public ConcurrentQueue<int> Calls { get; } = new();

    // Until the test calls this, the printer waits.
    public void Allow(int copies) => _allowedCopies.Release(copies);

    public async Task PrintCopyAsync(OrderPhoto photo, int copyNumber, CancellationToken cancellationToken)
    {
        Calls.Enqueue(copyNumber);

        if (_failuresLeft > 0)
        {
            _failuresLeft--;
            throw new InvalidOperationException("Simulated printer fault.");
        }

        await _allowedCopies.WaitAsync(cancellationToken);
    }
}
