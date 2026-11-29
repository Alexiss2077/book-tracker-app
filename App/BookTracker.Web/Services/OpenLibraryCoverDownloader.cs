using System.Net;
using System.Text.Json;
using BookTracker.Web.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BookTracker.Web.Services;

/// <summary>
/// Comando <c>dotnet run -- portadas-openlibrary</c>: para cada edición del catálogo busca en Open Library
/// (openlibrary.org, catálogo abierto del Internet Archive) una edición real del mismo título y autor que tenga portada,
/// descarga la imagen a <c>wwwroot/portadas/{isbn13}.jpg</c> y escribe <c>wwwroot/portadas/fuentes.json</c>
/// con el ISBN real elegido y la página de origen (atribución).
/// No modifica la base de datos: los ISBN reales y la ruta de la portada se llevan después a los scripts DML.
/// Las imágenes quedan dentro de la app, así que se ven sin internet (por ejemplo, en la VLAN de la expo)
/// y cumplen la CSP (img-src 'self').
/// </summary>
public static class OpenLibraryCoverDownloader
{
    // Prefijos ISBN-13 de editoriales de habla hispana (España, México, Argentina, Chile, Colombia...)
    private static readonly string[] SpanishPrefixes =
        ["97884", "978607", "978968", "978970", "978950", "978956", "978958", "978987", "978980", "9789974", "9789972"];

    private const int MinCoverBytes = 5_000; // menos que esto suele ser la imagen "sin portada"

    public sealed record CoverSource(long IdEdicion, string Titulo, string Autor, string Isbn13, string? Isbn10, string Archivo, string Fuente, string Pagina);

    public static async Task<int> RunAsync(IServiceProvider services, string webRootPath, TextWriter output, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
        var isbn = scope.ServiceProvider.GetRequiredService<IIsbnValidatorService>();

        var editions = await db.Edicion.AsNoTracking()
            .OrderBy(e => e.IdEdicion)
            .Select(e => new
            {
                e.IdEdicion,
                Titulo = e.IdLibroNavigation.TituloOriginal,
                Autor = e.IdLibroNavigation.LibroAutor
                    .OrderBy(la => la.OrdenCredito)
                    .Select(la => la.IdAutorNavigation.Nombre + " " + la.IdAutorNavigation.ApellidoPaterno)
                    .FirstOrDefault() ?? string.Empty
            })
            .ToListAsync(ct);

        var folder = Path.Combine(webRootPath, "portadas");
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.GetFiles(folder, "*.jpg"))
        {
            File.Delete(old); // se vuelven a descargar todas para no dejar portadas huérfanas
        }

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("BookTracker/1.0 (proyecto integrador escolar TecNM; catalogo de demostracion)");

        var results = new List<CoverSource>();
        var used = new HashSet<string>(StringComparer.Ordinal);
        output.WriteLine($"=== Portadas desde Open Library: {editions.Count} ediciones ===");

        foreach (var e in editions)
        {
            try
            {
                (string Isbn13, byte[] Bytes, string Fuente, string Pagina)? found = null;
                for (var intento = 1; ; intento++)
                {
                    try
                    {
                        found = await FindCoverAsync(http, isbn, e.Titulo, e.Autor, used, ct);
                        break;
                    }
                    catch (Exception ex) when (intento < 3 && ex is HttpRequestException or TaskCanceledException)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(5 * intento), ct); // la red o Open Library tardaron: se reintenta
                    }
                }

                if (found is null)
                {
                    output.WriteLine($"[SIN PORTADA] {e.IdEdicion,3} | {e.Titulo} | {e.Autor}");
                    continue;
                }

