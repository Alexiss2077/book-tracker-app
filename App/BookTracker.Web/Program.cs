using System.Security.Claims;
using System.Threading.RateLimiting;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Data.Interceptors;
using BookTracker.Web.Filters;
using BookTracker.Web.Security;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("hotswap_config.json", optional: false, reloadOnChange: true);

// Laboratorio físico (RC/laboratorio_fisico): la app atiende a otras computadoras de la red
// por HTTPS (appsettings.Laboratorio.json). Se reutilizan los secretos de usuario y los recursos
// estáticos de desarrollo, que .NET solo carga por defecto en el entorno Development.
if (builder.Environment.IsEnvironment("Laboratorio"))
{
    builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
    builder.WebHost.UseStaticWebAssets();
}

builder.Services.Configure<HotSwapOptions>(builder.Configuration);
builder.Services.AddDataProtection();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IClock, BookTracker.Web.Services.SystemClock>();
builder.Services.AddSingleton<HotSwapEpochProvider>();
builder.Services.AddSingleton<ICryptoService, CryptoService>();
builder.Services.AddSingleton<IIsbnValidatorService, IsbnValidatorService>();
builder.Services.AddSingleton<ISimulatedEmailService, SimulatedEmailService>();
builder.Services.AddSingleton<IAuthorizationHandler, DynamicPermissionAuthorizationHandler>();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<AuditSaveChangesInterceptor>();
builder.Services.AddScoped<IHotSwapService, HotSwapService>();
builder.Services.AddScoped<ISecurityService, SecurityService>();
builder.Services.AddScoped<IPrivacyArcoService, PrivacyArcoService>();
builder.Services.AddScoped<ICatalogLibraryService, CatalogLibraryService>();
builder.Services.AddScoped<IReadingTrackingService, ReadingTrackingService>();
builder.Services.AddScoped<IReaderDashboardService, ReaderDashboardService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IHabitGoalService, HabitGoalService>();
builder.Services.AddScoped<INotificationGamificationService, NotificationGamificationService>();
builder.Services.AddScoped<IStatsSyncService, StatsSyncService>();
builder.Services.AddScoped<IClubCommunityService, ClubCommunityService>();
builder.Services.AddScoped<IAuditUserResolver, AuditUserResolver>();
builder.Services.AddScoped<PrivacyReacceptanceFilter>();

// Configuración dinámica del DbContext en cada resolución según IOptionsMonitor<HotSwapOptions>
builder.Services.AddDbContext<BookTrackerContext>((sp, options) =>
{
    var hotSwap = sp.GetRequiredService<IOptionsMonitor<HotSwapOptions>>().CurrentValue;
    var config = sp.GetRequiredService<IConfiguration>();
    var interceptor = sp.GetRequiredService<AuditSaveChangesInterceptor>();

    var engine = hotSwap.NormalizedActiveProvider;
    if (engine == HotSwapOptions.PostgresEngine)
    {
        var connStr = config.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:Postgres en user-secrets o variables de entorno.");
        options.UseNpgsql(connStr);
    }
    else if (engine == HotSwapOptions.SqlServerEngine)
    {
        var connStr = config.GetConnectionString("SqlServer")
            ?? throw new InvalidOperationException("Falta ConnectionStrings:SqlServer en user-secrets o variables de entorno.");
        options.UseSqlServer(connStr);
    }
    else
    {
        throw new InvalidOperationException($"Proveedor de base de datos no soportado: '{hotSwap.ActiveProvider}'.");
    }

    options.AddInterceptors(interceptor);
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "BookTracker.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.LoginPath = "/Security/Login";
        options.AccessDeniedPath = "/Security/AccessDenied";
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var epochProvider = context.HttpContext.RequestServices.GetRequiredService<HotSwapEpochProvider>();
                var tokenEpoch = context.Principal?.FindFirstValue("bt:hotswap_epoch");
                var sessionHash = context.Principal?.FindFirstValue("bt:session_hash");
                var rawUserId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!string.Equals(tokenEpoch, epochProvider.CurrentEpoch, StringComparison.Ordinal) ||
                    string.IsNullOrWhiteSpace(sessionHash) ||
                    !long.TryParse(rawUserId, out var userId))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                var securitySvc = context.HttpContext.RequestServices.GetRequiredService<ISecurityService>();
                if (!await securitySvc.IsSessionValidAsync(userId, sessionHash))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var permissionCode in AdminCatalogRegistry.AllPermissionCodes)
    {
        options.AddPolicy($"Permiso:{permissionCode}", policy =>
            policy.Requirements.Add(new PermisoRequirement(permissionCode)));
    }
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login-ip", httpContext =>
    {
        var cfg = httpContext.RequestServices.GetRequiredService<IConfiguration>();
        var loginLimitPerMinute = cfg.GetValue<int?>("Security:LoginRateLimitPerMinute") ?? 30;
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = loginLimitPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.AddService<PrivacyReacceptanceFilter>();
    // Panel /Admin y 100 CRUD: solo personal autorizado (los permisos de lector no bastan)
    options.Filters.Add<AdminAreaAuthorizationFilter>();
    // Los CRUD del panel muestran y capturan fechas en hora del centro de México (la BD guarda UTC)
    options.Filters.Add<BookTracker.Web.Filters.AdminLocalTimeFilter>();
    // Las navegaciones de las entidades no se capturan en los formularios CRUD: no deben invalidar el ModelState
    options.ModelMetadataDetailsProviders.Add(new BookTracker.Web.Infrastructure.EntityNavigationValidationMetadataProvider());
});

