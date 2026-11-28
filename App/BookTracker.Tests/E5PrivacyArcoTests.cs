using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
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

public class E5PrivacyArcoTests
{
    private static WebApplicationFactory<Program> CreateFactory(string engine = HotSwapOptions.PostgresEngine) =>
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
        });

    private static HttpClient CreateHttpsClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });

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

    private sealed class OfficerTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public OfficerTestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder) : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Officer", out var val) || val != "1")
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            // Simula sesión del Oficial de Privacidad (gabriela_deleon, id=2, rol OFICIAL_PRIVACIDAD)
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, "2"),
                new(ClaimTypes.Name, "gabriela_deleon"),
                new(ClaimTypes.Role, "OFICIAL_PRIVACIDAD"),
                new("permiso", "ARCO_RESOLVER"),
                new("permiso", "ARCO_VER_CONSENTIMIENTOS"),
                new("permiso", "AUD_CONSULTAR_BITACORA")
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestOfficerScheme"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "TestOfficerScheme")));
        }
    }

    private static WebApplicationFactory<Program> CreateOfficerFactory(string engine = HotSwapOptions.PostgresEngine) =>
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
                    options.DefaultAuthenticateScheme = "TestOfficerScheme";
                    options.DefaultChallengeScheme = "TestOfficerScheme";
                    options.DefaultForbidScheme = "TestOfficerScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, OfficerTestAuthHandler>("TestOfficerScheme", _ => { });
            });
        });

    private static async Task<long> RegisterAndLoginUserAsync(
        HttpClient client,
        IServiceProvider services,
        string username,
        string password)
    {
        var email = $"{username}@booktracker.local";
        var regHtml = await client.GetStringAsync("/Security/Register");
        var regResp = await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ExtractAntiForgeryToken(regHtml),
            ["NombreUsuario"] = username,
            ["Correo"] = email,
            ["Nombre"] = "Titular",
            ["ApellidoPaterno"] = "Prueba",
            ["Contrasena"] = password,
            ["ConfirmarContrasena"] = password,
            ["AceptaAvisoPrivacidad"] = "true",
            ["AceptaEula"] = "true"
        }));
        Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);

        var loginHtml = await client.GetStringAsync("/Security/Login");
        var loginResp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = ExtractAntiForgeryToken(loginHtml),
            ["CorreoOUsuario"] = username,
            ["Contrasena"] = password
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
        return await db.Usuario.IgnoreQueryFilters()
            .Where(u => u.NombreUsuario == username)
            .Select(u => u.IdUsuario)
            .FirstAsync();
    }

    private static async Task CleanupArcoUserByIdAsync(IServiceProvider rootServices, long userId)
    {
        if (userId <= 20)
        {
            return;
        }

        using var scope = rootServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

        var auditIds = await db.AuditoriaTransaccion
            .IgnoreQueryFilters()
            .Where(a => a.IdUsuario == userId || a.CreadoPor == userId || (a.NombreTabla == "usuario" && a.IdRegistroAfectado == userId))
            .Select(a => a.IdAuditoriaTransaccion)
            .ToListAsync();

        if (auditIds.Count > 0)
        {
            await db.AuditoriaDetalleCambio.IgnoreQueryFilters()
                .Where(d => auditIds.Contains(d.IdAuditoriaTransaccion))
                .ExecuteDeleteAsync();

            await db.AuditoriaTransaccion.IgnoreQueryFilters()
                .Where(a => auditIds.Contains(a.IdAuditoriaTransaccion))
                .ExecuteDeleteAsync();
        }

        var metodoIds = await db.Metodo2fa
            .IgnoreQueryFilters()
            .Where(m => m.IdUsuario == userId)
            .Select(m => m.IdMetodo2fa)
            .ToListAsync();

        await db.SolicitudArco.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.ExportacionDatos.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.BitacoraAcceso.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.BloqueoCuenta.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.TokenRecuperacion.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        if (metodoIds.Count > 0)
        {
            await db.CodigoRespaldo2fa.IgnoreQueryFilters().Where(x => metodoIds.Contains(x.IdMetodo2fa)).ExecuteDeleteAsync();
        }
        await db.Metodo2fa.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.SesionUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.DispositivoUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.ConsentimientoPrivacidad.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.PreferenciaNotificacion.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.PreferenciaUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.HistorialCredencial.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.CredencialUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.PerfilUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.UsuarioRol.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
        await db.Usuario.IgnoreQueryFilters().Where(x => x.IdUsuario == userId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task LegalPages_ServeDbPrivacyNotice_TermsEula_AndCreditsWithMoralRights()
    {
        await using var factory = CreateFactory();
        var client = CreateHttpsClient(factory);

        var homePrivacy = await client.GetAsync("/Home/Privacy");
        Assert.Equal(HttpStatusCode.Redirect, homePrivacy.StatusCode);
        Assert.StartsWith("/Privacy", homePrivacy.Headers.Location?.OriginalString);

        var privacyResp = await client.GetAsync("/Privacy");
        Assert.Equal(HttpStatusCode.OK, privacyResp.StatusCode);
        var privacyHtml = WebUtility.HtmlDecode(await privacyResp.Content.ReadAsStringAsync());
        Assert.Contains("Aviso de Privacidad Integral", privacyHtml);
        Assert.Contains("20 días hábiles", privacyHtml);
        Assert.Contains("version_aviso_privacidad", privacyHtml);

        var termsResp = await client.GetAsync("/Privacy/Terms");
        Assert.Equal(HttpStatusCode.OK, termsResp.StatusCode);
        var termsHtml = WebUtility.HtmlDecode(await termsResp.Content.ReadAsStringAsync());
        Assert.Contains("EULA", termsHtml);
        Assert.Contains("Argon2id", termsHtml);

        var creditsResp = await client.GetAsync("/Privacy/Credits");
        Assert.Equal(HttpStatusCode.OK, creditsResp.StatusCode);
        var creditsHtml = WebUtility.HtmlDecode(await creditsResp.Content.ReadAsStringAsync());
        Assert.Contains("Cesar Alexis De Luna Jiménez", creditsHtml);
        Assert.Contains("Gabriela Natalia De León Alvarez", creditsHtml);
        Assert.Contains("24050023", creditsHtml);
        Assert.Contains("24050024", creditsHtml);
        Assert.Contains("INDAUTOR", creditsHtml);
        Assert.Contains("Derechos Morales", creditsHtml);
    }

    [Fact]
    public async Task PrivacyNoticeVersioning_ShowsReacceptanceModal_AndPersistsNewConsent()
    {
        var tempVersion = $"2.99-{Guid.NewGuid().ToString("N")[..6]}";
        var username = $"e5ver_{Guid.NewGuid().ToString("N")[..8]}";
        long userId = 0;

        await using var factory = CreateFactory();
        await using var officerFactory = CreateOfficerFactory();

        var userClient = CreateHttpsClient(factory);
        var officerClient = CreateHttpsClient(officerFactory);
        officerClient.DefaultRequestHeaders.Add("X-Test-Officer", "1");

        try
        {
            userId = await RegisterAndLoginUserAsync(userClient, factory.Services, username, "BookTracker#E5Ver1!");

            // Con la versión ya aceptada en el registro, no debe mostrarse el modal
            var beforeHtml = await userClient.GetStringAsync("/");
            Assert.DoesNotContain("id=\"privacyReacceptModal\"", beforeHtml);

            // Oficial de Privacidad publica nueva versión
            var officerHtml = await officerClient.GetStringAsync("/Privacy/Officer");
            var publishResp = await officerClient.PostAsync("/Privacy/PublishVersion", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(officerHtml, "PublishVersion"),
                ["NumeroVersion"] = tempVersion,
                ["Descripcion"] = "Prueba automatizada E5 de re-aceptación",
                ["ContenidoLegal"] = "Actualización de prueba E5 para verificación modal."
            }));
            Assert.Equal(HttpStatusCode.Redirect, publishResp.StatusCode);

            // Al navegar de nuevo, aparece el modal obligatorio con la nueva versión
            var withModalHtml = WebUtility.HtmlDecode(await userClient.GetStringAsync("/"));
            Assert.Contains("id=\"privacyReacceptModal\"", withModalHtml);
            Assert.Contains(tempVersion, withModalHtml);

            // El usuario acepta la nueva versión desde el modal
            var acceptResp = await userClient.PostAsync("/Privacy/AcceptNewVersion", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(withModalHtml, "AcceptNewVersion"),
                ["aceptaAvisoPrivacidad"] = "true",
                ["aceptaEula"] = "true",
                ["returnUrl"] = "/"
            }));
            Assert.Equal(HttpStatusCode.Redirect, acceptResp.StatusCode);

            var afterAcceptHtml = await userClient.GetStringAsync("/");
            Assert.DoesNotContain("id=\"privacyReacceptModal\"", afterAcceptHtml);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var vRow = await db.VersionAvisoPrivacidad.FirstAsync(v => v.NumeroVersion == tempVersion);
            Assert.True(await db.ConsentimientoPrivacidad.AnyAsync(c => c.IdUsuario == userId && c.IdVersionAvisoPrivacidad == vRow.IdVersionAvisoPrivacidad));
        }
        finally
        {
            await CleanupArcoUserByIdAsync(factory.Services, userId);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var tempRow = await db.VersionAvisoPrivacidad.IgnoreQueryFilters()
                .FirstOrDefaultAsync(v => v.NumeroVersion == tempVersion);
            if (tempRow is not null)
            {
                var audIds = await db.AuditoriaTransaccion.IgnoreQueryFilters()
                    .Where(a => a.NombreTabla == "version_aviso_privacidad" && a.IdRegistroAfectado == tempRow.IdVersionAvisoPrivacidad)
                    .Select(a => a.IdAuditoriaTransaccion)
                    .ToListAsync();
                if (audIds.Count > 0)
                {
                    await db.AuditoriaDetalleCambio.IgnoreQueryFilters()
                        .Where(d => audIds.Contains(d.IdAuditoriaTransaccion))
                        .ExecuteDeleteAsync();
                    await db.AuditoriaTransaccion.IgnoreQueryFilters()
                        .Where(a => audIds.Contains(a.IdAuditoriaTransaccion))
                        .ExecuteDeleteAsync();
                }

                await db.ConsentimientoPrivacidad.IgnoreQueryFilters()
                    .Where(c => c.IdVersionAvisoPrivacidad == tempRow.IdVersionAvisoPrivacidad)
                    .ExecuteDeleteAsync();
                await db.VersionAvisoPrivacidad.IgnoreQueryFilters()
                    .Where(v => v.IdVersionAvisoPrivacidad == tempRow.IdVersionAvisoPrivacidad)
                    .ExecuteDeleteAsync();
            }

            await db.VersionAvisoPrivacidad.IgnoreQueryFilters()
                .Where(v => v.NumeroVersion == "2.0")
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.EsVigente, true));
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task Arco_PortabilidadAccesoRectificacionOposicion_LeaveDbAndAuditTrace_OnBothEngines(string engine)
    {
        var username = $"e5arco_{Guid.NewGuid().ToString("N")[..8]}";
        long userId = 0;

        await using var factory = CreateFactory(engine);
        await using var officerFactory = CreateOfficerFactory(engine);

        var userClient = CreateHttpsClient(factory);
        var officerClient = CreateHttpsClient(officerFactory);
        officerClient.DefaultRequestHeaders.Add("X-Test-Officer", "1");

        try
        {
            userId = await RegisterAndLoginUserAsync(userClient, factory.Services, username, "BookTracker#Arco2026!");

            // 1) Portabilidad previa a cancelar -> JSON + CSV con SHA-256
            var portalHtml = await userClient.GetStringAsync("/Privacy/Arco");
            var portResp = await userClient.PostAsync("/Privacy/ExportPortability", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(portalHtml, "ExportPortability")
            }));
            Assert.Equal(HttpStatusCode.Redirect, portResp.StatusCode);

            List<ExportacionDatos> exports;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                exports = await db.ExportacionDatos
                    .Where(e => e.IdUsuario == userId)
                    .OrderBy(e => e.IdExportacionDatos)
                    .ToListAsync();
                Assert.Equal(2, exports.Count);
                Assert.Contains(exports, e => e.FormatoArchivo == "JSON" && e.HashSha256.Length == 64);
                Assert.Contains(exports, e => e.FormatoArchivo == "CSV" && e.HashSha256.Length == 64);
            }

            foreach (var exp in exports)
            {
                var dl = await userClient.GetAsync($"/Privacy/DownloadExport/{exp.IdExportacionDatos}");
                Assert.Equal(HttpStatusCode.OK, dl.StatusCode);
                var bytes = await dl.Content.ReadAsByteArrayAsync();
                var computed = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes))));
                Assert.Equal(exp.HashSha256, computed);
                Assert.Contains(username, Encoding.UTF8.GetString(bytes));
            }

            // 2) Radicar Acceso + Rectificación
            portalHtml = await userClient.GetStringAsync("/Privacy/Arco");
            var accesoResp = await userClient.PostAsync("/Privacy/SubmitArco", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(portalHtml, "SubmitArco"),
                ["CodigoArco"] = "ACCESO",
                ["DetalleSolicitud"] = "Solicito copia integral de mis datos en Book Tracker conforme al Art. 23 LFPDPPP."
            }));
            Assert.Equal(HttpStatusCode.Redirect, accesoResp.StatusCode);

            portalHtml = await userClient.GetStringAsync("/Privacy/Arco");
            var rectResp = await userClient.PostAsync("/Privacy/SubmitArco", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(portalHtml, "SubmitArco"),
                ["CodigoArco"] = "RECTIFICACION",
                ["DetalleSolicitud"] = "Corregir mi nombre de perfil y país de residencia conforme a documento oficial.",
                ["RectificarNombre"] = "TitularRectificado",
                ["RectificarPais"] = "México"
            }));
            Assert.Equal(HttpStatusCode.Redirect, rectResp.StatusCode);

            long accesoId;
            long rectId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var reqs = await db.SolicitudArco
                    .Include(s => s.IdTipoSolicitudArcoNavigation)
                    .Where(s => s.IdUsuario == userId)
                    .ToListAsync();

                var accesoReq = Assert.Single(reqs, r => r.IdTipoSolicitudArcoNavigation.CodigoArco == "ACCESO");
                var rectReq = Assert.Single(reqs, r => r.IdTipoSolicitudArcoNavigation.CodigoArco == "RECTIFICACION");
                Assert.Matches(@"^ARCO-\d{4}-\d{4}$", accesoReq.Folio);
                Assert.Matches(@"^ARCO-\d{4}-\d{4}$", rectReq.Folio);
                accesoId = accesoReq.IdSolicitudArco;
                rectId = rectReq.IdSolicitudArco;
            }

            // 3) Oficial de Privacidad resuelve Acceso (genera 2 exportaciones más) y Rectificación (deja auditoria_detalle_cambio)
            var officerHtml = await officerClient.GetStringAsync("/Privacy/Officer");
            var resolveToken = ExtractAntiForgeryToken(officerHtml, "ResolveArco");
            var r1 = await officerClient.PostAsync("/Privacy/ResolveArco", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = resolveToken,
                ["IdSolicitudArco"] = accesoId.ToString(),
                ["Accion"] = "RESUELTA",
                ["Resolucion"] = "Acceso concedido: archivos JSON/CSV generados."
            }));
            Assert.Equal(HttpStatusCode.Redirect, r1.StatusCode);

            var r2 = await officerClient.PostAsync("/Privacy/ResolveArco", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = resolveToken,
                ["IdSolicitudArco"] = rectId.ToString(),
                ["Accion"] = "RESUELTA",
                ["Resolucion"] = "Rectificación aplicada sobre perfil_usuario."
            }));
            Assert.Equal(HttpStatusCode.Redirect, r2.StatusCode);

            // 4) Derecho de Oposición directo -> preferencia_usuario + folio OPOSICION resuelto
            portalHtml = await userClient.GetStringAsync("/Privacy/Arco");
            var oppResp = await userClient.PostAsync("/Privacy/UpdateOpposition", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(portalHtml, "UpdateOpposition"),
                ["PermitirFinalidadesSecundarias"] = "false",
                ["PermitirNotificacionesOpcionales"] = "false",
                ["Motivo"] = "Me opongo a tratamiento secundario."
            }));
            Assert.Equal(HttpStatusCode.Redirect, oppResp.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var exportCount = await db.ExportacionDatos.CountAsync(e => e.IdUsuario == userId);
                Assert.Equal(4, exportCount);

                var perfil = await db.PerfilUsuario.FirstAsync(p => p.IdUsuario == userId);
                Assert.Equal("TitularRectificado", perfil.Nombre);
                Assert.Equal("México", perfil.Pais);

                var rectAudit = await db.AuditoriaDetalleCambio
                    .AnyAsync(d => d.IdAuditoriaTransaccionNavigation.NombreTabla == "perfil_usuario" &&
                                   d.IdAuditoriaTransaccionNavigation.IdRegistroAfectado == perfil.IdPerfilUsuario &&
                                   d.NombreColumna == "nombre" &&
                                   d.ValorNuevo == "TitularRectificado");
                Assert.True(rectAudit);

                var pref = await db.PreferenciaUsuario.FirstAsync(p => p.IdUsuario == userId);
                Assert.Equal("PRIVADO", pref.VisibilidadPerfil);
                Assert.Contains("OPOSICION_FINALIDADES_SECUNDARIAS=REVOCADA", pref.Descripcion);

                var oppArco = await db.SolicitudArco
                    .Include(s => s.IdTipoSolicitudArcoNavigation)
                    .FirstOrDefaultAsync(s => s.IdUsuario == userId && s.IdTipoSolicitudArcoNavigation.CodigoArco == "OPOSICION");
                Assert.NotNull(oppArco);
                Assert.Equal("RESUELTA", oppArco!.EstadoSolicitud);
            }
        }
        finally
        {
            await CleanupArcoUserByIdAsync(factory.Services, userId);
        }
    }

    [Fact]
    public async Task ArcoCancelacion_SoftDeletesAnonymizesLocksAccount_AndBlocksFutureLogin()
    {
        var username = $"e5can_{Guid.NewGuid().ToString("N")[..8]}";
        var email = $"{username}@booktracker.local";
        const string pass = "BookTracker#Cancel2026!";
        long userId = 0;

        await using var factory = CreateFactory();
        await using var officerFactory = CreateOfficerFactory();

        var userClient = CreateHttpsClient(factory);
        var officerClient = CreateHttpsClient(officerFactory);
        officerClient.DefaultRequestHeaders.Add("X-Test-Officer", "1");

        try
        {
            userId = await RegisterAndLoginUserAsync(userClient, factory.Services, username, pass);

            // Un usuario estándar no puede entrar a la bandeja del Oficial de Privacidad
            var unauthOfficer = await userClient.GetAsync("/Privacy/Officer");
            Assert.Equal(HttpStatusCode.Redirect, unauthOfficer.StatusCode);
            Assert.Contains("/Security/AccessDenied", unauthOfficer.Headers.Location?.OriginalString);

            // Radicar Cancelación
            var portalHtml = await userClient.GetStringAsync("/Privacy/Arco");
            var cancelResp = await userClient.PostAsync("/Privacy/SubmitArco", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(portalHtml, "SubmitArco"),
                ["CodigoArco"] = "CANCELACION",
                ["DetalleSolicitud"] = "Solicito cancelación definitiva de mi cuenta y baja lógica de mis datos."
            }));
            Assert.Equal(HttpStatusCode.Redirect, cancelResp.StatusCode);

            long solicitudId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                solicitudId = await db.SolicitudArco
                    .Where(s => s.IdUsuario == userId)
                    .Select(s => s.IdSolicitudArco)
                    .FirstAsync();
            }

            // Oficial resuelve Cancelación -> anonimización + bloqueo + INACTIVO
            var officerHtml = await officerClient.GetStringAsync("/Privacy/Officer");
            var resResp = await officerClient.PostAsync("/Privacy/ResolveArco", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(officerHtml, "ResolveArco"),
                ["IdSolicitudArco"] = solicitudId.ToString(),
                ["Accion"] = "RESUELTA",
                ["Resolucion"] = "Cancelación ejecutada conforme al Art. 25 LFPDPPP."
            }));
            Assert.Equal(HttpStatusCode.Redirect, resResp.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var userRow = await db.Usuario.IgnoreQueryFilters().FirstAsync(u => u.IdUsuario == userId);
                Assert.Equal("INACTIVO", userRow.Estatus);
                Assert.NotNull(userRow.EliminadoPor);
                Assert.NotNull(userRow.FechaEliminacion);
                Assert.Equal($"anon_u{userId}", userRow.NombreUsuario);
                Assert.Equal($"anon_u{userId}@anon.invalid", userRow.Correo);

                var perfil = await db.PerfilUsuario.IgnoreQueryFilters().FirstAsync(p => p.IdUsuario == userId);
                Assert.Equal("INACTIVO", perfil.Estatus);
                Assert.Equal("Titular", perfil.Nombre);
                Assert.Equal("Anonimizado", perfil.ApellidoPaterno);

                var cred = await db.CredencialUsuario.IgnoreQueryFilters().FirstAsync(c => c.IdUsuario == userId);
                Assert.Equal("INACTIVO", cred.Estatus);

                var pref = await db.PreferenciaUsuario.IgnoreQueryFilters().FirstAsync(p => p.IdUsuario == userId);
                Assert.Equal("INACTIVO", pref.Estatus);

                var block = await db.BloqueoCuenta.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(b => b.IdUsuario == userId && b.TipoBloqueo == "PERMANENTE");
                Assert.NotNull(block);
                Assert.Null(block!.FechaDesbloqueo);

                var sol = await db.SolicitudArco.IgnoreQueryFilters().FirstAsync(s => s.IdSolicitudArco == solicitudId);
                Assert.Equal("RESUELTA", sol.EstadoSolicitud);

                Assert.True(await db.AuditoriaTransaccion.AnyAsync(a =>
                    a.NombreTabla == "usuario" &&
                    a.IdRegistroAfectado == userId &&
                    a.TipoOperacion == "BAJA_LOGICA"));
            }

            // La cookie previa queda invalidada inmediatamente
            var staleSessionResp = await userClient.GetAsync("/Privacy/Arco");
            Assert.Equal(HttpStatusCode.Redirect, staleSessionResp.StatusCode);
            Assert.Contains("/Security/Login", staleSessionResp.Headers.Location?.OriginalString);

            // Tampoco puede volver a iniciar sesión ni con usuario original ni anonimizado
            foreach (var candidateId in new[] { username, email, $"anon_u{userId}" })
            {
                var loginHtml = await userClient.GetStringAsync("/Security/Login");
                var attempt = await userClient.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = ExtractAntiForgeryToken(loginHtml),
                    ["CorreoOUsuario"] = candidateId,
                    ["Contrasena"] = pass
                }));
                Assert.Equal(HttpStatusCode.OK, attempt.StatusCode);
                Assert.Contains(SecurityService.GenericLoginError, WebUtility.HtmlDecode(await attempt.Content.ReadAsStringAsync()));
            }
        }
        finally
        {
            await CleanupArcoUserByIdAsync(factory.Services, userId);
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task AdminArea_ReaderPermissionsDoNotGrantAdminCrud_OnlyStaff_OnBothEngines(string engine)
    {
        await using var factory = CreateDbBackedAuthFactory(engine);

        long lectorId, curadorId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var rolesByUser = (await db.UsuarioRol
                    .Select(ur => new { ur.IdUsuario, ur.IdRolNavigation.CodigoRol })
                    .ToListAsync())
                .GroupBy(x => x.IdUsuario)
                .ToDictionary(g => g.Key, g => g.Select(x => x.CodigoRol).ToHashSet());

            // Usuarios con un solo rol, para que la prueba no dependa de roles adicionales
            lectorId = rolesByUser.First(kv => kv.Value.SetEquals(new[] { "LECTOR_ESTANDAR" })).Key;
            curadorId = rolesByUser.First(kv => kv.Value.SetEquals(new[] { "CURADOR_CATALOGO" })).Key;
        }

        HttpClient ClientFor(long actorId)
        {
            var c = CreateHttpsClient(factory);
            c.DefaultRequestHeaders.Add("X-Db-Actor-Id", actorId.ToString());
            return c;
        }

        // 1. LECTOR_ESTANDAR: usa sus módulos, pero no el panel ni los CRUD administrativos (registros de otros usuarios)
        var lector = ClientFor(lectorId);
        Assert.Equal(HttpStatusCode.OK, (await lector.GetAsync("/Reading")).StatusCode);
        foreach (var url in new[] { "/Admin", "/Admin/SesionLectura", "/Admin/SesionLectura/Edit/1", "/Admin/Cita", "/Admin/Nota", "/Admin/Resena", "/Admin/EjemplarUsuario", "/Admin/Libro" })
        {
            Assert.True((await lector.GetAsync(url)).StatusCode == HttpStatusCode.Forbidden, $"LECTOR_ESTANDAR no debe abrir {url} ({engine}).");
        }
        Assert.DoesNotContain("Administración", WebUtility.HtmlDecode(await lector.GetStringAsync("/Reading")));

        // 2. CURADOR_CATALOGO: administra el catálogo, pero no datos personales de lectura ni usuarios
        var curador = ClientFor(curadorId);
        Assert.Equal(HttpStatusCode.OK, (await curador.GetAsync("/Admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await curador.GetAsync("/Admin/Libro")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await curador.GetAsync("/Admin/SesionLectura")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await curador.GetAsync("/Admin/Usuario")).StatusCode);

        // 3. gabriela_deleon (OFICIAL_PRIVACIDAD + LECTOR_PREMIUM): ARCO sí; sesiones ajenas y Hot-Swap no
        var gabriela = ClientFor(2);
        Assert.Equal(HttpStatusCode.OK, (await gabriela.GetAsync("/Admin")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gabriela.GetAsync("/Admin/SolicitudArco")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await gabriela.GetAsync("/Admin/SesionLectura")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await gabriela.GetAsync("/Admin/HotSwap")).StatusCode);

        // 4. ADMIN_SISTEMA conserva el acceso completo
        var admin = ClientFor(1);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Admin/SesionLectura")).StatusCode);
        Assert.Contains("/Admin/Usuario", WebUtility.HtmlDecode(await admin.GetStringAsync("/Admin")));
    }

    private sealed class SessionHeaderAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public SessionHeaderAuthHandler(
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

            // Sin claims 'permiso' ni 'Role' preinyectados: DynamicPermissionAuthorizationHandler consultará rol_permiso en la BD
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, actorId.ToString()),
                new(ClaimTypes.Name, $"actor_{actorId}"),
                new("bt:session_hash", "e5-db-rbac-verify")
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "DbBackedScheme"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "DbBackedScheme")));
        }
    }

    private static WebApplicationFactory<Program> CreateDbBackedAuthFactory(string engine) =>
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
                    options.DefaultAuthenticateScheme = "DbBackedScheme";
                    options.DefaultChallengeScheme = "DbBackedScheme";
                    options.DefaultForbidScheme = "DbBackedScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, SessionHeaderAuthHandler>("DbBackedScheme", _ => { });
            });
        });

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task DatabaseRbac_OficialPrivacidad_GetsArcoResolverFromDb_OnBothEngines(string engine)
    {
        await using var factory = CreateDbBackedAuthFactory(engine);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var hasDbMapping = await db.RolPermiso.AnyAsync(rp =>
                rp.IdRolNavigation.CodigoRol == "OFICIAL_PRIVACIDAD" &&
                rp.IdPermisoNavigation.CodigoPermiso == "ARCO_RESOLVER");
            Assert.True(hasDbMapping, $"Falta fila rol_permiso (OFICIAL_PRIVACIDAD -> ARCO_RESOLVER) en {engine}.");
        }

        var officerClient = CreateHttpsClient(factory);
        officerClient.DefaultRequestHeaders.Add("X-Db-Actor-Id", "2"); // gabriela_deleon (OFICIAL_PRIVACIDAD + LECTOR_PREMIUM)

        var resp = await officerClient.GetAsync("/Privacy/Officer");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task DatabaseRbac_MatrixAndDualRole_EnforcedEndToEnd_OnBothEngines(string engine)
    {
        await using var factory = CreateDbBackedAuthFactory(engine);

        long curadorUserId, lectorEstandarUserId;
        long tempLibroId = 0, tempEdicionId = 0, tempEjemplarId = 0, createdSesionId = 0;
        long maxAudId = 0, maxMovId = 0, maxLogroUserId = 0, maxProgMetaId = 0, maxRegHabId = 0, maxRachaId = 0;
        List<(long IdMeta, string EstadoMeta)>? gabrielaMetasBefore = null;
        List<(long IdRacha, DateOnly? FechaFin, int Dias, bool EsActual)>? gabrielaRachasBefore = null;
        List<(long IdReg, long? IdSesion, int Minutos, bool Cumplido, string Estatus, long? ElPor, DateTime? FEl)>? gabrielaRegHabsBefore = null;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

            // 1. Verificar matriz exacta activa y bajas lógicas preservadas (sin DELETE físico)
            var activeGrants = await db.RolPermiso
                .Select(rp => new { rp.IdRolNavigation.CodigoRol, rp.IdPermisoNavigation.CodigoPermiso })
                .ToListAsync();

            var activeCount = activeGrants.Count;
            var expectedTotal = AdminCatalogRegistry.RolePermissionMatrix.Sum(kv => kv.Value.Length);
            Assert.Equal(expectedTotal, activeCount);

            foreach (var (roleCode, expectedPerms) in AdminCatalogRegistry.RolePermissionMatrix)
            {
                var actualPerms = activeGrants
                    .Where(g => g.CodigoRol == roleCode)
                    .Select(g => g.CodigoPermiso)
                    .OrderBy(p => p)
                    .ToArray();
                Assert.Equal(expectedPerms.OrderBy(p => p).ToArray(), actualPerms);
            }

            // Verificar que las filas eliminadas del DML permanecen en bitácora lógica (INACTIVO)
            var inactiveCount = await db.RolPermiso.IgnoreQueryFilters().CountAsync(rp => rp.Estatus == "INACTIVO");
            Assert.True(inactiveCount > 0, $"Se esperaban bajas lógicas INACTIVO en rol_permiso ({engine}).");

            // CURADOR_CATALOGO ya NO tiene ARCO_RESOLVER
            Assert.DoesNotContain(activeGrants, g => g.CodigoRol == "CURADOR_CATALOGO" && g.CodigoPermiso == "ARCO_RESOLVER");

            // gabriela_deleon (id = 2) tiene ambos roles activos: OFICIAL_PRIVACIDAD + LECTOR_PREMIUM
            var gabrielaRoles = await db.UsuarioRol
                .Where(ur => ur.IdUsuario == 2)
                .Select(ur => ur.IdRolNavigation.CodigoRol)
                .ToListAsync();
            Assert.Contains("OFICIAL_PRIVACIDAD", gabrielaRoles);
            Assert.Contains("LECTOR_PREMIUM", gabrielaRoles);

            // Buscar un usuario con rol exclusivo CURADOR_CATALOGO y otro con LECTOR_ESTANDAR
            curadorUserId = await db.UsuarioRol
                .Where(ur => ur.IdRolNavigation.CodigoRol == "CURADOR_CATALOGO")
                .Select(ur => ur.IdUsuario)
                .FirstAsync();

            lectorEstandarUserId = await db.UsuarioRol
                .Where(ur => ur.IdRolNavigation.CodigoRol == "LECTOR_ESTANDAR")
                .Select(ur => ur.IdUsuario)
                .FirstAsync();
        }

        // 2. CURADOR_CATALOGO recibe 403 Forbidden en /Privacy/Officer
        var curadorClient = CreateHttpsClient(factory);
        curadorClient.DefaultRequestHeaders.Add("X-Db-Actor-Id", curadorUserId.ToString());
        var curadorOfficerResp = await curadorClient.GetAsync("/Privacy/Officer");
        Assert.Equal(HttpStatusCode.Forbidden, curadorOfficerResp.StatusCode);

        // 3. LECTOR_ESTANDAR recibe 403 Forbidden al intentar registrar libro o importar CSV
        var lectorClient = CreateHttpsClient(factory);
        lectorClient.DefaultRequestHeaders.Add("X-Db-Actor-Id", lectorEstandarUserId.ToString());
        Assert.Equal(HttpStatusCode.Forbidden, (await lectorClient.GetAsync("/Catalog/RegisterBook")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lectorClient.PostAsync("/Catalog/RegisterBook", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await lectorClient.GetAsync("/Library/Import")).StatusCode);

        // 4. gabriela_deleon puede entrar a /Privacy/Officer Y registrar una sesión de lectura
        var gabrielaClient = CreateHttpsClient(factory);
        gabrielaClient.DefaultRequestHeaders.Add("X-Db-Actor-Id", "2");
        Assert.Equal(HttpStatusCode.OK, (await gabrielaClient.GetAsync("/Privacy/Officer")).StatusCode);

        try
        {
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                maxAudId = await db.AuditoriaTransaccion.IgnoreQueryFilters().Select(x => (long?)x.IdAuditoriaTransaccion).MaxAsync() ?? 0;
                maxMovId = await db.MovimientoPuntos.IgnoreQueryFilters().Select(x => (long?)x.IdMovimientoPuntos).MaxAsync() ?? 0;
                maxLogroUserId = await db.LogroUsuario.IgnoreQueryFilters().Select(x => (long?)x.IdLogroUsuario).MaxAsync() ?? 0;
                maxProgMetaId = await db.ProgresoMeta.IgnoreQueryFilters().Select(x => (long?)x.IdProgresoMeta).MaxAsync() ?? 0;
                maxRegHabId = await db.RegistroHabito.IgnoreQueryFilters().Select(x => (long?)x.IdRegistroHabito).MaxAsync() ?? 0;
                maxRachaId = await db.RachaLectura.IgnoreQueryFilters().Select(x => (long?)x.IdRachaLectura).MaxAsync() ?? 0;

                gabrielaMetasBefore = await db.MetaLectura.IgnoreQueryFilters()
                    .Where(m => m.IdUsuario == 2)
                    .Select(m => new ValueTuple<long, string>(m.IdMetaLectura, m.EstadoMeta))
                    .ToListAsync();
                gabrielaRachasBefore = await db.RachaLectura.IgnoreQueryFilters()
                    .Where(r => r.IdHabitoLecturaNavigation.IdUsuario == 2)
                    .Select(r => new ValueTuple<long, DateOnly?, int, bool>(r.IdRachaLectura, r.FechaFinRacha, r.DiasConsecutivos, r.EsRachaActual))
                    .ToListAsync();
                gabrielaRegHabsBefore = await db.RegistroHabito.IgnoreQueryFilters()
                    .Where(rh => rh.IdHabitoLecturaNavigation.IdUsuario == 2)
                    .Select(rh => new ValueTuple<long, long?, int, bool, string, long?, DateTime?>(
                        rh.IdRegistroHabito, rh.IdSesionLectura, rh.MinutosRegistrados, rh.Cumplido, rh.Estatus, rh.EliminadoPor, rh.FechaEliminacion))
                    .ToListAsync();

                var idiomaId = await db.Idioma.Select(i => i.IdIdioma).FirstAsync();
                var editorialId = await db.Editorial.Select(e => e.IdEditorial).FirstAsync();
                var formatoId = await db.FormatoLibro.Select(f => f.IdFormatoLibro).FirstAsync();
                var estadoLeyendo = await db.EstadoLectura.FirstAsync(e => e.CodigoEstado == "LEYENDO");

                var libro = new Libro
                {
                    TituloOriginal = $"RBAC Matrix Book {Guid.NewGuid():N}"[..32],
                    AnioPublicacionOriginal = 2025,
                    Sinopsis = "Libro temporal para prueba de doble rol de gabriela_deleon.",
                    Descripcion = "Temp E5 RBAC"
                };
                db.Libro.Add(libro);
                await db.SaveChangesAsync();
                tempLibroId = libro.IdLibro;

                var num = (Math.Abs(Environment.TickCount + (engine == HotSwapOptions.PostgresEngine ? 101 : 202)) % 89999) + 10000;
                var base12 = $"9789981{num:D5}";
                var sum = 0;
                for (var i = 0; i < 12; i++) sum += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
                var isbn = base12 + ((10 - (sum % 10)) % 10);

                var edicion = new Edicion
                {
                    IdLibro = tempLibroId,
                    Isbn13 = isbn,
                    IdEditorial = editorialId,
                    IdIdioma = idiomaId,
                    IdFormatoLibro = formatoId,
                    NumeroPaginas = 200,
                    AnioEdicion = 2025,
                    Descripcion = "Edicion temp RBAC"
                };
                db.Edicion.Add(edicion);
                await db.SaveChangesAsync();
                tempEdicionId = edicion.IdEdicion;

                var ej = new EjemplarUsuario
                {
                    IdUsuario = 2,
                    IdEdicion = tempEdicionId,
                    IdEstadoLectura = estadoLeyendo.IdEstadoLectura,
                    EsFavorito = false,
                    FechaAltaBiblioteca = DateOnly.FromDateTime(DateTime.UtcNow),
                    Descripcion = "Ejemplar temp gabriela RBAC"
                };
                db.EjemplarUsuario.Add(ej);
                await db.SaveChangesAsync();
                tempEjemplarId = ej.IdEjemplarUsuario;
            }

            var tIni = DateTime.UtcNow.AddMinutes(-20);
            var tFin = DateTime.UtcNow.AddMinutes(-5);
            var sessionResp = await gabrielaClient.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = tempEjemplarId,
                fechaInicio = tIni,
                fechaFin = tFin,
                paginaInicio = 0,
                paginaFin = 15,
                descripcion = "Sesión válida gabriela_deleon doble rol"
            });
            var sessionText = await sessionResp.Content.ReadAsStringAsync();
            Assert.True(sessionResp.StatusCode == HttpStatusCode.Created, $"Expected 201 Created, got {sessionResp.StatusCode}: {sessionText}");
            var sessionBody = JsonSerializer.Deserialize<JsonElement>(sessionText);
            createdSesionId = sessionBody.GetProperty("sesion_id").GetInt64();
            Assert.True(createdSesionId > 0);
            Assert.Equal(15, sessionBody.GetProperty("net_minutes").GetInt32());
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

            await db.ProgresoMeta.IgnoreQueryFilters().Where(x => x.IdProgresoMeta > maxProgMetaId).ExecuteDeleteAsync();
            await db.RachaLectura.IgnoreQueryFilters().Where(x => x.IdRachaLectura > maxRachaId).ExecuteDeleteAsync();
            await db.RegistroHabito.IgnoreQueryFilters().Where(x => x.IdRegistroHabito > maxRegHabId).ExecuteDeleteAsync();

            if (gabrielaRegHabsBefore is not null)
            {
                foreach (var (idReg, idSes, mins, cum, est, elPor, fEl) in gabrielaRegHabsBefore)
                {
                    await db.RegistroHabito.IgnoreQueryFilters()
                        .Where(x => x.IdRegistroHabito == idReg)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.IdSesionLectura, idSes)
                            .SetProperty(x => x.MinutosRegistrados, mins)
                            .SetProperty(x => x.Cumplido, cum)
                            .SetProperty(x => x.Estatus, est)
                            .SetProperty(x => x.EliminadoPor, elPor)
                            .SetProperty(x => x.FechaEliminacion, fEl));
                }
            }

            if (tempEjemplarId > 0)
            {
                var cicloIds = await db.CicloLectura.IgnoreQueryFilters()
                    .Where(c => c.IdEjemplarUsuario == tempEjemplarId)
                    .Select(c => c.IdCicloLectura)
                    .ToListAsync();
                if (cicloIds.Count > 0)
                {
                    await db.ProgresoLectura.IgnoreQueryFilters().Where(p => cicloIds.Contains(p.IdCicloLectura)).ExecuteDeleteAsync();
                    await db.SesionLectura.IgnoreQueryFilters().Where(s => cicloIds.Contains(s.IdCicloLectura)).ExecuteDeleteAsync();
                    await db.CicloLectura.IgnoreQueryFilters().Where(c => cicloIds.Contains(c.IdCicloLectura)).ExecuteDeleteAsync();
                }
                await db.EjemplarUsuario.IgnoreQueryFilters().Where(e => e.IdEjemplarUsuario == tempEjemplarId).ExecuteDeleteAsync();
            }

            if (tempEdicionId > 0)
            {
                await db.Edicion.IgnoreQueryFilters().Where(e => e.IdEdicion == tempEdicionId).ExecuteDeleteAsync();
            }
            if (tempLibroId > 0)
            {
                await db.Libro.IgnoreQueryFilters().Where(l => l.IdLibro == tempLibroId).ExecuteDeleteAsync();
            }

            await db.MovimientoPuntos.IgnoreQueryFilters().Where(x => x.IdMovimientoPuntos > maxMovId).ExecuteDeleteAsync();
            await db.LogroUsuario.IgnoreQueryFilters().Where(x => x.IdLogroUsuario > maxLogroUserId).ExecuteDeleteAsync();

            if (gabrielaMetasBefore is not null)
            {
                foreach (var (idMeta, st) in gabrielaMetasBefore)
                {
                    var m = await db.MetaLectura.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.IdMetaLectura == idMeta);
                    if (m is not null && m.EstadoMeta != st)
                    {
                        m.EstadoMeta = st;
                        await db.SaveChangesAsync();
                    }
                }
            }
            if (gabrielaRachasBefore is not null)
            {
                foreach (var (idRacha, ff, dias, ea) in gabrielaRachasBefore)
                {
                    var r = await db.RachaLectura.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.IdRachaLectura == idRacha);
                    if (r is not null && (r.FechaFinRacha != ff || r.DiasConsecutivos != dias || r.EsRachaActual != ea))
                    {
                        r.FechaFinRacha = ff;
                        r.DiasConsecutivos = dias;
                        r.EsRachaActual = ea;
                        await db.SaveChangesAsync();
                    }
                }
            }

            if (maxAudId > 0)
            {
                await db.AuditoriaDetalleCambio.IgnoreQueryFilters().Where(d => d.IdAuditoriaTransaccion > maxAudId).ExecuteDeleteAsync();
                await db.AuditoriaTransaccion.IgnoreQueryFilters().Where(a => a.IdAuditoriaTransaccion > maxAudId).ExecuteDeleteAsync();
            }
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task CategoryF_SensitiveFields_AreMaskedForForeignUsers_AcrossAllFiveAdminEntities_OnBothEngines(string engine)
    {
        await using var factory = CreateDbBackedAuthFactory(engine);
        var adminClient = CreateHttpsClient(factory);
        adminClient.DefaultRequestHeaders.Add("X-Db-Actor-Id", "1"); // cesar_deluna (ADMIN_SISTEMA)

        long foreignCitaId, foreignResenaId, foreignMensajeId, foreignArcoId, foreignPerfilId, ownArcoId;
        string foreignCitaText, foreignResenaText, foreignMensajeText, foreignArcoDetail, ownArcoDetail;
        string? foreignBio;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

            var foreignCita = await db.Cita.AsNoTracking()
                .FirstAsync(c => c.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario != 1);
            foreignCitaId = foreignCita.IdCita;
            foreignCitaText = foreignCita.TextoCita;

            var foreignResena = await db.Resena.AsNoTracking()
                .FirstAsync(r => r.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario != 1);
            foreignResenaId = foreignResena.IdResena;
            foreignResenaText = foreignResena.ContenidoResena;

            var foreignMensaje = await db.MensajeClub.AsNoTracking().FirstAsync(m => m.IdUsuario != 1);
            foreignMensajeId = foreignMensaje.IdMensajeClub;
            foreignMensajeText = foreignMensaje.ContenidoMensaje;

            var foreignArco = await db.SolicitudArco.AsNoTracking().FirstAsync(s => s.IdUsuario != 1);
            foreignArcoId = foreignArco.IdSolicitudArco;
            foreignArcoDetail = foreignArco.DetalleSolicitud;

            var ownArco = await db.SolicitudArco.AsNoTracking().FirstAsync(s => s.IdUsuario == 1);
            ownArcoId = ownArco.IdSolicitudArco;
            ownArcoDetail = ownArco.DetalleSolicitud;

            var foreignPerfil = await db.PerfilUsuario.AsNoTracking()
                .FirstAsync(p => p.IdUsuario != 1 && p.Biografia != null && p.Biografia != "");
            foreignPerfilId = foreignPerfil.IdPerfilUsuario;
            foreignBio = foreignPerfil.Biografia;
        }

        var checks = new[]
        {
            ("Cita", foreignCitaId, foreignCitaText),
            ("Resena", foreignResenaId, foreignResenaText),
            ("MensajeClub", foreignMensajeId, foreignMensajeText),
            ("SolicitudArco", foreignArcoId, foreignArcoDetail),
            ("PerfilUsuario", foreignPerfilId, foreignBio!)
        };

        foreach (var (ctrl, rowId, secretText) in checks)
        {
            var detailsHtml = WebUtility.HtmlDecode(await adminClient.GetStringAsync($"/Admin/{ctrl}/Details/{rowId}"));
            Assert.Contains("[CONTENIDO PROTEGIDO POR PRIVACIDAD]", detailsHtml);
            Assert.DoesNotContain(secretText, detailsHtml);

            var editResp = await adminClient.GetAsync($"/Admin/{ctrl}/Edit/{rowId}");
            Assert.Equal(HttpStatusCode.Forbidden, editResp.StatusCode);

            var delResp = await adminClient.GetAsync($"/Admin/{ctrl}/Delete/{rowId}");
            Assert.Equal(HttpStatusCode.Forbidden, delResp.StatusCode);
        }

        // Su propio registro sí se muestra al autor
        var ownDetailsHtml = WebUtility.HtmlDecode(await adminClient.GetStringAsync($"/Admin/SolicitudArco/Details/{ownArcoId}"));
        Assert.Contains(ownArcoDetail, ownDetailsHtml);
    }

    [Fact]
    public async Task BrandingHomeCredits_AndCrudPolish_AreSpanishAndClean()
    {
        await using var factory = CreateFactory();
        var anonClient = CreateHttpsClient(factory);

        var homeHtml = WebUtility.HtmlDecode(await anonClient.GetStringAsync("/"));
        Assert.Contains("Book Tracker", homeHtml);
        Assert.DoesNotContain(">BookTracker.Web<", homeHtml);
        Assert.DoesNotContain("- BookTracker.Web<", homeHtml);
        Assert.DoesNotContain("Learn about", homeHtml);
        Assert.DoesNotContain("Admin (A1–B9)", homeHtml);

        var creditsHtml = WebUtility.HtmlDecode(await anonClient.GetStringAsync("/Privacy/Credits"));
        Assert.Contains("M.C. Carmina González Escobedo", creditsHtml);
        Assert.Contains("M.C. Rubén M. Riojas Rodríguez", creditsHtml);
        Assert.Contains("Ing. Mayela del C. Valadez Zamarrón", creditsHtml);
        Assert.Contains("Ing. Javier Martínez Campos", creditsHtml);

        await using var dbAuthFactory = CreateDbBackedAuthFactory(HotSwapOptions.PostgresEngine);
        var adminClient = CreateHttpsClient(dbAuthFactory);
        adminClient.DefaultRequestHeaders.Add("X-Db-Actor-Id", "1");

        var edicionIndexHtml = WebUtility.HtmlDecode(await adminClient.GetStringAsync("/Admin/Edicion"));
        Assert.Contains("Crear nuevo", edicionIndexHtml);
        Assert.Contains("Editar", edicionIndexHtml);
        Assert.Contains("Detalles", edicionIndexHtml);
        Assert.Contains("Eliminar (baja lógica)", edicionIndexHtml);
        Assert.Contains("Estatus", edicionIndexHtml);
        Assert.DoesNotContain("Navigation", edicionIndexHtml);
        Assert.DoesNotContain("Creado por", edicionIndexHtml);

        var libroDetailsHtml = WebUtility.HtmlDecode(await adminClient.GetStringAsync("/Admin/Libro/Details/1"));
        Assert.Contains("Creado por", libroDetailsHtml);
        Assert.Contains("cesar_deluna", libroDetailsHtml);
    }
}
