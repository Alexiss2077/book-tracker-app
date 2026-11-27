namespace BookTracker.Web.Services;

/// <summary>
/// Mantiene el identificador de época activo para invalidar sesiones tras un cambio de motor Hot-Swap.
/// </summary>
public sealed class HotSwapEpochProvider
{
    private string _currentEpoch = Guid.NewGuid().ToString("N");

    public string CurrentEpoch => Volatile.Read(ref _currentEpoch);

    public string Rotate()
    {
        var next = Guid.NewGuid().ToString("N");
        Interlocked.Exchange(ref _currentEpoch, next);
        return next;
    }
}