var app = builder.Build();

// Comando CLI: dotnet run -- seed-demo-passwords (toma contraseña de BT_DEMO_PASSWORD)
if (args.Contains("seed-demo-passwords", StringComparer.OrdinalIgnoreCase))
{
    var demoPassword = Environment.GetEnvironmentVariable("BT_DEMO_PASSWORD");
    if (string.IsNullOrWhiteSpace(demoPassword))
    {
        Console.Error.WriteLine("Error: define la variable de entorno BT_DEMO_PASSWORD antes de ejecutar seed-demo-passwords.");
        Environment.ExitCode = 1;
        return;
    }

    using var scope = app.Services.CreateScope();
    var crypto = scope.ServiceProvider.GetRequiredService<ICryptoService>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();
    var epochProvider = scope.ServiceProvider.GetRequiredService<HotSwapEpochProvider>();
    var email = scope.ServiceProvider.GetRequiredService<ISimulatedEmailService>();
    var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
    var currentUser = scope.ServiceProvider.GetRequiredService<ICurrentUser>();

    foreach (var (engineName, connKey) in new[] { ("PostgreSQL 18", "Postgres"), ("SQL Server 2022", "SqlServer") })
    {
        var connStr = config.GetConnectionString(connKey);
        if (string.IsNullOrWhiteSpace(connStr))
        {
            Console.WriteLine($"[{engineName}] Omitido: falta ConnectionStrings:{connKey}.");
            continue;
        }

        var dbOpts = new DbContextOptionsBuilder<BookTrackerContext>();
        if (connKey == "Postgres") dbOpts.UseNpgsql(connStr); else dbOpts.UseSqlServer(connStr);
        dbOpts.AddInterceptors(new AuditSaveChangesInterceptor(currentUser, clock));

        await using var ctx = new BookTrackerContext(dbOpts.Options);
        var sec = new SecurityService(ctx, crypto, clock, epochProvider, email, loggerFactory.CreateLogger<SecurityService>());
        var updated = await sec.SeedDemoPasswordsAsync(demoPassword);
        Console.WriteLine($"[{engineName}] Credenciales actualizadas con Argon2id: {updated}");
    }

    return;
}

