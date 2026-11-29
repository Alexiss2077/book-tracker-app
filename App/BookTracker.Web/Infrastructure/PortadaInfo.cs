namespace BookTracker.Web.Infrastructure;

/// <summary>
/// Datos para dibujar la portada de una edición (<c>Views/Shared/_Portada.cshtml</c>).
/// <paramref name="Tamano"/>: "sm" (listas), "md" (tarjetas) o "lg" (ficha del libro).
/// </summary>
public sealed record PortadaInfo(string Titulo, string? Autor, string? UrlPortada, string Tamano = "md")
{
    // Pares de colores para la portada generada (cuando la edición no tiene imagen)
    private static readonly (string Uno, string Dos)[] Paletas =
    [
        ("#1e3a8a", "#3b82f6"), ("#7c2d12", "#ea580c"), ("#14532d", "#16a34a"), ("#581c87", "#a855f7"),
        ("#0f172a", "#475569"), ("#831843", "#db2777"), ("#134e4a", "#0d9488"), ("#713f12", "#ca8a04")
    ];

    /// <summary>Solo se usan imágenes servidas por la propia app (CSP img-src 'self'; funcionan sin internet).</summary>
    public string? UrlLocal(IWebHostEnvironment env)
    {
        if (string.IsNullOrWhiteSpace(UrlPortada) || !UrlPortada.StartsWith('/') || UrlPortada.StartsWith("//", StringComparison.Ordinal) || UrlPortada.Contains(".."))
        {
            return null;
        }

        var path = Path.Combine(env.WebRootPath, UrlPortada.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(path) ? UrlPortada : null;
    }

    /// <summary>Colores estables según el título: el mismo libro siempre tiene la misma portada generada.</summary>
    public (string Uno, string Dos) Colores()
    {
        var hash = 0;
        foreach (var ch in Titulo)
        {
            hash = unchecked(hash * 31 + ch);
        }

        return Paletas[(int)((uint)hash % (uint)Paletas.Length)];
    }
}
