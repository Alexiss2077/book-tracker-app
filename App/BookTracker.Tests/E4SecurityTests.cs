using System.Net;
using System.Security.Claims;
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
using OtpNet;

namespace BookTracker.Tests;

public class E4SecurityTests
{
    private static WebApplicationFactory<Program> CreateFactory(
        string engine = HotSwapOptions.PostgresEngine,
        int loginRateLimitPerMinute = 100)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["active_engine"] = engine,
                    ["Security:LoginRateLimitPerMinute"] = loginRateLimitPerMinute.ToString()
                });
            });
        });
    }

    private static HttpClient CreateHttpsClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string ExtractAntiForgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);
        Assert.True(match.Success, "No se encontró el token antiforgery __RequestVerificationToken en el formulario.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static string? ExtractHiddenInput(string html, string name)
    {
        var match = Regex.Match(
            html,
            $@"name=""{Regex.Escape(name)}""[^>]*value=""([^""]*)""",
            RegexOptions.IgnoreCase);
        return match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;
    }

    private static async Task CleanupUserAsync(IServiceProvider rootServices, string username)
    {
        using var scope = rootServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

        var user = await db.Usuario
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NombreUsuario == username);

        if (user is null)
        {
            return;
        }

        var uid = user.IdUsuario;

        var auditIds = await db.AuditoriaTransaccion
            .IgnoreQueryFilters()
            .Where(a => a.IdUsuario == uid || a.CreadoPor == uid || (a.NombreTabla == "usuario" && a.IdRegistroAfectado == uid))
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
            .Where(m => m.IdUsuario == uid)
            .Select(m => m.IdMetodo2fa)
            .ToListAsync();

        await db.BitacoraAcceso.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.BloqueoCuenta.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.TokenRecuperacion.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        if (metodoIds.Count > 0)
        {
            await db.CodigoRespaldo2fa.IgnoreQueryFilters().Where(x => metodoIds.Contains(x.IdMetodo2fa)).ExecuteDeleteAsync();
        }
        await db.Metodo2fa.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.SesionUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.DispositivoUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.ConsentimientoPrivacidad.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.PreferenciaUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.HistorialCredencial.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.CredencialUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.PerfilUsuario.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.UsuarioRol.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
        await db.Usuario.IgnoreQueryFilters().Where(x => x.IdUsuario == uid).ExecuteDeleteAsync();
    }

    private sealed class ReaderWithNotesClaimHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public ReaderWithNotesClaimHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder) : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Actor", out var rawActor) ||
                !long.TryParse(rawActor, out var actorId))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, actorId.ToString()),
                new(ClaimTypes.Name, $"soporte_{actorId}"),
                new(ClaimTypes.Role, "SOPORTE_TECNICO"),
                new("bt:session_hash", "test-session-isolation-marker"),
                new("permiso", "LEC_GESTION_NOTAS")
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestSupportScheme"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "TestSupportScheme")));
        }
    }

    [Fact]
    public void CryptoService_EnforcesArgon2idParams_RehashesBcrypt_AndEncryptsTotpAesGcm()
    {
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Security:TotpKey"] = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray())
            })
            .Build();

        var crypto = new CryptoService(cfg);

        var argonHash = crypto.HashArgon2id("BookTracker#2026Strong");
        Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=4$", argonHash);
        var parts = argonHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(5, parts.Length);
        // Sal de 16 bytes en Base64 sin relleno = 22 caracteres
        Assert.Equal(22, parts[3].Length);
        Assert.True(crypto.VerifyPassword(argonHash, "BookTracker#2026Strong", out var argonRehash));
        Assert.False(argonRehash);

        var bcryptHash = BCrypt.Net.BCrypt.HashPassword("LegacyPass#2026!", workFactor: 12);
        Assert.True(crypto.VerifyPassword(bcryptHash, "LegacyPass#2026!", out var bcryptRehash));
        Assert.True(bcryptRehash);

        const string secretBase32 = "JBSWY3DPEHPK3PXP";
        var encrypted = crypto.EncryptTotpSecret(secretBase32);
        Assert.StartsWith("aes256gcm:v1:", encrypted);
        Assert.DoesNotContain(secretBase32, encrypted);
        Assert.True(crypto.TryDecryptTotpSecret(encrypted, out var decrypted));
        Assert.Equal(secretBase32, decrypted);
        Assert.False(crypto.TryDecryptTotpSecret(encrypted[..^2] + "AA", out _));
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task Register_RequiresClickwrap_EnforcesPolicy_AndPersistsConsentAndCredencial(string engine)
    {
        await using var factory = CreateFactory(engine);
        var client = CreateHttpsClient(factory);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"e4reg_{suffix}";
        var email = $"{username}@booktracker.local";

        try
        {
            var regPage = await client.GetAsync("/Security/Register");
            Assert.Equal(HttpStatusCode.OK, regPage.StatusCode);
            var regHtml = await regPage.Content.ReadAsStringAsync();
            var token = ExtractAntiForgeryToken(regHtml);

            // Sin clickwrap debe rechazarse
            var noClickwrap = await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["NombreUsuario"] = username,
                ["Correo"] = email,
                ["Nombre"] = "Prueba",
                ["ApellidoPaterno"] = "Registro",
                ["Contrasena"] = "BookTracker#2026",
                ["ConfirmarContrasena"] = "BookTracker#2026",
                ["AceptaAvisoPrivacidad"] = "false",
                ["AceptaEula"] = "false"
            }));
            Assert.Equal(HttpStatusCode.OK, noClickwrap.StatusCode);
            var noClickHtml = await noClickwrap.Content.ReadAsStringAsync();
            Assert.Contains("Aviso de Privacidad", noClickHtml);

            // Contraseña débil debe rechazarse
            token = ExtractAntiForgeryToken(noClickHtml);
            var weakPass = await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["NombreUsuario"] = username,
                ["Correo"] = email,
                ["Nombre"] = "Prueba",
                ["ApellidoPaterno"] = "Registro",
                ["Contrasena"] = "corta123",
                ["ConfirmarContrasena"] = "corta123",
                ["AceptaAvisoPrivacidad"] = "true",
                ["AceptaEula"] = "true"
            }));
            Assert.Equal(HttpStatusCode.OK, weakPass.StatusCode);
            token = ExtractAntiForgeryToken(await weakPass.Content.ReadAsStringAsync());

            // Registro completo válido
            var validResp = await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token,
                ["NombreUsuario"] = username,
                ["Correo"] = email,
                ["Nombre"] = "Prueba",
                ["ApellidoPaterno"] = "Registro",
                ["Contrasena"] = "BookTracker#2026!",
                ["ConfirmarContrasena"] = "BookTracker#2026!",
                ["AceptaAvisoPrivacidad"] = "true",
                ["AceptaEula"] = "true"
            }));
            Assert.Equal(HttpStatusCode.Redirect, validResp.StatusCode);
            Assert.Equal("/Security/Login", validResp.Headers.Location?.OriginalString);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var user = await db.Usuario.FirstOrDefaultAsync(u => u.NombreUsuario == username);
            Assert.NotNull(user);

            var cred = await db.CredencialUsuario.FirstOrDefaultAsync(c => c.IdUsuario == user!.IdUsuario);
            Assert.NotNull(cred);
            Assert.Equal("argon2id", cred!.AlgoritmoHash);
            Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=4$", cred.HashContrasena);

            var histCount = await db.HistorialCredencial.CountAsync(h => h.IdUsuario == user.IdUsuario);
            Assert.Equal(1, histCount);

            var consent = await db.ConsentimientoPrivacidad.FirstOrDefaultAsync(c => c.IdUsuario == user.IdUsuario);
            Assert.NotNull(consent);
            Assert.False(string.IsNullOrWhiteSpace(consent!.IpAceptacion));
        }
        finally
        {
            await CleanupUserAsync(factory.Services, username);
        }
    }

    [Fact]
    public async Task Login_AntiEnumeration_BcryptRehash_Lockout5Failures_CookieFlags_AndLogout()
    {
        await using var factory = CreateFactory();
        var client = CreateHttpsClient(factory);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"e4log_{suffix}";
        var email = $"{username}@booktracker.local";
        const string validPass = "BookTracker#Login2026!";

        try
        {
            // Registrar usuario vía UI
            var regHtml = await client.GetStringAsync("/Security/Register");
            var regResp = await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(regHtml),
                ["NombreUsuario"] = username,
                ["Correo"] = email,
                ["Nombre"] = "Login",
                ["ApellidoPaterno"] = "Tester",
                ["Contrasena"] = validPass,
                ["ConfirmarContrasena"] = validPass,
                ["AceptaAvisoPrivacidad"] = "true",
                ["AceptaEula"] = "true"
            }));
            Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);

            // Reemplazar hash por bcrypt $2b$12$ para probar migración transparente a Argon2id
            long userId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var user = await db.Usuario.FirstAsync(u => u.NombreUsuario == username);
                userId = user.IdUsuario;
                var cred = await db.CredencialUsuario.FirstAsync(c => c.IdUsuario == userId);
                cred.HashContrasena = BCrypt.Net.BCrypt.HashPassword(validPass, workFactor: 12);
                cred.AlgoritmoHash = "bcrypt";
                cred.CostoHash = 12;
                await db.SaveChangesAsync();
            }

            // Anti-enumeración: usuario inexistente vs contraseña incorrecta devuelven exactamente el mismo mensaje
            var loginPageHtml = await client.GetStringAsync("/Security/Login");
            var unknownResp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(loginPageHtml),
                ["CorreoOUsuario"] = $"noexiste_{suffix}@booktracker.local",
                ["Contrasena"] = "Wrong#Pass2026"
            }));
            var unknownHtml = WebUtility.HtmlDecode(await unknownResp.Content.ReadAsStringAsync());
            Assert.Contains(SecurityService.GenericLoginError, unknownHtml);

            // 5 intentos fallidos consecutivos disparan bloqueo_cuenta
            string? lastErrorHtml = null;
            for (var i = 0; i < 5; i++)
            {
                var html = i == 0 ? unknownHtml : lastErrorHtml!;
                var badResp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = ExtractAntiForgeryToken(html),
                    ["CorreoOUsuario"] = username,
                    ["Contrasena"] = $"WrongAttempt#{i}"
                }));
                Assert.Equal(HttpStatusCode.OK, badResp.StatusCode);
                lastErrorHtml = WebUtility.HtmlDecode(await badResp.Content.ReadAsStringAsync());
                Assert.Contains(SecurityService.GenericLoginError, lastErrorHtml);
            }

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var lockRow = await db.BloqueoCuenta.FirstOrDefaultAsync(b => b.IdUsuario == userId);
                Assert.NotNull(lockRow);
                Assert.Equal("TEMPORAL", lockRow!.TipoBloqueo);
            }

            // Con bloqueo activo, incluso la contraseña correcta falla
            var lockedLogin = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(lastErrorHtml!),
                ["CorreoOUsuario"] = username,
                ["Contrasena"] = validPass
            }));
            Assert.Equal(HttpStatusCode.OK, lockedLogin.StatusCode);
            var lockedHtml = WebUtility.HtmlDecode(await lockedLogin.Content.ReadAsStringAsync());
            Assert.Contains(SecurityService.GenericLoginError, lockedHtml);

            // Desbloquear manualmente en BD para probar login exitoso + rehash + cookie + logout
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                await db.BloqueoCuenta
                    .Where(b => b.IdUsuario == userId)
                    .ExecuteUpdateAsync(s => s.SetProperty(b => b.FechaDesbloqueo, DateTime.UtcNow.AddMinutes(-1)));
            }

            var okResp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(lockedHtml),
                ["CorreoOUsuario"] = username,
                ["Contrasena"] = validPass
            }));
            Assert.Equal(HttpStatusCode.Redirect, okResp.StatusCode);
            Assert.Equal("/", okResp.Headers.Location?.OriginalString);

            var setCookies = okResp.Headers.GetValues("Set-Cookie").ToList();
            var sessionCookie = Assert.Single(setCookies, c => c.Contains("BookTracker.Session="));
            Assert.Contains("httponly", sessionCookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("secure", sessionCookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("samesite=strict", sessionCookie, StringComparison.OrdinalIgnoreCase);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var cred = await db.CredencialUsuario.FirstAsync(c => c.IdUsuario == userId);
                Assert.Equal("argon2id", cred.AlgoritmoHash);
                Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=4$", cred.HashContrasena);

                var activeSession = await db.SesionUsuario.FirstOrDefaultAsync(s => s.IdUsuario == userId);
                Assert.NotNull(activeSession);
                Assert.Equal(64, activeSession!.HashToken.Length);

                Assert.True(await db.DispositivoUsuario.AnyAsync(d => d.IdUsuario == userId));
                Assert.True(await db.BitacoraAcceso.AnyAsync(b => b.IdUsuario == userId && b.Resultado == "EXITOSO"));
            }

            // Endpoint autenticado responde 200 OK con la cookie vigente
            var twoFactorPage = await client.GetAsync("/Security/TwoFactor");
            Assert.Equal(HttpStatusCode.OK, twoFactorPage.StatusCode);
            var twoFactorHtml = await twoFactorPage.Content.ReadAsStringAsync();

            // Logout revoca la sesión en BD e invalida la cookie
            var logoutResp = await client.PostAsync("/Security/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(twoFactorHtml)
            }));
            Assert.Equal(HttpStatusCode.Redirect, logoutResp.StatusCode);

            var afterLogout = await client.GetAsync("/Security/TwoFactor");
            Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
            Assert.Contains("/Security/Login", afterLogout.Headers.Location?.OriginalString);
        }
        finally
        {
            await CleanupUserAsync(factory.Services, username);
        }
    }

    [Fact]
    public async Task TwoFactor_TotpAndSingleUseBackupCodes_CompleteAuthenticationFlow()
    {
        await using var factory = CreateFactory();
        var client = CreateHttpsClient(factory);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"e4tfa_{suffix}";
        var email = $"{username}@booktracker.local";
        const string pass = "BookTracker#2fa2026!";

        try
        {
            var regHtml = await client.GetStringAsync("/Security/Register");
            await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(regHtml),
                ["NombreUsuario"] = username,
                ["Correo"] = email,
                ["Nombre"] = "TwoFa",
                ["ApellidoPaterno"] = "Tester",
                ["Contrasena"] = pass,
                ["ConfirmarContrasena"] = pass,
                ["AceptaAvisoPrivacidad"] = "true",
                ["AceptaEula"] = "true"
            }));

            var loginHtml = await client.GetStringAsync("/Security/Login");
            var loginResp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(loginHtml),
                ["CorreoOUsuario"] = username,
                ["Contrasena"] = pass
            }));
            Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);

            var tfaHtml = await client.GetStringAsync("/Security/TwoFactor");
            var secretBase32 = ExtractHiddenInput(tfaHtml, "SecretBase32");
            Assert.False(string.IsNullOrWhiteSpace(secretBase32));

            var totp = new Totp(Base32Encoding.ToBytes(secretBase32!));
            var enrollResp = await client.PostAsync("/Security/TwoFactor", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(tfaHtml),
                ["SecretBase32"] = secretBase32!,
                ["CodigoVerificacion"] = totp.ComputeTotp()
            }));
            Assert.Equal(HttpStatusCode.OK, enrollResp.StatusCode);
            var enrolledHtml = await enrollResp.Content.ReadAsStringAsync();

            // Extraer uno de los 8 códigos de respaldo generados
            var backupMatch = Regex.Match(enrolledHtml, @"<div class=""col-6 col-md-3""><code>([^<]+)</code></div>");
            Assert.True(backupMatch.Success, "No se generaron códigos de respaldo visibles en la confirmación 2FA.");
            var firstBackupCode = WebUtility.HtmlDecode(backupMatch.Groups[1].Value).Trim();

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var uid = await db.Usuario.Where(u => u.NombreUsuario == username).Select(u => u.IdUsuario).FirstAsync();
                var m2fa = await db.Metodo2fa.FirstOrDefaultAsync(m => m.IdUsuario == uid && m.Confirmado);
                Assert.NotNull(m2fa);
                Assert.StartsWith("aes256gcm:v1:", m2fa!.SecretoCifrado);
                Assert.Equal(8, await db.CodigoRespaldo2fa.CountAsync(c => c.IdMetodo2fa == m2fa.IdMetodo2fa));
            }

            // Cerrar sesión y volver a iniciar para verificar flujo Pending2fa -> Verify2fa
            await client.PostAsync("/Security/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(enrolledHtml)
            }));

            var login2Html = await client.GetStringAsync("/Security/Login");
            var login2Resp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(login2Html),
                ["CorreoOUsuario"] = username,
                ["Contrasena"] = pass
            }));
            Assert.Equal(HttpStatusCode.Redirect, login2Resp.StatusCode);
            Assert.Contains("/Security/Verify2fa", login2Resp.Headers.Location?.OriginalString);

            var verifyPageHtml = await client.GetStringAsync(login2Resp.Headers.Location!);
            var verifyResp = await client.PostAsync("/Security/Verify2fa", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(verifyPageHtml),
                ["Codigo"] = firstBackupCode
            }));
            Assert.Equal(HttpStatusCode.Redirect, verifyResp.StatusCode);
            Assert.Equal("/", verifyResp.Headers.Location?.OriginalString);

            // Comprobar que el código de respaldo quedó marcado como usado y no es reutilizable
            var afterBackupPage = await client.GetStringAsync("/Security/TwoFactor");
            await client.PostAsync("/Security/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(afterBackupPage)
            }));

            var login3Html = await client.GetStringAsync("/Security/Login");
            var login3Resp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(login3Html),
                ["CorreoOUsuario"] = username,
                ["Contrasena"] = pass
            }));
            var verify3Html = await client.GetStringAsync(login3Resp.Headers.Location!);
            var replayResp = await client.PostAsync("/Security/Verify2fa", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(verify3Html),
                ["Codigo"] = firstBackupCode
            }));
            Assert.Equal(HttpStatusCode.OK, replayResp.StatusCode);
            var replayHtml = WebUtility.HtmlDecode(await replayResp.Content.ReadAsStringAsync());
            Assert.Contains("inválido", replayHtml, StringComparison.OrdinalIgnoreCase);

            // Completar ahora con código TOTP válido
            var verifyTotpResp = await client.PostAsync("/Security/Verify2fa", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(replayHtml),
                ["Codigo"] = totp.ComputeTotp()
            }));
            Assert.Equal(HttpStatusCode.Redirect, verifyTotpResp.StatusCode);
            Assert.Equal("/", verifyTotpResp.Headers.Location?.OriginalString);
        }
        finally
        {
            await CleanupUserAsync(factory.Services, username);
        }
    }

    [Fact]
    public async Task PasswordRecovery_StoresSha256Token_BlocksReuse_AndInvalidatesSessions()
    {
        await using var factory = CreateFactory();
        var client = CreateHttpsClient(factory);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"e4rec_{suffix}";
        var email = $"{username}@booktracker.local";
        const string pass1 = "BookTracker#Rec1!";
        const string pass2 = "BookTracker#Rec2!";

        try
        {
            var regHtml = await client.GetStringAsync("/Security/Register");
            await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(regHtml),
                ["NombreUsuario"] = username,
                ["Correo"] = email,
                ["Nombre"] = "Recovery",
                ["ApellidoPaterno"] = "Tester",
                ["Contrasena"] = pass1,
                ["ConfirmarContrasena"] = pass1,
                ["AceptaAvisoPrivacidad"] = "true",
                ["AceptaEula"] = "true"
            }));

            // Abrir una sesión activa antes de restablecer contraseña
            var loginHtml = await client.GetStringAsync("/Security/Login");
            var loginResp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(loginHtml),
                ["CorreoOUsuario"] = username,
                ["Contrasena"] = pass1
            }));
            Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);

            // Solicitar recuperación
            var forgotHtml = await client.GetStringAsync("/Security/ForgotPassword");
            var forgotResp = await client.PostAsync("/Security/ForgotPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(forgotHtml),
                ["Correo"] = email
            }));
            Assert.Equal(HttpStatusCode.Redirect, forgotResp.StatusCode);

            var outbox = factory.Services.GetRequiredService<ISimulatedEmailService>().GetOutboxSnapshot();
            var mail = outbox.LastOrDefault(m => m.To == email);
            Assert.NotNull(mail);
            var tokenMatch = Regex.Match(mail!.Body, @":\s*([A-Za-z0-9_-]{20,})");
            Assert.True(tokenMatch.Success);
            var rawToken = tokenMatch.Groups[1].Value;

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var crypto = scope.ServiceProvider.GetRequiredService<ICryptoService>();
                var uid = await db.Usuario.Where(u => u.NombreUsuario == username).Select(u => u.IdUsuario).FirstAsync();
                var tokenRow = await db.TokenRecuperacion.FirstOrDefaultAsync(t => t.IdUsuario == uid);
                Assert.NotNull(tokenRow);
                Assert.NotEqual(rawToken, tokenRow!.HashToken);
                Assert.Equal(crypto.ComputeSha256Hex(rawToken), tokenRow.HashToken);
            }

            // Reutilizar pass1 debe rechazarse por historial_credencial
            var resetPageHtml = await client.GetStringAsync($"/Security/ResetPassword?token={Uri.EscapeDataString(rawToken)}");
            var reuseResp = await client.PostAsync("/Security/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(resetPageHtml),
                ["Token"] = rawToken,
                ["NuevaContrasena"] = pass1,
                ["ConfirmarContrasena"] = pass1
            }));
            Assert.Equal(HttpStatusCode.OK, reuseResp.StatusCode);
            Assert.Contains("reutilizar", await reuseResp.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

            // Contraseña nueva válida debe aplicar y revocar sesiones activas
            var resetOkResp = await client.PostAsync("/Security/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(resetPageHtml),
                ["Token"] = rawToken,
                ["NuevaContrasena"] = pass2,
                ["ConfirmarContrasena"] = pass2
            }));
            Assert.Equal(HttpStatusCode.Redirect, resetOkResp.StatusCode);

            // La sesión previa fue revocada tras el cambio de contraseña
            var staleCookieCheck = await client.GetAsync("/Security/TwoFactor");
            Assert.Equal(HttpStatusCode.Redirect, staleCookieCheck.StatusCode);
            Assert.Contains("/Security/Login", staleCookieCheck.Headers.Location?.OriginalString);

            // Reutilizar el mismo token de recuperación debe fallar
            var freshResetHtml = await client.GetStringAsync($"/Security/ResetPassword?token={Uri.EscapeDataString(rawToken)}");
            var replayTokenResp = await client.PostAsync("/Security/ResetPassword", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(freshResetHtml),
                ["Token"] = rawToken,
                ["NuevaContrasena"] = "BookTracker#Rec3!",
                ["ConfirmarContrasena"] = "BookTracker#Rec3!"
            }));
            Assert.Equal(HttpStatusCode.OK, replayTokenResp.StatusCode);
            Assert.Contains("inválido", WebUtility.HtmlDecode(await replayTokenResp.Content.ReadAsStringAsync()), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await CleanupUserAsync(factory.Services, username);
        }
    }

    [Fact]
    public async Task RbacAndIsolation_BlocksCredentialsHotSwap_AndForeignPrivateNotes_ForSupportOrStandardRoles()
    {
        await using var factory = CreateFactory();
        var client = CreateHttpsClient(factory);
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var username = $"e4std_{suffix}";
        const string pass = "BookTracker#Std2026!";

        // Seleccionar una nota privada existente cuyo propietario no sea el usuario estándar ni el actor soporte
        long privateNoteId;
        long noteOwnerId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            var privateNote = await db.Nota
                .Include(n => n.IdCicloLecturaNavigation)
                    .ThenInclude(c => c.IdEjemplarUsuarioNavigation)
                .FirstOrDefaultAsync(n => n.EsPrivada);
            Assert.NotNull(privateNote);
            privateNoteId = privateNote!.IdNota;
            noteOwnerId = privateNote.IdCicloLecturaNavigation.IdEjemplarUsuarioNavigation.IdUsuario;
        }

        try
        {
            // Usuario lector estándar registrado por UI -> 403 en CredencialUsuario y HotSwap
            var regHtml = await client.GetStringAsync("/Security/Register");
            await client.PostAsync("/Security/Register", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(regHtml),
                ["NombreUsuario"] = username,
                ["Correo"] = $"{username}@booktracker.local",
                ["Nombre"] = "Lector",
                ["ApellidoPaterno"] = "Estandar",
                ["Contrasena"] = pass,
                ["ConfirmarContrasena"] = pass,
                ["AceptaAvisoPrivacidad"] = "true",
                ["AceptaEula"] = "true"
            }));

            var loginHtml = await client.GetStringAsync("/Security/Login");
            var loginResp = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = ExtractAntiForgeryToken(loginHtml),
                ["CorreoOUsuario"] = username,
                ["Contrasena"] = pass
            }));
            Assert.Equal(HttpStatusCode.Redirect, loginResp.StatusCode);

            var credResp = await client.GetAsync("/Admin/CredencialUsuario");
            Assert.Equal(HttpStatusCode.Redirect, credResp.StatusCode);
            Assert.Contains("/Security/AccessDenied", credResp.Headers.Location?.OriginalString);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(credResp.Headers.Location!)).StatusCode);

            var hotSwapResp = await client.GetAsync("/Admin/HotSwap");
            Assert.Equal(HttpStatusCode.Redirect, hotSwapResp.StatusCode);
            Assert.Contains("/Security/AccessDenied", hotSwapResp.Headers.Location?.OriginalString);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(hotSwapResp.Headers.Location!)).StatusCode);
        }
        finally
        {
            await CleanupUserAsync(factory.Services, username);
        }

        // Rol de soporte con permiso LEC_GESTION_NOTAS sigue sin acceder a credenciales ni a notas privadas ajenas
        await using var supportFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestSupportScheme";
                    options.DefaultChallengeScheme = "TestSupportScheme";
                    options.DefaultForbidScheme = "TestSupportScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, ReaderWithNotesClaimHandler>("TestSupportScheme", _ => { });
            });
        });

        var supportClient = CreateHttpsClient(supportFactory);
        var foreignSupportActor = noteOwnerId == 2 ? 3 : 2;
        supportClient.DefaultRequestHeaders.Add("X-Test-Actor", foreignSupportActor.ToString());

        Assert.Equal(HttpStatusCode.Forbidden, (await supportClient.GetAsync("/Admin/CredencialUsuario")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await supportClient.GetAsync($"/Admin/Nota/Details/{privateNoteId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await supportClient.GetAsync($"/Admin/Nota/Edit/{privateNoteId}")).StatusCode);
    }

    [Fact]
    public async Task Hardening_SecurityHeaders_And_IpRateLimit_AreEnforced()
    {
        await using var factory = CreateFactory(loginRateLimitPerMinute: 3);
        var client = CreateHttpsClient(factory);

        var homeResp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeResp.StatusCode);
        Assert.True(homeResp.Headers.TryGetValues("X-Content-Type-Options", out var nosniff) && nosniff.Contains("nosniff"));
        Assert.True(homeResp.Headers.TryGetValues("X-Frame-Options", out var xfo) && xfo.Contains("DENY"));
        Assert.True(homeResp.Headers.Contains("Content-Security-Policy"));
        Assert.True(homeResp.Headers.Contains("Referrer-Policy"));

        var loginHtml = await client.GetStringAsync("/Security/Login");
        var afToken = ExtractAntiForgeryToken(loginHtml);

        for (var i = 0; i < 3; i++)
        {
            var r = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = afToken,
                ["CorreoOUsuario"] = "nobody@booktracker.local",
                ["Contrasena"] = "RateLimit#1"
            }));
            Assert.NotEqual(HttpStatusCode.TooManyRequests, r.StatusCode);
        }

        var limited = await client.PostAsync("/Security/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = afToken,
            ["CorreoOUsuario"] = "nobody@booktracker.local",
            ["Contrasena"] = "RateLimit#4"
        }));
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }
}