if (args.Contains("seed-rbac-permissions", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();
    var currentUser = scope.ServiceProvider.GetRequiredService<ICurrentUser>();

    foreach (var (engineName, connKey) in new[] { ("PostgreSQL 18", "Postgres"), ("SQL Server 2022", "SqlServer") })
    {
        var connStr = config.GetConnectionString(connKey);
        if (string.IsNullOrWhiteSpace(connStr)) continue;

        var dbOpts = new DbContextOptionsBuilder<BookTrackerContext>();
        if (connKey == "Postgres") dbOpts.UseNpgsql(connStr); else dbOpts.UseSqlServer(connStr);
        dbOpts.AddInterceptors(new AuditSaveChangesInterceptor(currentUser, clock));

        await using var ctx = new BookTrackerContext(dbOpts.Options);

        // 1. Asegurar existencia de los permisos oficiales en la tabla permiso
        foreach (var code in AdminCatalogRegistry.AllPermissionCodes)
        {
            if (!await ctx.Permiso.IgnoreQueryFilters().AnyAsync(p => p.CodigoPermiso == code))
            {
                ctx.Permiso.Add(new BookTracker.Web.Models.Permiso
                {
                    CodigoPermiso = code,
                    Modulo = code.Split('_')[0],
                    Accion = code.Replace('_', ' '),
                    Descripcion = "Permiso oficial sincronizado por CLI seed-rbac-permissions"
                });
            }
        }
        await ctx.SaveChangesAsync();

        var rolesById = await ctx.Rol.IgnoreQueryFilters().ToDictionaryAsync(r => r.IdRol);
        var rolesByCode = rolesById.Values.ToDictionary(r => r.CodigoRol, StringComparer.Ordinal);
        var permsById = await ctx.Permiso.IgnoreQueryFilters().ToDictionaryAsync(p => p.IdPermiso);
        var permsByCode = permsById.Values.ToDictionary(p => p.CodigoPermiso, StringComparer.Ordinal);

        var existingMappings = await ctx.RolPermiso.IgnoreQueryFilters().ToListAsync();
        var added = 0;
        var reactivated = 0;
        var deactivated = 0;

        // 2. Dar de baja lógica (estatus=INACTIVO, sin DELETE) las asignaciones del DML fuera de la matriz oficial
        foreach (var rp in existingMappings)
        {
            if (!rolesById.TryGetValue(rp.IdRol, out var rol) ||
                !permsById.TryGetValue(rp.IdPermiso, out var perm))
            {
                continue;
            }

            var allowed = AdminCatalogRegistry.RolePermissionMatrix.TryGetValue(rol.CodigoRol, out var allowedPerms) &&
                          allowedPerms.Contains(perm.CodigoPermiso, StringComparer.Ordinal);

            if (!allowed && rp.Estatus == AuditSaveChangesInterceptor.ActiveStatus)
            {
                ctx.RolPermiso.Remove(rp); // Baja lógica INACTIVO vía AuditSaveChangesInterceptor
                deactivated++;
            }
            else if (allowed && rp.Estatus != AuditSaveChangesInterceptor.ActiveStatus)
            {
                rp.Estatus = AuditSaveChangesInterceptor.ActiveStatus;
                rp.EliminadoPor = null;
                rp.FechaEliminacion = null;
                reactivated++;
            }
        }

        // 3. Crear filas faltantes según la matriz RBAC aprobada
        foreach (var (roleCode, permCodes) in AdminCatalogRegistry.RolePermissionMatrix)
        {
            if (!rolesByCode.TryGetValue(roleCode, out var rol)) continue;

            foreach (var permCode in permCodes)
            {
                if (!permsByCode.TryGetValue(permCode, out var perm)) continue;

                var exists = existingMappings.Any(rp => rp.IdRol == rol.IdRol && rp.IdPermiso == perm.IdPermiso);
                if (!exists)
                {
                    ctx.RolPermiso.Add(new BookTracker.Web.Models.RolPermiso
                    {
                        IdRol = rol.IdRol,
                        IdPermiso = perm.IdPermiso,
                        Descripcion = $"Matriz RBAC oficial: {roleCode} -> {permCode}"
                    });
                    added++;
                }
            }
        }

        // 4. Asignar segundo rol LECTOR_PREMIUM a gabriela_deleon para los módulos de lectura en demostración
        var gabriela = await ctx.Usuario.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.NombreUsuario == "gabriela_deleon");
        var dualAssigned = false;
        if (gabriela is not null && rolesByCode.TryGetValue("LECTOR_PREMIUM", out var lectorPremiumRole))
        {
            var existingUr = await ctx.UsuarioRol.IgnoreQueryFilters()
                .FirstOrDefaultAsync(ur => ur.IdUsuario == gabriela.IdUsuario && ur.IdRol == lectorPremiumRole.IdRol);
            if (existingUr is null)
            {
                ctx.UsuarioRol.Add(new BookTracker.Web.Models.UsuarioRol
                {
                    IdUsuario = gabriela.IdUsuario,
                    IdRol = lectorPremiumRole.IdRol,
                    FechaAsignacion = clock.UtcNow,
                    Descripcion = "Segundo rol LECTOR_PREMIUM asignado por seed-rbac-permissions para módulos de lectura"
                });
                dualAssigned = true;
            }
            else if (existingUr.Estatus != AuditSaveChangesInterceptor.ActiveStatus)
            {
                existingUr.Estatus = AuditSaveChangesInterceptor.ActiveStatus;
                existingUr.EliminadoPor = null;
                existingUr.FechaEliminacion = null;
                dualAssigned = true;
            }
        }

        await ctx.SaveChangesAsync();
        Console.WriteLine($"[{engineName}] Matriz RBAC aplicada -> nuevas: {added}, reactivadas: {reactivated}, bajas lógicas (INACTIVO): {deactivated}, rol LECTOR_PREMIUM gabriela_deleon: {(dualAssigned ? "aplicado" : "ya vigente")}");
    }

    return;
}

