using System.Data.Common;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Data.Interceptors;
using BookTracker.Web.Models;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookTracker.Tests;

public class E2CoreAndHotSwapTests
{
    private sealed class FixedClock : IClock
    {
        public FixedClock(DateTime utcNow) => UtcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
        public DateTime UtcNow { get; set; }
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public long? UserId { get; init; } = 2L;
        public string? UserName { get; init; } = "gabriela_deleon";
        public string? IpAddress { get; init; } = "127.0.0.1";
        public bool IsAuthenticated => UserId.HasValue;
    }

    private sealed class SqlCaptureInterceptor : DbCommandInterceptor
    {
        public List<string> Commands { get; } = new();

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            Commands.Add(command.CommandText);
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> NonQueryExecuting(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        {
            Commands.Add(command.CommandText);
            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string HeaderPermission = "X-Test-Permission";
        public const string HeaderUser = "X-Test-User";

        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder) : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(HeaderUser, out var userValues))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, "1"),
                new(ClaimTypes.Name, userValues.ToString())
            };

            if (Request.Headers.TryGetValue(HeaderPermission, out var permValues) && !string.IsNullOrWhiteSpace(permValues))
            {
                claims.Add(new Claim("permiso", permValues.ToString()));
            }

            var identity = new ClaimsIdentity(claims, "TestScheme");
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, "TestScheme");
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private static IConfiguration LoadConfiguration() =>
        new ConfigurationBuilder()
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

    private static BookTrackerContext CreateContext(string engine, SqlCaptureInterceptor sqlCapture, IClock clock, ICurrentUser currentUser)
    {
        var config = LoadConfiguration();
        var connKey = engine == HotSwapOptions.PostgresEngine ? "Postgres" : "SqlServer";
        var connStr = config.GetConnectionString(connKey)
            ?? throw new InvalidOperationException($"Falta ConnectionStrings:{connKey} en UserSecrets/Env para pruebas.");

        var auditInterceptor = new AuditSaveChangesInterceptor(currentUser, clock);
        var builder = new DbContextOptionsBuilder<BookTrackerContext>();

        if (engine == HotSwapOptions.PostgresEngine)
        {
            builder.UseNpgsql(connStr);
        }
        else
        {
            builder.UseSqlServer(connStr);
        }

        builder.AddInterceptors(auditInterceptor, sqlCapture);
        return new BookTrackerContext(builder.Options);
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task Interceptor_SoftDeletesWithoutSqlDelete_WritesAudit_AndMasksSecrets(string engine)
    {
        var clock = new FixedClock(new DateTime(2026, 11, 26, 23, 30, 0, DateTimeKind.Utc));
        var actor = new FakeCurrentUser();
        var sqlCapture = new SqlCaptureInterceptor();

        await using var ctx = CreateContext(engine, sqlCapture, clock, actor);
        await using var tx = await ctx.Database.BeginTransactionAsync();

        // 1. Insertar entidad de prueba
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..8];
        var genero = new Genero
        {
            NombreGenero = $"E2Test_{uniqueSuffix}",
            Descripcion = "Prueba interceptor E2"
        };

        ctx.Genero.Add(genero);
        await ctx.SaveChangesAsync();

        Assert.True(genero.IdGenero > 0);
        Assert.Equal("ACTIVO", genero.Estatus);
        Assert.Equal(2L, genero.CreadoPor);
        Assert.Equal(clock.UtcNow, genero.FechaCreacion);

        // 2. Modificar entidad
        clock.UtcNow = clock.UtcNow.AddMinutes(5);
        genero.Descripcion = "Actualizada en E2";
        await ctx.SaveChangesAsync();

        Assert.Equal(2L, genero.ModificadoPor);
        Assert.Equal(clock.UtcNow, genero.FechaModificacion);

        // 3. Probar enmascaramiento de secretos en auditoría (ej. credencial_usuario)
        var credencial = await ctx.CredencialUsuario.FirstAsync();
        credencial.HashContrasena = "$argon2id$v=19$m=65536,t=3,p=4$saltsaltsaltsalt$fakehashfakehashfakehash";
        await ctx.SaveChangesAsync();

        var maskedAudit = await ctx.AuditoriaDetalleCambio
            .Where(d => d.NombreColumna == "hash_contrasena")
            .OrderByDescending(d => d.IdAuditoriaDetalleCambio)
            .FirstOrDefaultAsync();

        Assert.NotNull(maskedAudit);
        Assert.Equal(AuditSaveChangesInterceptor.RedactedPlaceholder, maskedAudit.ValorAnterior);
        Assert.Equal(AuditSaveChangesInterceptor.RedactedPlaceholder, maskedAudit.ValorNuevo);

        // 4. Remove -> debe convertirse en UPDATE estatus = INACTIVO (cero DELETE SQL)
        clock.UtcNow = clock.UtcNow.AddMinutes(5);
        ctx.Genero.Remove(genero);
        await ctx.SaveChangesAsync();

        Assert.DoesNotContain(sqlCapture.Commands, sql =>
            sql.Contains("DELETE ", StringComparison.OrdinalIgnoreCase));

        // Filtro global oculta el registro INACTIVO
        var visible = await ctx.Genero.AnyAsync(g => g.IdGenero == genero.IdGenero);
        Assert.False(visible);

        // IgnoreQueryFilters lo recupera para auditoría/ARCO
        var deletedRow = await ctx.Genero.IgnoreQueryFilters().SingleAsync(g => g.IdGenero == genero.IdGenero);
        Assert.Equal("INACTIVO", deletedRow.Estatus);
        Assert.Equal(2L, deletedRow.EliminadoPor);
        Assert.Equal(clock.UtcNow, deletedRow.FechaEliminacion);

        // Verificar que auditoria_transaccion escribió INSERT, UPDATE y BAJA_LOGICA
        var ops = await ctx.AuditoriaTransaccion
            .Where(a => a.NombreTabla == "genero" && a.IdRegistroAfectado == genero.IdGenero)
            .Select(a => a.TipoOperacion)
            .ToListAsync();

        Assert.Contains("INSERT", ops);
        Assert.Contains("UPDATE", ops);
        Assert.Contains("BAJA_LOGICA", ops);

        await tx.RollbackAsync();
    }

    [Fact]
    public async Task SameLinqQueries_ReturnIdenticalCounts_OnPostgresAndSqlServer()
    {
        var clock = new FixedClock(DateTime.UtcNow);
        var actor = new FakeCurrentUser();

        await using var pg = CreateContext(HotSwapOptions.PostgresEngine, new SqlCaptureInterceptor(), clock, actor);
        await using var ss = CreateContext(HotSwapOptions.SqlServerEngine, new SqlCaptureInterceptor(), clock, actor);

        Assert.Equal(await pg.Usuario.CountAsync(), await ss.Usuario.CountAsync());
        Assert.Equal(await pg.Rol.CountAsync(), await ss.Rol.CountAsync());
        Assert.Equal(await pg.Permiso.CountAsync(), await ss.Permiso.CountAsync());
        Assert.Equal(await pg.Libro.CountAsync(), await ss.Libro.CountAsync());
        Assert.Equal(await pg.Autor.CountAsync(), await ss.Autor.CountAsync());
        Assert.Equal(await pg.Genero.CountAsync(), await ss.Genero.CountAsync());
        Assert.Equal(await pg.EjemplarUsuario.CountAsync(), await ss.EjemplarUsuario.CountAsync());
        Assert.Equal(await pg.SesionLectura.CountAsync(), await ss.SesionLectura.CountAsync());
    }

    [Fact]
    public async Task HotSwapService_VerifiesParity_AndSwitchesProviderPerScope()
    {
        await using var factory = new WebApplicationFactory<Program>();

        string initialProvider;
        using (var scope = factory.Services.CreateScope())
        {
            var monitor = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<HotSwapOptions>>();
            initialProvider = monitor.CurrentValue.NormalizedActiveProvider;

            var hotSwap = scope.ServiceProvider.GetRequiredService<IHotSwapService>();
            var parity = await hotSwap.VerifyParityAsync();

            Assert.True(parity.IsParityValid, string.Join(" | ", parity.Issues));
            Assert.Equal(100, parity.Postgres.TableCount);
            Assert.Equal(432, parity.Postgres.ForeignKeyCount);
            Assert.Equal(140, parity.Postgres.BusinessIndexCount);
            Assert.Equal(100, parity.SqlServer.TableCount);
            Assert.Equal(432, parity.SqlServer.ForeignKeyCount);
            Assert.Equal(140, parity.SqlServer.BusinessIndexCount);
        }

        var target = initialProvider == HotSwapOptions.PostgresEngine
            ? HotSwapOptions.SqlServerEngine
            : HotSwapOptions.PostgresEngine;

        try
        {
            using (var scope = factory.Services.CreateScope())
            {
                var hotSwap = scope.ServiceProvider.GetRequiredService<IHotSwapService>();
                var swResult = await hotSwap.SwitchEngineAsync(target);
                Assert.True(swResult.Success, swResult.Message);
            }

            // En una nueva resolución de alcance, el DbContext debe usar el nuevo proveedor
            using (var scope2 = factory.Services.CreateScope())
            {
                var db = scope2.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var expectedProvider = target == HotSwapOptions.PostgresEngine
                    ? "Npgsql.EntityFrameworkCore.PostgreSQL"
                    : "Microsoft.EntityFrameworkCore.SqlServer";

                Assert.Equal(expectedProvider, db.Database.ProviderName);
                Assert.Equal(20, await db.Usuario.CountAsync());
            }
        }
        finally
        {
            // Restaurar siempre el motor original (postgresql)
            using var restoreScope = factory.Services.CreateScope();
            var restoreHotSwap = restoreScope.ServiceProvider.GetRequiredService<IHotSwapService>();
            await restoreHotSwap.SwitchEngineAsync(initialProvider);
        }
    }

    [Fact]
    public async Task AdminHotSwapEndpoint_RequiresPermission_AndShowsExplicitWarnings()
    {
        await using var baseFactory = new WebApplicationFactory<Program>();
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestScheme";
                    options.DefaultChallengeScheme = "TestScheme";
                    options.DefaultForbidScheme = "TestScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestScheme", _ => { });
            });
        });

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // 1. Sin autenticación -> bloqueado (redirect o 401/403)
        var unauthResponse = await client.GetAsync("/Admin/HotSwap");
        Assert.NotEqual(HttpStatusCode.OK, unauthResponse.StatusCode);

        // 2. Autenticado sin permiso SEC_GESTION_USUARIOS -> 403 Forbidden
        using var noPermReq = new HttpRequestMessage(HttpMethod.Get, "/Admin/HotSwap");
        noPermReq.Headers.Add(TestAuthHandler.HeaderUser, "lector_normal");
        var noPermResp = await client.SendAsync(noPermReq);
        Assert.Equal(HttpStatusCode.Forbidden, noPermResp.StatusCode);

        // 3. Autenticado con permiso SEC_GESTION_USUARIOS -> 200 OK con advertencias obligatorias
        using var okReq = new HttpRequestMessage(HttpMethod.Get, "/Admin/HotSwap");
        okReq.Headers.Add(TestAuthHandler.HeaderUser, "cesar_deluna");
        okReq.Headers.Add(TestAuthHandler.HeaderPermission, "SEC_GESTION_USUARIOS");
        var okResp = await client.SendAsync(okReq);
        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);

        var html = await okResp.Content.ReadAsStringAsync();
        Assert.Contains("bases independientes sin replicaci", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("sesiones activas", html, StringComparison.OrdinalIgnoreCase);
    }
}
