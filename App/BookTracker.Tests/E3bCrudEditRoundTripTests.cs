using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Infrastructure;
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

/// <summary>
/// Guardado real (POST) de los formularios CRUD del panel /Admin en ambos motores:
/// - entidades con llaves foráneas (sus navegaciones no deben invalidar el ModelState);
/// - entidades con fechas capturadas en el formulario (PostgreSQL exige DateTime UTC en timestamptz).
/// Cada caso cambia la descripción, comprueba que se guardó y la restaura.
/// </summary>
public class E3bCrudEditRoundTripTests
{
    internal sealed class AdminTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public AdminTestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder) : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Admin", out var val) || val != "1")
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, "1"),
                new(ClaimTypes.Name, "cesar_deluna"),
                new(ClaimTypes.Role, "ADMIN_SISTEMA")
            };
            claims.AddRange(AdminCatalogRegistry.AllPermissionCodes.Select(p => new Claim("permiso", p)));

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAdminScheme"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "TestAdminScheme")));
        }
    }

    /// <summary>Lee los campos de un formulario generado por las vistas Razor (input, select, textarea).</summary>
    internal static List<KeyValuePair<string, string>> ParseForm(string html, string actionFragment = "/Edit/")
    {
        // El layout también trae el formulario de "Salir": se toma el que envía a la acción indicada
        var form = Regex.Match(html, $@"<form[^>]*action=""[^""]*{Regex.Escape(actionFragment)}[^""]*""[^>]*>(.*?)</form>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        Assert.True(form.Success, $"No se encontró el formulario que envía a {actionFragment}.");
        var body = form.Groups[1].Value;
        var fields = new List<KeyValuePair<string, string>>();

        string? Attr(string tag, string name)
        {
            var m = Regex.Match(tag, $@"\b{name}=""([^""]*)""", RegexOptions.IgnoreCase);
            return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value) : null;
        }

        foreach (Match m in Regex.Matches(body, @"<input\b[^>]*>", RegexOptions.IgnoreCase))
        {
            var tag = m.Value;
            var name = Attr(tag, "name");
            if (name is null) continue;
            var type = (Attr(tag, "type") ?? "text").ToLowerInvariant();
            if (type is "submit" or "button") continue;
            if (type is "checkbox" or "radio")
            {
                if (Regex.IsMatch(tag, @"\bchecked\b", RegexOptions.IgnoreCase)) fields.Add(new(name, Attr(tag, "value") ?? "on"));
                continue;
            }
            fields.Add(new(name, Attr(tag, "value") ?? string.Empty));
        }

        foreach (Match m in Regex.Matches(body, @"<select\b([^>]*)>(.*?)</select>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var name = Attr(m.Groups[1].Value, "name");
            if (name is null) continue;
            var selected = Regex.Match(m.Groups[2].Value, @"<option\b[^>]*\bselected\b[^>]*>", RegexOptions.IgnoreCase);
            fields.Add(new(name, selected.Success ? Attr(selected.Value, "value") ?? string.Empty : string.Empty));
        }

        foreach (Match m in Regex.Matches(body, @"<textarea\b([^>]*)>(.*?)</textarea>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var name = Attr(m.Groups[1].Value, "name");
            if (name is not null) fields.Add(new(name, WebUtility.HtmlDecode(m.Groups[2].Value).Trim('\r', '\n')));
        }

        return fields;
    }

    private static async Task<HttpResponseMessage> PostEditAsync(HttpClient client, string controller, long id, string descripcion)
    {
        var html = await client.GetStringAsync($"/Admin/{controller}/Edit/{id}");
        var fields = ParseForm(html).Where(f => f.Key != "Descripcion").ToList();
        fields.Add(new("Descripcion", descripcion));
        return await client.PostAsync($"/Admin/{controller}/Edit/{id}", new FormUrlEncodedContent(fields));
    }

    internal static WebApplicationFactory<Program> CreateAdminFactory(string engine) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?> { ["active_engine"] = engine }));
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestAdminScheme";
                    options.DefaultChallengeScheme = "TestAdminScheme";
                    options.DefaultForbidScheme = "TestAdminScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, AdminTestAuthHandler>("TestAdminScheme", _ => { });
            });
        });

    internal static HttpClient CreateAdminClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Test-Admin", "1");
        return client;
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task AdminCrudEdit_SavesEntitiesWithForeignKeysAndDates_OnBothEngines(string engine)
    {
        await using var factory = CreateAdminFactory(engine);
        var client = CreateAdminClient(factory);

        // (controlador, id, cómo leer la descripción guardada)
        var cases = new (string Controller, long Id, Func<BookTrackerContext, Task<string?>> ReadDescription)[]
        {
            ("Usuario", 7, db => db.Usuario.Where(x => x.IdUsuario == 7).Select(x => x.Descripcion).FirstAsync()),       // fecha ultimo_acceso
            ("SesionLectura", 1, db => db.SesionLectura.Where(x => x.IdSesionLectura == 1).Select(x => x.Descripcion).FirstAsync()), // FK + fechas
            ("SolicitudArco", 1, db => db.SolicitudArco.Where(x => x.IdSolicitudArco == 1).Select(x => x.Descripcion).FirstAsync()), // FK + fechas
            ("Edicion", 1, db => db.Edicion.Where(x => x.IdEdicion == 1).Select(x => x.Descripcion).FirstAsync()),       // varias FK
            ("Genero", 1, db => db.Genero.Where(x => x.IdGenero == 1).Select(x => x.Descripcion).FirstAsync())            // sin FK ni fechas
        };

        foreach (var (controller, id, readDescription) in cases)
        {
            string? original;
            using (var scope = factory.Services.CreateScope())
            {
                original = await readDescription(scope.ServiceProvider.GetRequiredService<BookTrackerContext>());
            }

            var probe = $"Edición de prueba E3b {Guid.NewGuid():N}"[..40];
            var resp = await PostEditAsync(client, controller, id, probe);
            var text = Regex.Replace(await resp.Content.ReadAsStringAsync(), @"<[^>]+>|\s+", " ");
            Assert.True(resp.StatusCode == HttpStatusCode.Redirect,
                $"[{engine}] {controller}/Edit/{id} no se guardó (HTTP {(int)resp.StatusCode}): {text[..Math.Min(400, text.Length)]}");

            using (var scope = factory.Services.CreateScope())
            {
                var saved = await readDescription(scope.ServiceProvider.GetRequiredService<BookTrackerContext>());
                Assert.Equal(probe, saved);
            }

            var restore = await PostEditAsync(client, controller, id, original ?? string.Empty);
            Assert.Equal(HttpStatusCode.Redirect, restore.StatusCode);
        }

        await AssertAdminShowsAndSavesMexicoLocalTimeAsync(factory, client, engine);
    }

    /// <summary>
    /// La BD guarda UTC; el panel debe mostrar y capturar la hora del centro de México (UTC-6)
    /// y guardar sin desfasar la hora al editar otro campo.
    /// </summary>
    private static async Task AssertAdminShowsAndSavesMexicoLocalTimeAsync(WebApplicationFactory<Program> factory, HttpClient client, string engine)
    {
        var knownUtc = new DateTime(2026, 11, 28, 17, 23, 27, DateTimeKind.Utc); // = 11:23:27 en Monclova
        DateTime? originalAcceso;
        string? originalDescripcion;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var u = await db.Usuario.FirstAsync(x => x.IdUsuario == 7);
            originalAcceso = u.UltimoAcceso;
            originalDescripcion = u.Descripcion;
            u.UltimoAcceso = knownUtc;
            await db.SaveChangesAsync();
        }

        try
        {
            var details = await client.GetStringAsync("/Admin/Usuario/Details/7");
            var localShown = MexicoTime.ToLocal(knownUtc);
            Assert.Equal(new DateTime(2026, 11, 28, 11, 23, 27), localShown);
            Assert.Contains("11:23:27", details);
            Assert.DoesNotContain("05:23:27", details);

            var edit = await client.GetStringAsync("/Admin/Usuario/Edit/7");
            var inputValue = ParseForm(edit).First(f => f.Key == "UltimoAcceso").Value;
            Assert.Equal(localShown, DateTime.Parse(inputValue, System.Globalization.CultureInfo.InvariantCulture));

            var resp = await PostEditAsync(client, "Usuario", 7, "Prueba de hora local E3b");
            Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);

            using var scope = factory.Services.CreateScope();
            var saved = await scope.ServiceProvider.GetRequiredService<BookTrackerContext>()
                .Usuario.Where(x => x.IdUsuario == 7).Select(x => x.UltimoAcceso).FirstAsync();
            Assert.NotNull(saved);
            var savedUtc = DateTime.SpecifyKind(saved!.Value, DateTimeKind.Utc);
            Assert.True(Math.Abs((savedUtc - knownUtc).TotalSeconds) < 1,
                $"[{engine}] la hora se desfasó al guardar: esperado {knownUtc:O}, guardado {saved:O}");
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var u = await db.Usuario.FirstAsync(x => x.IdUsuario == 7);
            u.UltimoAcceso = originalAcceso;
            u.Descripcion = originalDescripcion;
            await db.SaveChangesAsync();
        }
    }
    /// <summary>
    /// Baja lógica desde el CRUD → el registro desaparece de la app, aparece en /Admin/Bajas,
    /// se reactiva con el botón y la reactivación queda en la auditoría (UPDATE estatus INACTIVO → ACTIVO).
    /// </summary>
    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task AdminBajas_ListsAndReactivatesSoftDeletedRecords_OnBothEngines(string engine)
    {
        await using var factory = CreateAdminFactory(engine);
        var client = CreateAdminClient(factory);
        var nombre = $"Genero prueba bajas {Guid.NewGuid():N}"[..36];

        long id;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var genero = new BookTracker.Web.Models.Genero { NombreGenero = nombre, Descripcion = "Prueba E3b de bajas" };
            db.Genero.Add(genero);
            await db.SaveChangesAsync();
            id = genero.IdGenero;
        }

        try
        {
            // 1) Baja lógica con el formulario del CRUD
            var deletePage = await client.GetStringAsync($"/Admin/Genero/Delete/{id}");
            Assert.Contains("Ver dados de baja", deletePage);
            var del = await client.PostAsync($"/Admin/Genero/Delete/{id}",
                new FormUrlEncodedContent(ParseForm(deletePage, $"/Delete/{id}")));
            Assert.Equal(HttpStatusCode.Redirect, del.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                Assert.False(await db.Genero.AnyAsync(g => g.IdGenero == id)); // el filtro global lo oculta
                var row = await db.Genero.IgnoreQueryFilters().FirstAsync(g => g.IdGenero == id);
                Assert.Equal("INACTIVO", row.Estatus);
                Assert.NotNull(row.EliminadoPor);
                Assert.NotNull(row.FechaEliminacion);
            }

            // 2) Aparece en el resumen y en la lista de dados de baja
            var resumen = await client.GetAsync("/Admin/Bajas");
            Assert.Equal(HttpStatusCode.OK, resumen.StatusCode);
            Assert.Contains("/Admin/Bajas/Genero", await resumen.Content.ReadAsStringAsync());

            var lista = await client.GetStringAsync("/Admin/Bajas/Genero");
            Assert.Contains(nombre, lista);

            // 3) Reactivar
            var react = await client.PostAsync($"/Admin/Bajas/Genero/Reactivar/{id}",
                new FormUrlEncodedContent(ParseForm(lista, $"/Reactivar/{id}")));
            Assert.Equal(HttpStatusCode.Redirect, react.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var row = await db.Genero.FirstOrDefaultAsync(g => g.IdGenero == id);
                Assert.NotNull(row);
                Assert.Equal("ACTIVO", row!.Estatus);
                Assert.Null(row.EliminadoPor);
                Assert.Null(row.FechaEliminacion);

                var audit = await db.AuditoriaTransaccion
                    .Where(a => a.NombreTabla == "genero" && a.IdRegistroAfectado == id && a.TipoOperacion == "UPDATE")
                    .OrderByDescending(a => a.IdAuditoriaTransaccion)
                    .Select(a => new { a.Descripcion, Cambios = a.AuditoriaDetalleCambio.Select(d => new { d.NombreColumna, d.ValorAnterior, d.ValorNuevo }).ToList() })
                    .FirstAsync();
                Assert.StartsWith("Reactivación", audit.Descripcion);
                Assert.Contains(audit.Cambios, d => d.NombreColumna == "estatus" && d.ValorAnterior == "INACTIVO" && d.ValorNuevo == "ACTIVO");
            }

            Assert.DoesNotContain(nombre, await client.GetStringAsync("/Admin/Bajas/Genero"));
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            await db.Genero.IgnoreQueryFilters().Where(g => g.IdGenero == id).ExecuteDeleteAsync();
        }
    }
}