if (args.Contains("verify-demo-logins", StringComparer.OrdinalIgnoreCase))
{
    var demoPassword = Environment.GetEnvironmentVariable("BT_DEMO_PASSWORD");
    if (string.IsNullOrWhiteSpace(demoPassword))
    {
        Console.Error.WriteLine("Error: define BT_DEMO_PASSWORD antes de ejecutar verify-demo-logins.");
        Environment.ExitCode = 1;
        return;
    }

    using var scope = app.Services.CreateScope();
    var crypto = scope.ServiceProvider.GetRequiredService<ICryptoService>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();
    var epochProvider = scope.ServiceProvider.GetRequiredService<HotSwapEpochProvider>();
    var email = scope.ServiceProvider.GetRequiredService<ISimulatedEmailService>();
    var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
    var currentUser = scope.ServiceProvider.GetRequiredService<ICurrentUser>();

    foreach (var (engineName, connKey) in new[] { ("PostgreSQL 18", "Postgres"), ("SQL Server 2022", "SqlServer") })
    {
        var connStr = config.GetConnectionString(connKey);
        if (string.IsNullOrWhiteSpace(connStr)) continue;

        var dbOpts = new DbContextOptionsBuilder<BookTrackerContext>();
        if (connKey == "Postgres") dbOpts.UseNpgsql(connStr); else dbOpts.UseSqlServer(connStr);
        dbOpts.AddInterceptors(new AuditSaveChangesInterceptor(currentUser, clock));

        await using var ctx = new BookTrackerContext(dbOpts.Options);
        var sec = new SecurityService(ctx, crypto, clock, epochProvider, email, loggerFactory.CreateLogger<SecurityService>());
        foreach (var uname in new[] { "cesar_deluna", "gabriela_deleon" })
        {
            var res = await sec.AuthenticatePasswordAsync(uname, demoPassword, "127.0.0.1", "DemoVerifier/1.0");
            if (!res.Succeeded || res.Principal is null)
            {
                Console.Error.WriteLine($"[{engineName}] FALLO login de {uname}: {res.ErrorMessage}");
                Environment.ExitCode = 1;
                return;
            }
            var sh = res.Principal.FindFirstValue("bt:session_hash");
            var roles = string.Join(", ", res.Principal.FindAll(ClaimTypes.Role).Select(c => c.Value));
            Console.WriteLine($"[{engineName}] Login OK: {uname} (Roles: {roles})");
            await sec.LogoutAsync(res.UserId!.Value, sh);
        }
    }

    return;
}

