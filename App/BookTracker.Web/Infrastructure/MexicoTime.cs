namespace BookTracker.Web.Infrastructure;

/// <summary>
/// Hora del centro de México (America/Mexico_City, UTC-6 sin horario de verano desde 2022).
/// La base de datos guarda todas las fechas con hora en UTC; la interfaz las muestra y las captura en hora local.
/// </summary>
public static class MexicoTime
{
    public static readonly TimeZoneInfo Zone = Resolve();

    private static TimeZoneInfo Resolve()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time (Mexico)");
        }
    }

    /// <summary>UTC → hora local (Kind=Unspecified). SQL Server devuelve Kind=Unspecified: se interpreta como UTC.</summary>
    public static DateTime ToLocal(DateTime utcValue)
    {
        if (utcValue == DateTime.MinValue || utcValue == DateTime.MaxValue)
        {
            return utcValue;
        }

        var utc = utcValue.Kind switch
        {
            DateTimeKind.Utc => utcValue,
            DateTimeKind.Local => utcValue.ToUniversalTime(),
            _ => DateTime.SpecifyKind(utcValue, DateTimeKind.Utc)
        };
        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utc, Zone), DateTimeKind.Unspecified);
    }

    public static DateTime? ToLocal(DateTime? utcValue) => utcValue.HasValue ? ToLocal(utcValue.Value) : null;

    /// <summary>Hora local capturada en un formulario (Kind=Unspecified) → UTC (Kind=Utc).</summary>
    public static DateTime ToUtc(DateTime localValue)
    {
        if (localValue == DateTime.MinValue || localValue == DateTime.MaxValue)
        {
            return DateTime.SpecifyKind(localValue, DateTimeKind.Utc);
        }

        return localValue.Kind switch
        {
            DateTimeKind.Utc => localValue,
            DateTimeKind.Local => localValue.ToUniversalTime(),
            _ => LocalUnspecifiedToUtc(localValue)
        };
    }

    private static DateTime LocalUnspecifiedToUtc(DateTime localValue)
    {
        try
        {
            return TimeZoneInfo.ConvertTimeToUtc(localValue, Zone);
        }
        catch (ArgumentException)
        {
            // Hora inexistente por un antiguo cambio de horario de verano (anterior a 2022): se usa el desfase base
            return DateTime.SpecifyKind(localValue - Zone.BaseUtcOffset, DateTimeKind.Utc);
        }
    }

    /// <summary>Texto en hora local para las vistas, p. ej. <c>2026-11-28 11:23</c>.</summary>
    public static string Format(DateTime utcValue, string format = "yyyy-MM-dd HH:mm") => ToLocal(utcValue).ToString(format);

    public static string Format(DateTime? utcValue, string format = "yyyy-MM-dd HH:mm", string empty = "—") =>
        utcValue.HasValue ? Format(utcValue.Value, format) : empty;
}