                var (isbn13, bytes, fuente, pagina) = found.Value;
                var file = Path.Combine(folder, $"{isbn13}.jpg");
                await File.WriteAllBytesAsync(file, bytes, ct);
                used.Add(isbn13);
                var isbn10 = ToIsbn10(isbn13);
                results.Add(new CoverSource(e.IdEdicion, e.Titulo, e.Autor, isbn13, isbn10, $"/portadas/{isbn13}.jpg", fuente, pagina));
                output.WriteLine($"[OK] {e.IdEdicion,3} | {e.Titulo} | {e.Autor} | ISBN-13 {isbn13} | ISBN-10 {isbn10 ?? "-"} | {bytes.Length / 1024} KB | {pagina}");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                output.WriteLine($"[ERROR] {e.IdEdicion,3} | {e.Titulo} | {ex.GetType().Name}: {ex.Message}");
            }
        }

        var json = JsonSerializer.Serialize(new
        {
            fuente = "Open Library (openlibrary.org) — portadas: covers.openlibrary.org",
            nota = "Portadas usadas solo para identificar cada edición en el catálogo de demostración.",
            portadas = results
        }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        await File.WriteAllTextAsync(Path.Combine(folder, "fuentes.json"), json, ct);

        output.WriteLine($"=== Descargadas {results.Count} de {editions.Count}. Detalle en wwwroot/portadas/fuentes.json ===");
        return results.Count;
    }

    // Títulos originales para buscar las obras que Open Library tiene registradas con su nombre original
    private static readonly Dictionary<string, string> OriginalTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["El nombre del viento"] = "The Name of the Wind",
        ["Un mago de Terramar"] = "A Wizard of Earthsea",
        ["El nombre de la rosa"] = "Il nome della rosa",
        ["Fundación"] = "Foundation",
        ["Un mundo feliz"] = "Brave New World",
        ["Crimen y castigo"] = "Crime and Punishment",
        ["Fahrenheit 451"] = "Fahrenheit 451",
        ["1984"] = "Nineteen Eighty-Four",
        ["Dune"] = "Dune"
    };

    // Ediciones revisadas a mano y descartadas: libros para estudiantes de inglés (graded readers),
    // cuyo registro en Open Library no lo indica en ningún campo.
    private static readonly HashSet<string> ExcludedIsbns = new(StringComparer.Ordinal) { "9781408294222", "9780582777316" };

    private sealed record EditionCandidate(string Isbn13, long CoverId, string EditionKey, bool Spanish);

    /// <summary>
    /// Busca la obra (por título en español y, si no aparece, por su título original), revisa sus ediciones y se queda
    /// con las que tienen portada, ISBN y el mismo título en español (así se evitan otros tomos, como "Segunda Fundación").
    /// Entre las mejores candidatas descarga la portada de mayor calidad.
    /// </summary>
    private static async Task<(string Isbn13, byte[] Bytes, string Fuente, string Pagina)?> FindCoverAsync(
        HttpClient http, IIsbnValidatorService isbn, string title, string author, HashSet<string> used, CancellationToken ct)
    {
        var titles = new List<string> { title };
        if (OriginalTitles.TryGetValue(title, out var original) && !titles.Contains(original))
        {
            titles.Add(original);
        }

        var wanted = Simplify(title);
        var surname = author.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? author;
        var seenWorks = new HashSet<string>(StringComparer.Ordinal);

        foreach (var searchTitle in titles)
        {
            var url = "https://openlibrary.org/search.json?title=" + Uri.EscapeDataString(searchTitle) +
                      "&author=" + Uri.EscapeDataString(surname) + "&fields=key,title&limit=3";
            using var doc = JsonDocument.Parse(await http.GetStringAsync(url, ct));
            foreach (var work in doc.RootElement.GetProperty("docs").EnumerateArray())
            {
                var workKey = work.GetProperty("key").GetString()!;
                if (!seenWorks.Add(workKey))
                {
                    continue;
                }

                using var eds = JsonDocument.Parse(await http.GetStringAsync($"https://openlibrary.org{workKey}/editions.json?limit=500", ct));
                var candidates = new List<EditionCandidate>();
                foreach (var ed in eds.RootElement.GetProperty("entries").EnumerateArray())
                {
                    var edTitle = ed.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty;
                    var simple = Simplify(edTitle);
                    if (simple != wanted && !(simple.StartsWith(wanted + " ", StringComparison.Ordinal) && !HasVolumeMark(simple[wanted.Length..])))
                    {
                        continue; // otro título u otro tomo
                    }

                    if (IsAdaptation(ed))
                    {
                        continue; // cómic, adaptación, edición ilustrada o infantil: no es la obra original
                    }

                    var coverId = ed.TryGetProperty("covers", out var covers) && covers.ValueKind == JsonValueKind.Array
                        ? covers.EnumerateArray().Select(c => c.GetInt64()).FirstOrDefault(c => c > 0)
                        : 0;
                    var edIsbn = ReadIsbns(ed, "isbn_13").Concat(ReadIsbns(ed, "isbn_10"))
                        .Select(x => ToIsbn13(isbn.Normalize(x)))
                        .FirstOrDefault(x => x is not null && isbn.IsValidIsbn13(x) && !used.Contains(x));
                    if (coverId == 0 || edIsbn is null || ExcludedIsbns.Contains(edIsbn))
                    {
                        continue;
                    }

                    var languages = ed.TryGetProperty("languages", out var langs) && langs.ValueKind == JsonValueKind.Array
                        ? langs.EnumerateArray().Select(l => l.TryGetProperty("key", out var lk) ? lk.GetString() : null).Where(l => l is not null).ToList()
                        : [];
                    var spanish = languages.Contains("/languages/spa") || IsSpanish(edIsbn);
                    var english = languages.Contains("/languages/eng") ||
                                  (languages.Count == 0 && (edIsbn.StartsWith("9780", StringComparison.Ordinal) || edIsbn.StartsWith("9781", StringComparison.Ordinal)));
                    if (!spanish && !english)
                    {
                        continue; // sin edición en español, solo se acepta inglés (no ruso, alemán, etc.)
                    }

                    candidates.Add(new EditionCandidate(edIsbn, coverId, ed.GetProperty("key").GetString()!, spanish));
                }

                // Ediciones en español primero; de ellas se prueban hasta 5 y gana la imagen más grande
                var best = (Candidate: (EditionCandidate?)null, Bytes: (byte[]?)null);
                foreach (var c in candidates.OrderByDescending(c => c.Spanish).Take(5))
                {
                    var bytes = await TryDownloadAsync(http, $"https://covers.openlibrary.org/b/id/{c.CoverId}-L.jpg?default=false", ct);
                    if (bytes is not null && (best.Bytes is null || bytes.Length > best.Bytes.Length) &&
                        (best.Candidate is null || c.Spanish || !best.Candidate.Spanish))
                    {
                        best = (c, bytes);
                    }
                }

                if (best.Candidate is { } chosen && best.Bytes is { } image)
                {
                    return (chosen.Isbn13, image, $"https://covers.openlibrary.org/b/id/{chosen.CoverId}-L.jpg",
                        $"https://openlibrary.org{chosen.EditionKey}");
                }
            }
        }

        return null;
    }

    /// <summary>Minúsculas, sin acentos ni signos: "Pedro Páramo" → "pedro paramo".</summary>
    private static string Simplify(string text)
    {
        var decomposed = text.Normalize(System.Text.NormalizationForm.FormD);
        var chars = decomposed.Where(ch => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        return string.Join(' ', new string(chars.ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Datos de la edición (subtítulo, editorial, colaboradores, notas...) que indican una adaptación.</summary>
    private static bool IsAdaptation(JsonElement edition)
    {
        var parts = new List<string>();
        foreach (var field in new[] { "subtitle", "by_statement", "edition_name", "physical_format", "publishers", "contributions", "series", "notes", "subjects" })
        {
            if (!edition.TryGetProperty(field, out var value))
            {
                continue;
            }

            switch (value.ValueKind)
            {
                case JsonValueKind.String:
                    parts.Add(value.GetString() ?? string.Empty);
                    break;
                case JsonValueKind.Array:
                    parts.AddRange(value.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString() ?? string.Empty));
                    break;
                case JsonValueKind.Object when value.TryGetProperty("value", out var inner) && inner.ValueKind == JsonValueKind.String:
                    parts.Add(inner.GetString() ?? string.Empty);
                    break;
            }
        }

        return System.Text.RegularExpressions.Regex.IsMatch(Simplify(string.Join(' ', parts)),
            @"\b(adapt\w*|ilustrad\w*|ilustracion\w*|illustrat\w*|comic\w*|manga|novela grafica|graphic novel|infantil\w*|juvenil|ninos|children\w*|readers|reader|pearson|longman|level \d|lectura facil|susaeta)\b");
    }

    /// <summary>Restos del título que indican otro tomo o una adaptación ("II", "tomo 2", "para niños"...).</summary>
    private static bool HasVolumeMark(string rest) =>
        System.Text.RegularExpressions.Regex.IsMatch(rest, @"\b(i{1,3}|iv|v|vi|[0-9]+|tomo|vol|volumen|parte|segunda|ninos|infantil|adaptacion|comic|graphic)\b");

    private static bool IsSpanish(string isbn13) => SpanishPrefixes.Any(p => isbn13.StartsWith(p, StringComparison.Ordinal));

    private static IEnumerable<string> ReadIsbns(JsonElement edition, string name) =>
        edition.TryGetProperty(name, out var arr) && arr.ValueKind == JsonValueKind.Array
            ? arr.EnumerateArray().Select(x => x.GetString() ?? string.Empty)
            : [];

    private static async Task<byte[]?> TryDownloadAsync(HttpClient http, string url, CancellationToken ct)
    {
        using var resp = await http.GetAsync(url, ct);
        if (resp.StatusCode != HttpStatusCode.OK)
        {
            return null;
        }

        var bytes = await resp.Content.ReadAsByteArrayAsync(ct);
        return bytes.Length >= MinCoverBytes ? bytes : null;
    }

    /// <summary>ISBN-10 → ISBN-13 (prefijo 978 y nuevo dígito verificador).</summary>
    private static string? ToIsbn13(string? normalized)
    {
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        if (normalized.Length == 13)
        {
            return normalized;
        }

        if (normalized.Length != 10)
        {
            return null;
        }

        var core = "978" + normalized[..9];
        var sum = core.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum();
        return core + ((10 - sum % 10) % 10);
    }

    /// <summary>ISBN-13 con prefijo 978 → ISBN-10 (los 979 no tienen equivalente).</summary>
    private static string? ToIsbn10(string isbn13)
    {
        if (!isbn13.StartsWith("978", StringComparison.Ordinal))
        {
            return null;
        }

        var core = isbn13[3..12];
        var sum = core.Select((c, i) => (c - '0') * (10 - i)).Sum();
        var check = (11 - sum % 11) % 11;
        return core + (check == 10 ? "X" : check.ToString());
    }
}