if (args.Contains("verify-100-tables", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var pgConnStr = config.GetConnectionString("Postgres")
        ?? throw new InvalidOperationException("Falta ConnectionStrings:Postgres.");
    var ssConnStr = config.GetConnectionString("SqlServer")
        ?? throw new InvalidOperationException("Falta ConnectionStrings:SqlServer.");

    await using var pgConn = new Npgsql.NpgsqlConnection(pgConnStr);
    await pgConn.OpenAsync();
    await using var ssConn = new Microsoft.Data.SqlClient.SqlConnection(ssConnStr);
    await ssConn.OpenAsync();

    var allTables = AdminCatalogRegistry.Submodules.SelectMany(s => s.Entities).OrderBy(e => e.TableNumber).ToList();
    var mismatches = 0;
    long pgTotalRows = 0, ssTotalRows = 0;

    foreach (var entity in allTables)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(entity.TableName, "^[a-z0-9_]+$"))
        {
            throw new InvalidOperationException($"Nombre de tabla inválido: {entity.TableName}");
        }

        await using var pgCmd = pgConn.CreateCommand();
        pgCmd.CommandText = $"SELECT COUNT(*) FROM public.\"{entity.TableName}\"";
        var pgCount = Convert.ToInt64(await pgCmd.ExecuteScalarAsync());

        await using var ssCmd = ssConn.CreateCommand();
        ssCmd.CommandText = $"SELECT COUNT(*) FROM dbo.[{entity.TableName}]";
        var ssCount = Convert.ToInt64(await ssCmd.ExecuteScalarAsync());

        pgTotalRows += pgCount;
        ssTotalRows += ssCount;
        if (pgCount != ssCount)
        {
            mismatches++;
            Console.WriteLine($"[DIFF] #{entity.TableNumber:D3} {entity.TableName}: PostgreSQL={pgCount} | SQLServer={ssCount}");
        }
    }

    Console.WriteLine($"=== PARIDAD 100 TABLAS: verificadas={allTables.Count}, diferencias={mismatches}, filas_PG={pgTotalRows}, filas_SS={ssTotalRows} ===");
    if (allTables.Count != 100 || mismatches > 0)
    {
        Environment.ExitCode = 1;
    }
    return;
}

// Comando CLI: dotnet run -- portadas-openlibrary
// Busca en Open Library una edición real con portada para cada libro del catálogo y la guarda en wwwroot/portadas/
// (no modifica la base de datos; ver Services/OpenLibraryCoverDownloader.cs).
if (args.Contains("portadas-openlibrary", StringComparer.OrdinalIgnoreCase))
{
    var descargadas = await OpenLibraryCoverDownloader.RunAsync(app.Services, app.Environment.WebRootPath, Console.Out);
    Environment.ExitCode = descargadas > 0 ? 0 : 1;
    return;
}

