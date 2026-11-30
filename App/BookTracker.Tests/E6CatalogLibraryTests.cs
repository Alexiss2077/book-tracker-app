using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookTracker.Tests;

public class E6CatalogLibraryTests
{
    private sealed class ActorHeaderAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public ActorHeaderAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder) : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Db-Actor-Id", out var rawId) ||
                !long.TryParse(rawId, out var actorId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, actorId.ToString()),
                new(ClaimTypes.Name, $"actor_{actorId}"),
                new("bt:session_hash", "e6-db-rbac-verify")
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "E6DbScheme"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "E6DbScheme")));
        }
    }

    private static WebApplicationFactory<Program> CreateDbAuthFactory(string engine) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["active_engine"] = engine,
                    ["Security:LoginRateLimitPerMinute"] = "200"
                });
            });

            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "E6DbScheme";
                    options.DefaultChallengeScheme = "E6DbScheme";
                    options.DefaultForbidScheme = "E6DbScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, ActorHeaderAuthHandler>("E6DbScheme", _ => { });
            });
        });

    private static HttpClient CreateAuthenticatedClient(WebApplicationFactory<Program> factory, long actorUserId = 1)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("X-Db-Actor-Id", actorUserId.ToString());
        return client;
    }

    private static string ExtractAntiForgeryToken(string html, string? formActionSubstring = null)
    {
        var searchArea = html;
        if (!string.IsNullOrEmpty(formActionSubstring))
        {
            var idx = html.IndexOf(formActionSubstring, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                searchArea = html[idx..];
            }
        }

        var match = Regex.Match(
            searchArea,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);
        Assert.True(match.Success, "No se encontró el token antiforgery __RequestVerificationToken en el HTML.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static string GenerateValidIsbn13(int seedOffset = 0)
    {
        var num = (Math.Abs(Environment.TickCount + seedOffset) % 89999) + 10000;
        var base12 = $"9789990{num:D5}";
        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            sum += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }
        var check = (10 - (sum % 10)) % 10;
        return base12 + check;
    }

    private static string CorruptIsbn13CheckDigit(string validIsbn13)
    {
        var last = validIsbn13[^1] - '0';
        var wrong = (last + 1) % 10;
        return validIsbn13[..12] + wrong;
    }

    [Fact]
    public void IsbnValidator_ValidatesMod10Isbn13_AndMod11Isbn10_Properly()
    {
        var validator = new IsbnValidatorService();

        var ok13 = validator.Validate("978-0-13-235088-4");
        Assert.True(ok13.IsValid);
        Assert.Equal("ISBN-13", ok13.Format);
        Assert.Equal("9780132350884", ok13.NormalizedIsbn);

        var bad13Check = validator.Validate("978-0-13-235088-5");
        Assert.False(bad13Check.IsValid);

        var bad13Prefix = validator.Validate("9770132350884");
        Assert.False(bad13Prefix.IsValid);

        var ok10 = validator.Validate("0-13-235088-2");
        Assert.True(ok10.IsValid);
        Assert.Equal("ISBN-10", ok10.Format);
        Assert.Equal("0132350882", ok10.NormalizedIsbn);

        var ok10X = validator.Validate("0-8044-2957-x");
        Assert.True(ok10X.IsValid);
        Assert.Equal("ISBN-10", ok10X.Format);
        Assert.Equal("080442957X", ok10X.NormalizedIsbn);

        var bad10 = validator.Validate("0132350883");
        Assert.False(bad10.IsValid);
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task CatalogRegistrationAndSearch_S02_ValidatesIsbn_PreventsDuplicates_WritesAudit_AndSearchesCatalog(string engine)
    {
        await using var factory = CreateDbAuthFactory(engine);
        var client = CreateAuthenticatedClient(factory, actorUserId: 1);

        var validIsbn13 = GenerateValidIsbn13(engine == HotSwapOptions.PostgresEngine ? 101 : 202);
        var invalidIsbn13 = CorruptIsbn13CheckDigit(validIsbn13);
        var uniqueTitle = $"Arquitectura E6 {Guid.NewGuid():N}"[..36];

        long idAutor, idGenero, idEditorial, idIdioma, idFormato, idTipoColab;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            idAutor = await db.Autor.Select(a => a.IdAutor).FirstAsync();
            idGenero = await db.Genero.Select(g => g.IdGenero).FirstAsync();
            idEditorial = await db.Editorial.Select(e => e.IdEditorial).FirstAsync();
            idIdioma = await db.Idioma.Select(i => i.IdIdioma).FirstAsync();
            idFormato = await db.FormatoLibro.Select(f => f.IdFormatoLibro).FirstAsync();
            idTipoColab = await db.TipoColaborador.Select(t => t.IdTipoColaborador).FirstAsync();
        }

        long? createdBookId = null;
        try
        {
            var getResp = await client.GetAsync("/Catalog/RegisterBook");
            Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);
            var token = ExtractAntiForgeryToken(await getResp.Content.ReadAsStringAsync());

            // 1. Verificar endpoint JSON live ValidateIsbn
            var jsonCheck = await client.GetStringAsync($"/Catalog/ValidateIsbn?isbn={validIsbn13}");
            Assert.Contains("\"valid\":true", jsonCheck);

            // 2. ISBN inválido -> 422 UnprocessableEntity
            var badPost = await client.PostAsync("/Catalog/RegisterBook", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["TituloOriginal"] = uniqueTitle,
                ["AnioPublicacionOriginal"] = "2024",
                ["IdAutor"] = idAutor.ToString(),
                ["IdTipoColaborador"] = idTipoColab.ToString(),
                ["IdGenero"] = idGenero.ToString(),
                ["IdEditorial"] = idEditorial.ToString(),
                ["IdIdioma"] = idIdioma.ToString(),
                ["IdFormatoLibro"] = idFormato.ToString(),
                ["Isbn13"] = invalidIsbn13,
                ["AnioEdicion"] = "2024",
                ["NumeroPaginas"] = "320"
            }));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, badPost.StatusCode);
            var badHtml = WebUtility.HtmlDecode(await badPost.Content.ReadAsStringAsync());
            Assert.Contains("dígito verificador", badHtml);

            // 3. ISBN válido -> 302 hacia /Catalog/Details/{id}
            token = ExtractAntiForgeryToken(badHtml);
            var goodPost = await client.PostAsync("/Catalog/RegisterBook", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["TituloOriginal"] = uniqueTitle,
                ["AnioPublicacionOriginal"] = "2024",
                ["IdAutor"] = idAutor.ToString(),
                ["IdTipoColaborador"] = idTipoColab.ToString(),
                ["IdGenero"] = idGenero.ToString(),
                ["IdEditorial"] = idEditorial.ToString(),
                ["IdIdioma"] = idIdioma.ToString(),
                ["IdFormatoLibro"] = idFormato.ToString(),
                ["Isbn13"] = validIsbn13,
                ["Isbn10"] = "0132350882",
                ["AnioEdicion"] = "2024",
                ["NumeroPaginas"] = "320"
            }));
            Assert.Equal(HttpStatusCode.Redirect, goodPost.StatusCode);
            var location = goodPost.Headers.Location?.ToString() ?? string.Empty;
            Assert.Contains("/Catalog/Details/", location);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var ed = await db.Edicion.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.Isbn13 == validIsbn13);
                Assert.NotNull(ed);
                createdBookId = ed!.IdLibro;

                var audit = await db.AuditoriaTransaccion
                    .FirstOrDefaultAsync(a => a.NombreTabla == "libro" && a.IdRegistroAfectado == createdBookId.Value);
                Assert.NotNull(audit);
                Assert.Equal("INSERT", audit!.TipoOperacion);
            }

            // 4. Búsqueda multicriterio encuentra el libro
            var searchHtml = WebUtility.HtmlDecode(await client.GetStringAsync($"/Catalog?Q={Uri.EscapeDataString(uniqueTitle)}&IdGenero={idGenero}"));
            Assert.Contains(uniqueTitle, searchHtml);
            Assert.Contains(validIsbn13, searchHtml);

            // 5. Duplicado de ISBN-13 -> 409 Conflict
            var dupPageHtml = await client.GetStringAsync("/Catalog/RegisterBook");
            var dupToken = ExtractAntiForgeryToken(dupPageHtml);
            var dupPost = await client.PostAsync("/Catalog/RegisterBook", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = dupToken,
                ["TituloOriginal"] = uniqueTitle + " Dup",
                ["AnioPublicacionOriginal"] = "2024",
                ["IdAutor"] = idAutor.ToString(),
                ["IdTipoColaborador"] = idTipoColab.ToString(),
                ["IdGenero"] = idGenero.ToString(),
                ["IdEditorial"] = idEditorial.ToString(),
                ["IdIdioma"] = idIdioma.ToString(),
                ["IdFormatoLibro"] = idFormato.ToString(),
                ["Isbn13"] = validIsbn13,
                ["AnioEdicion"] = "2025",
                ["NumeroPaginas"] = "250"
            }));
            Assert.Equal(HttpStatusCode.Conflict, dupPost.StatusCode);
            var dupRespHtml = WebUtility.HtmlDecode(await dupPost.Content.ReadAsStringAsync());
            Assert.Contains($"/Catalog/Details/{createdBookId}", dupRespHtml);
        }
        finally
        {
            if (createdBookId.HasValue)
            {
                await CleanupCatalogBookAsync(factory.Services, createdBookId.Value);
            }
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task PersonalLibrary_AndS03Acquisitions_PersistPhysicalDigitalSha256_AndShelvesCollectionsTags(string engine)
    {
        await using var factory = CreateDbAuthFactory(engine);
        var client = CreateAuthenticatedClient(factory, actorUserId: 1);

        var bookA = await CreateTempBookWithEditionAsync(factory.Services, GenerateValidIsbn13(301), $"LibEstante_{Guid.NewGuid():N}"[..24]);
        var bookB = await CreateTempBookWithEditionAsync(factory.Services, GenerateValidIsbn13(402), $"LibDigital_{Guid.NewGuid():N}"[..24]);
        var bookC = await CreateTempBookWithEditionAsync(factory.Services, GenerateValidIsbn13(503), $"LibFisico_{Guid.NewGuid():N}"[..24]);

        long? estanteId = null, coleccionId = null, etiquetaId = null;
        long? ubicacionId = null, archivoDigitalId = null;
        string? physicalDigitalFilePath = null;

        try
        {
            var libHtml = await client.GetStringAsync("/Library");
            var token = ExtractAntiForgeryToken(libHtml);

            // 1. QuickAdd + UpdateStatus + Estante + Coleccion + Etiqueta + Wishlist en bookA
            var quickResp = await client.PostAsync("/Library/QuickAdd", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["idEdicion"] = bookA.IdEdicion.ToString(),
                ["esFavorito"] = "true"
            }));
            Assert.Equal(HttpStatusCode.Redirect, quickResp.StatusCode);

            long idEjA, estadoLeyendoId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                idEjA = await db.EjemplarUsuario
                    .Where(e => e.IdUsuario == 1 && e.IdEdicion == bookA.IdEdicion)
                    .Select(e => e.IdEjemplarUsuario)
                    .FirstAsync();
                estadoLeyendoId = await db.EstadoLectura
                    .Where(e => e.CodigoEstado == "LEYENDO")
                    .Select(e => e.IdEstadoLectura)
                    .FirstAsync();
            }

            libHtml = await client.GetStringAsync("/Library");
            token = ExtractAntiForgeryToken(libHtml);
            var estanteName = $"EstanteE6_{Guid.NewGuid():N}"[..20];
            var colName = $"ColE6_{Guid.NewGuid():N}"[..20];
            var tagName = $"TagE6_{Guid.NewGuid():N}"[..18];

            await client.PostAsync("/Library/UpdateStatus", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["idEjemplar"] = idEjA.ToString(),
                ["idEstadoLectura"] = estadoLeyendoId.ToString(),
                ["esFavorito"] = "true"
            }));

            await client.PostAsync("/Library/CreateEstante", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["nombreEstante"] = estanteName,
                ["esPublico"] = "true"
            }));

            await client.PostAsync("/Library/CreateColeccion", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["nombreColeccion"] = colName,
                ["esPublica"] = "false"
            }));

            await client.PostAsync("/Library/CreateEtiqueta", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["nombreEtiqueta"] = tagName,
                ["colorHex"] = "#1E88E5"
            }));

            await client.PostAsync("/Library/AddWishlist", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["idLibro"] = bookC.IdLibro.ToString(),
                ["prioridad"] = "2",
                ["notaDeseo"] = "Edición de prueba E6"
            }));

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                estanteId = await db.Estante.Where(e => e.IdUsuario == 1 && e.NombreEstante == estanteName).Select(e => e.IdEstante).FirstAsync();
                coleccionId = await db.Coleccion.Where(c => c.IdUsuario == 1 && c.NombreColeccion == colName).Select(c => c.IdColeccion).FirstAsync();
                etiquetaId = await db.Etiqueta.Where(t => t.IdUsuario == 1 && t.NombreEtiqueta == tagName).Select(t => t.IdEtiqueta).FirstAsync();
            }

            await client.PostAsync("/Library/AssignEstante", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["idEjemplar"] = idEjA.ToString(),
                ["idEstante"] = estanteId.Value.ToString()
            }));
            await client.PostAsync("/Library/AssignColeccion", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["idEjemplar"] = idEjA.ToString(),
                ["idColeccion"] = coleccionId.Value.ToString()
            }));
            await client.PostAsync("/Library/AssignEtiqueta", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["idEjemplar"] = idEjA.ToString(),
                ["idEtiqueta"] = etiquetaId.Value.ToString()
            }));

            var afterAssignHtml = WebUtility.HtmlDecode(await client.GetStringAsync("/Library"));
            Assert.Contains(estanteName, afterAssignHtml);
            Assert.Contains(colName, afterAssignHtml);
            Assert.Contains(tagName, afterAssignHtml);

            // 2. S03 Adquisición DIGITAL con cálculo/verificación SHA-256 + descarga
            var acquireGetHtml = await client.GetStringAsync($"/Library/Acquire/{bookB.IdEdicion}");
            var acqToken = ExtractAntiForgeryToken(acquireGetHtml);

            long idFuente, idEstadoPorLeer;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                idFuente = await db.FuenteAdquisicion.Select(f => f.IdFuenteAdquisicion).FirstAsync();
                idEstadoPorLeer = await db.EstadoLectura.Where(e => e.CodigoEstado == "POR_LEER").Select(e => e.IdEstadoLectura).FirstAsync();
            }

            var sampleBytes = Encoding.UTF8.GetBytes($"EPUB-TEST-E6-{engine}-{Guid.NewGuid():N}");
            var expectedSha256 = Convert.ToHexStringLower(SHA256.HashData(sampleBytes));

            using var digitalForm = new MultipartFormDataContent
            {
                { new StringContent(acqToken), "__RequestVerificationToken" },
                { new StringContent(bookB.IdEdicion.ToString()), "IdEdicion" },
                { new StringContent(idFuente.ToString()), "IdFuenteAdquisicion" },
                { new StringContent(idEstadoPorLeer.ToString()), "IdEstadoLectura" },
                { new StringContent("DIGITAL"), "Modalidad" },
                { new StringContent("COMPRA"), "TipoAdquisicion" },
                { new StringContent(DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd")), "FechaAdquisicion" },
                { new StringContent("149.50"), "PrecioPagado" },
                { new StringContent("MXN"), "Moneda" },
                { new StringContent("EPUB"), "FormatoArchivo" }
            };
            var fileContent = new ByteArrayContent(sampleBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/epub+zip");
            digitalForm.Add(fileContent, "ArchivoDigital", "prueba_e6.epub");

            var acqDigitalResp = await client.PostAsync("/Library/Acquire", digitalForm);
            Assert.Equal(HttpStatusCode.Redirect, acqDigitalResp.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var archivo = await db.ArchivoDigital
                    .FirstOrDefaultAsync(a => a.IdEjemplarUsuarioNavigation.IdUsuario == 1 &&
                                              a.IdEjemplarUsuarioNavigation.IdEdicion == bookB.IdEdicion);
                Assert.NotNull(archivo);
                Assert.Equal(expectedSha256, archivo!.HashSha256);
                Assert.Equal(sampleBytes.LongLength, archivo.TamanoBytes);
                archivoDigitalId = archivo.IdArchivoDigital;
                physicalDigitalFilePath = archivo.RutaAlmacenamiento;
            }

            var downloadResp = await client.GetAsync($"/Library/DownloadDigital/{archivoDigitalId!.Value}");
            Assert.Equal(HttpStatusCode.OK, downloadResp.StatusCode);
            Assert.Equal("true", downloadResp.Headers.GetValues("X-Integrity-Verified").Single());
            Assert.Equal(expectedSha256, downloadResp.Headers.GetValues("X-Content-SHA256").Single());
            var downloadedBytes = await downloadResp.Content.ReadAsByteArrayAsync();
            Assert.Equal(sampleBytes, downloadedBytes);

            // 3. S03 Adquisición FISICO con nueva UbicacionFisica + CopiaFisica
            acquireGetHtml = await client.GetStringAsync($"/Library/Acquire/{bookC.IdEdicion}");
            acqToken = ExtractAntiForgeryToken(acquireGetHtml);
            var ubiName = $"EstanteSala_{Guid.NewGuid():N}"[..22];

            // Se envía a la misma ruta que usa el navegador: el action del formulario (Acquire/{idEdicion})
            var acqFormAction = WebUtility.HtmlDecode(Regex.Match(acquireGetHtml, "<form[^>]*action=\"(/Library/Acquire[^\"]*)\"").Groups[1].Value);
            Assert.Equal($"/Library/Acquire/{bookC.IdEdicion}", acqFormAction);
            var acqFisicoResp = await client.PostAsync(acqFormAction, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = acqToken,
                ["IdEdicion"] = bookC.IdEdicion.ToString(),
                ["IdFuenteAdquisicion"] = idFuente.ToString(),
                ["IdEstadoLectura"] = idEstadoPorLeer.ToString(),
                ["Modalidad"] = "FISICO",
                ["TipoAdquisicion"] = "COMPRA",
                ["FechaAdquisicion"] = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd"),
                ["PrecioPagado"] = "380.00",
                ["Moneda"] = "MXN",
                ["EstadoConservacion"] = "EXCELENTE",
                ["EstaFirmado"] = "true",
                ["NuevaUbicacionNombre"] = ubiName,
                ["ReferenciaEspacio"] = "Balda superior"
            }));
            Assert.Equal(HttpStatusCode.Redirect, acqFisicoResp.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var ubi = await db.UbicacionFisica.FirstOrDefaultAsync(u => u.IdUsuario == 1 && u.NombreUbicacion == ubiName);
                Assert.NotNull(ubi);
                ubicacionId = ubi!.IdUbicacionFisica;

                var copia = await db.CopiaFisica.FirstOrDefaultAsync(c =>
                    c.IdUbicacionFisica == ubicacionId &&
                    c.IdEjemplarUsuarioNavigation.IdEdicion == bookC.IdEdicion);
                Assert.NotNull(copia);
                Assert.True(copia!.EstaFirmado);
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(physicalDigitalFilePath) && File.Exists(physicalDigitalFilePath))
            {
                File.Delete(physicalDigitalFilePath);
            }

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

            var targetEditions = new[] { bookA.IdEdicion, bookB.IdEdicion, bookC.IdEdicion };
            var ejIds = await db.EjemplarUsuario.IgnoreQueryFilters()
                .Where(e => e.IdUsuario == 1 && targetEditions.Contains(e.IdEdicion))
                .Select(e => e.IdEjemplarUsuario)
                .ToListAsync();

            if (ejIds.Count > 0)
            {
                var copyIds = await db.CopiaFisica.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).Select(x => x.IdCopiaFisica).ToListAsync();
                var archIds = await db.ArchivoDigital.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).Select(x => x.IdArchivoDigital).ToListAsync();
                var adqIds = await db.Adquisicion.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).Select(x => x.IdAdquisicion).ToListAsync();

                await db.EstanteEjemplar.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).ExecuteDeleteAsync();
                await db.ColeccionEjemplar.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).ExecuteDeleteAsync();
                await db.EtiquetaEjemplar.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).ExecuteDeleteAsync();
                await db.CopiaFisica.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).ExecuteDeleteAsync();
                await db.ArchivoDigital.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).ExecuteDeleteAsync();
                await db.Adquisicion.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).ExecuteDeleteAsync();
                await db.EjemplarUsuario.IgnoreQueryFilters().Where(x => ejIds.Contains(x.IdEjemplarUsuario)).ExecuteDeleteAsync();

                await DeleteAuditEntriesAsync(db, "copia_fisica", copyIds);
                await DeleteAuditEntriesAsync(db, "archivo_digital", archIds);
                await DeleteAuditEntriesAsync(db, "adquisicion", adqIds);
                await DeleteAuditEntriesAsync(db, "ejemplar_usuario", ejIds);
            }

            var wishIds = await db.WishlistItem.IgnoreQueryFilters()
                .Where(w => w.IdUsuario == 1 && w.IdLibro == bookC.IdLibro)
                .Select(w => w.IdWishlistItem)
                .ToListAsync();
            await db.WishlistItem.IgnoreQueryFilters().Where(w => w.IdUsuario == 1 && w.IdLibro == bookC.IdLibro).ExecuteDeleteAsync();
            await DeleteAuditEntriesAsync(db, "wishlist_item", wishIds);

            if (estanteId.HasValue)
            {
                await db.Estante.IgnoreQueryFilters().Where(e => e.IdEstante == estanteId.Value).ExecuteDeleteAsync();
                await DeleteAuditEntriesAsync(db, "estante", [estanteId.Value]);
            }
            if (coleccionId.HasValue)
            {
                await db.Coleccion.IgnoreQueryFilters().Where(c => c.IdColeccion == coleccionId.Value).ExecuteDeleteAsync();
                await DeleteAuditEntriesAsync(db, "coleccion", [coleccionId.Value]);
            }
            if (etiquetaId.HasValue)
            {
                await db.Etiqueta.IgnoreQueryFilters().Where(t => t.IdEtiqueta == etiquetaId.Value).ExecuteDeleteAsync();
                await DeleteAuditEntriesAsync(db, "etiqueta", [etiquetaId.Value]);
            }
            if (ubicacionId.HasValue)
            {
                await db.UbicacionFisica.IgnoreQueryFilters().Where(u => u.IdUbicacionFisica == ubicacionId.Value).ExecuteDeleteAsync();
                await DeleteAuditEntriesAsync(db, "ubicacion_fisica", [ubicacionId.Value]);
            }

            await CleanupCatalogBookAsync(factory.Services, bookA.IdLibro);
            await CleanupCatalogBookAsync(factory.Services, bookB.IdLibro);
            await CleanupCatalogBookAsync(factory.Services, bookC.IdLibro);
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task LibraryCsvImport_A9_LogsErrorsAndSuccesses_AndRetriesFailedRow(string engine)
    {
        await using var factory = CreateDbAuthFactory(engine);
        var client = CreateAuthenticatedClient(factory, actorUserId: 1);

        var isbn1 = GenerateValidIsbn13(701);
        var isbn2 = GenerateValidIsbn13(802);
        var temp1 = await CreateTempBookWithEditionAsync(factory.Services, isbn1, $"Csv1_{Guid.NewGuid():N}"[..20]);
        var temp2 = await CreateTempBookWithEditionAsync(factory.Services, isbn2, $"Csv2_{Guid.NewGuid():N}"[..20]);
        var badIsbn = CorruptIsbn13CheckDigit(isbn2);

        long? importId = null;
        try
        {
            var getImportHtml = await client.GetStringAsync("/Library/Import");
            var token = ExtractAntiForgeryToken(getImportHtml);

            var csvText = $"ISBN13,Titulo,Estado\n{isbn1},Libro CSV 1,LEYENDO\n{badIsbn},Libro CSV Err,POR_LEER\n";
            var csvBytes = Encoding.UTF8.GetBytes(csvText);

            using var form = new MultipartFormDataContent
            {
                { new StringContent(token), "__RequestVerificationToken" },
                { new StringContent("Goodreads E6"), "OrigenPlataforma" }
            };
            var csvContent = new ByteArrayContent(csvBytes);
            csvContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
            form.Add(csvContent, "ArchivoCsv", $"import_{Guid.NewGuid():N}.csv");

            var importPost = await client.PostAsync("/Library/Import", form);
            Assert.Equal(HttpStatusCode.Redirect, importPost.StatusCode);

            long errorDetailId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var imp = await db.ImportacionBiblioteca
                    .Include(i => i.DetalleImportacion)
                    .Where(i => i.IdUsuario == 1 && i.OrigenPlataforma == "Goodreads E6")
                    .OrderByDescending(i => i.IdImportacionBiblioteca)
                    .FirstOrDefaultAsync();
                Assert.NotNull(imp);
                importId = imp!.IdImportacionBiblioteca;
                Assert.Equal(2, imp.TotalFilas);
                Assert.Equal(1, imp.FilasExitosas);
                Assert.Equal("COMPLETADA_CON_ERRORES", imp.EstadoImportacion);

                var row1 = imp.DetalleImportacion.Single(d => d.NumeroFila == 1);
                var row2 = imp.DetalleImportacion.Single(d => d.NumeroFila == 2);
                Assert.Equal("EXITOSA", row1.ResultadoFila);
                Assert.Equal("ERROR", row2.ResultadoFila);
                errorDetailId = row2.IdDetalleImportacion;
            }

            // Reintentar la fila errónea con el ISBN-13 válido de temp2
            var importPageAfter = await client.GetStringAsync("/Library/Import");
            var retryToken = ExtractAntiForgeryToken(importPageAfter, "RetryImportRow");
            var retryPost = await client.PostAsync("/Library/RetryImportRow", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = retryToken,
                ["idDetalleImportacion"] = errorDetailId.ToString(),
                ["correctedIsbn13"] = isbn2
            }));
            Assert.Equal(HttpStatusCode.Redirect, retryPost.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var imp = await db.ImportacionBiblioteca
                    .Include(i => i.DetalleImportacion)
                    .FirstAsync(i => i.IdImportacionBiblioteca == importId!.Value);
                Assert.Equal(2, imp.FilasExitosas);
                Assert.Equal("COMPLETADA", imp.EstadoImportacion);
                Assert.All(imp.DetalleImportacion, d => Assert.Equal("EXITOSA", d.ResultadoFila));
            }
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

            if (importId.HasValue)
            {
                var detIds = await db.DetalleImportacion.IgnoreQueryFilters()
                    .Where(d => d.IdImportacionBiblioteca == importId.Value)
                    .Select(d => d.IdDetalleImportacion)
                    .ToListAsync();
                await db.DetalleImportacion.IgnoreQueryFilters().Where(d => d.IdImportacionBiblioteca == importId.Value).ExecuteDeleteAsync();
                await db.ImportacionBiblioteca.IgnoreQueryFilters().Where(i => i.IdImportacionBiblioteca == importId.Value).ExecuteDeleteAsync();
                await DeleteAuditEntriesAsync(db, "detalle_importacion", detIds);
                await DeleteAuditEntriesAsync(db, "importacion_biblioteca", [importId.Value]);
            }

            var targetEditions = new[] { temp1.IdEdicion, temp2.IdEdicion };
            var ejIds = await db.EjemplarUsuario.IgnoreQueryFilters()
                .Where(e => e.IdUsuario == 1 && targetEditions.Contains(e.IdEdicion))
                .Select(e => e.IdEjemplarUsuario)
                .ToListAsync();
            if (ejIds.Count > 0)
            {
                await db.EjemplarUsuario.IgnoreQueryFilters().Where(e => ejIds.Contains(e.IdEjemplarUsuario)).ExecuteDeleteAsync();
                await DeleteAuditEntriesAsync(db, "ejemplar_usuario", ejIds);
            }

            await CleanupCatalogBookAsync(factory.Services, temp1.IdLibro);
            await CleanupCatalogBookAsync(factory.Services, temp2.IdLibro);
        }
    }

    private static async Task<(long IdLibro, long IdEdicion)> CreateTempBookWithEditionAsync(
        IServiceProvider services,
        string validIsbn13,
        string title)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
        var idEditorial = await db.Editorial.Select(e => e.IdEditorial).FirstAsync();
        var idIdioma = await db.Idioma.Select(i => i.IdIdioma).FirstAsync();
        var idFormato = await db.FormatoLibro.Select(f => f.IdFormatoLibro).FirstAsync();

        var libro = new Libro
        {
            TituloOriginal = title,
            AnioPublicacionOriginal = 2024,
            Descripcion = "Temporal E6"
        };
        db.Libro.Add(libro);
        await db.SaveChangesAsync();

        var ed = new Edicion
        {
            IdLibro = libro.IdLibro,
            IdEditorial = idEditorial,
            IdIdioma = idIdioma,
            IdFormatoLibro = idFormato,
            Isbn13 = validIsbn13,
            AnioEdicion = 2024,
            NumeroPaginas = 200,
            Descripcion = "Edición temporal E6"
        };
        db.Edicion.Add(ed);
        await db.SaveChangesAsync();

        return (libro.IdLibro, ed.IdEdicion);
    }

    private static async Task CleanupCatalogBookAsync(IServiceProvider services, long idLibro)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

        var edIds = await db.Edicion.IgnoreQueryFilters().Where(e => e.IdLibro == idLibro).Select(e => e.IdEdicion).ToListAsync();
        var laIds = await db.LibroAutor.IgnoreQueryFilters().Where(la => la.IdLibro == idLibro).Select(la => la.IdLibroAutor).ToListAsync();
        var lgIds = await db.LibroGenero.IgnoreQueryFilters().Where(lg => lg.IdLibro == idLibro).Select(lg => lg.IdLibroGenero).ToListAsync();
        var lsIds = await db.LibroSerie.IgnoreQueryFilters().Where(ls => ls.IdLibro == idLibro).Select(ls => ls.IdLibroSerie).ToListAsync();

        await DeleteAuditEntriesAsync(db, "libro", [idLibro]);
        await DeleteAuditEntriesAsync(db, "edicion", edIds);
        await DeleteAuditEntriesAsync(db, "libro_autor", laIds);
        await DeleteAuditEntriesAsync(db, "libro_genero", lgIds);
        await DeleteAuditEntriesAsync(db, "libro_serie", lsIds);

        await db.Edicion.IgnoreQueryFilters().Where(e => e.IdLibro == idLibro).ExecuteDeleteAsync();
        await db.LibroGenero.IgnoreQueryFilters().Where(lg => lg.IdLibro == idLibro).ExecuteDeleteAsync();
        await db.LibroAutor.IgnoreQueryFilters().Where(la => la.IdLibro == idLibro).ExecuteDeleteAsync();
        await db.LibroSerie.IgnoreQueryFilters().Where(ls => ls.IdLibro == idLibro).ExecuteDeleteAsync();
        await db.Libro.IgnoreQueryFilters().Where(l => l.IdLibro == idLibro).ExecuteDeleteAsync();
    }

    private static async Task DeleteAuditEntriesAsync(BookTrackerContext db, string tabla, IReadOnlyCollection<long> recordIds)
    {
        if (recordIds.Count == 0) return;

        var audIds = await db.AuditoriaTransaccion.IgnoreQueryFilters()
            .Where(a => a.NombreTabla == tabla && recordIds.Contains(a.IdRegistroAfectado))
            .Select(a => a.IdAuditoriaTransaccion)
            .ToListAsync();

        if (audIds.Count == 0) return;

        await db.AuditoriaDetalleCambio.IgnoreQueryFilters()
            .Where(d => audIds.Contains(d.IdAuditoriaTransaccion))
            .ExecuteDeleteAsync();
        await db.AuditoriaTransaccion.IgnoreQueryFilters()
            .Where(a => audIds.Contains(a.IdAuditoriaTransaccion))
            .ExecuteDeleteAsync();
    }
}
