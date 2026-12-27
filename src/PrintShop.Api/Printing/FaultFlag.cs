namespace PrintShop.Api.Printing;

// Remembers that the worker is failing right now. The worker changes it and the API reads it.
// It is in memory, because the database itself may be the problem.
public class FaultFlag
{
    // volatile: a change made by the worker's thread is seen at once by the API's threads.
    private volatile bool _isSet;

    public bool IsSet => _isSet;
    public void Set() => _isSet = true;
    public void Clear() => _isSet = false;
}
