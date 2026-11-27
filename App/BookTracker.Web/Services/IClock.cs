namespace BookTracker.Web.Services;

/// <summary>
/// Abstracción de reloj en tiempo universal coordinado (UTC).
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

/// <summary>
/// Implementación estándar del reloj UTC truncada a segundos para paridad entre PostgreSQL y SQL Server.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow
    {
        get
        {
            var now = DateTime.UtcNow;
            return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Utc);
        }
    }
}