// Comando CLI: dotnet run -- perf-catalog-volume [cantidad]  (RNF-A-15, por defecto 100,000 libros)
// Usa almacenamiento temporal (esquema perf_catalogo_tmp / base book_tracker_perf_tmp) que se borra al final:
// las bases de la demostración no se tocan.
if (args.Contains("perf-catalog-volume", StringComparer.OrdinalIgnoreCase))
{
    var idx = Array.FindIndex(args, a => a.Equals("perf-catalog-volume", StringComparison.OrdinalIgnoreCase));
    var volume = idx + 1 < args.Length && int.TryParse(args[idx + 1], out var n) && n > 0 ? n : 100_000;
    const double LimiteP95Ms = 2000;

    using var scope = app.Services.CreateScope();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var isbnSvc = scope.ServiceProvider.GetRequiredService<IIsbnValidatorService>();
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();
    var env = app.Environment;
    var allOk = true;

    Console.WriteLine($"=== PRUEBA DE VOLUMEN RNF-A-15: {volume:N0} libros adicionales, límite P95 {LimiteP95Ms} ms ===");
    foreach (var (engineName, connKey) in new[] { ("PostgreSQL 18", "Postgres"), ("SQL Server 2022", "SqlServer") })
    {
        var baseConn = config.GetConnectionString(connKey);
        if (string.IsNullOrWhiteSpace(baseConn))
        {
            Console.WriteLine($"[{engineName}] Omitido: falta ConnectionStrings:{connKey}.");
            continue;
        }

        try
        {
            var swLoad = System.Diagnostics.Stopwatch.StartNew();
            var perfConn = connKey == "Postgres"
                ? await PerfCatalogVolume.PreparePostgresAsync(baseConn, env.ContentRootPath, volume)
                : await PerfCatalogVolume.PrepareSqlServerAsync(baseConn, env.ContentRootPath, volume);
            swLoad.Stop();

            var dbOpts = new DbContextOptionsBuilder<BookTrackerContext>();
            if (connKey == "Postgres") dbOpts.UseNpgsql(perfConn); else dbOpts.UseSqlServer(perfConn);
            await using var ctx = new BookTrackerContext(dbOpts.Options);
            var svc = new CatalogLibraryService(ctx, isbnSvc, clock, env);

            var totalLibros = await ctx.Libro.CountAsync();
            var isbnMuestra = await ctx.Edicion.OrderByDescending(e => e.IdEdicion).Skip(volume / 2).Select(e => e.Isbn13).FirstAsync();
            Console.WriteLine($"[{engineName}] Carga lista en {swLoad.Elapsed.TotalSeconds:N1} s. Libros activos en el catálogo temporal: {totalLibros:N0}");

            var casos = new (string Nombre, string? Q)[]
            {
                ("Catálogo sin filtro (60 más recientes)", null),
                ("Texto frecuente \"a\"", "a"),
                ("Texto selectivo \"soledad\"", "soledad"),
                ($"ISBN exacto {isbnMuestra}", isbnMuestra)
            };

            foreach (var (nombre, q) in casos)
            {
                var resultados = 0;
                var (avg, p95, max) = await PerfCatalogVolume.MeasureAsync(async () =>
                {
                    var r = await svc.SearchCatalogAsync(new BookTracker.Web.Models.Catalog.CatalogSearchViewModel { Q = q });
                    resultados = r.Books.Count;
                });
                var ok = p95 <= LimiteP95Ms;
                allOk &= ok;
                Console.WriteLine($"[{engineName}] {nombre}: resultados={resultados}, promedio={avg:N1} ms, P95={p95:N1} ms, max={max:N1} ms -> {(ok ? "CUMPLE" : "NO CUMPLE")}");
            }
        }
        catch (Exception ex)
        {
            allOk = false;
            Console.WriteLine($"[{engineName}] ERROR: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            await PerfCatalogVolume.CleanupAsync(connKey, baseConn);
        }
    }

    Console.WriteLine($"=== RESULTADO RNF-A-15: {(allOk ? "CUMPLE" : "NO CUMPLE / ERROR")} ===");
    if (!allOk)
    {
        Environment.ExitCode = 1;
    }
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Encabezados de seguridad HTTP
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    context.Response.Headers["Content-Security-Policy"] =
        "default-src 'self'; style-src 'self' 'unsafe-inline'; script-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    await next();
});

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "admin_crud",
    pattern: "Admin/{controller}/{action=Index}/{id?}",
    defaults: null,
    constraints: new { controller = new AdminEntityRouteConstraint() });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public sealed class AdminEntityRouteConstraint : IRouteConstraint
{
    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection) =>
        AdminCatalogRegistry.IsAdminEntityController(values[routeKey]?.ToString());
}

public partial class Program { }
