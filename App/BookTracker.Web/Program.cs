using System.Security.Claims;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Data.Interceptors;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("hotswap_config.json", optional: false, reloadOnChange: true);

builder.Services.Configure<HotSwapOptions>(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IClock, BookTracker.Web.Services.SystemClock>();
builder.Services.AddSingleton<HotSwapEpochProvider>();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<AuditSaveChangesInterceptor>();
builder.Services.AddScoped<IHotSwapService, HotSwapService>();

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
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/Security/Login";
        options.AccessDeniedPath = "/Security/AccessDenied";
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var epochProvider = context.HttpContext.RequestServices.GetRequiredService<HotSwapEpochProvider>();
                var tokenEpoch = context.Principal?.FindFirstValue("bt:hotswap_epoch");
                if (!string.Equals(tokenEpoch, epochProvider.CurrentEpoch, StringComparison.Ordinal))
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
        var code = permissionCode;
        options.AddPolicy($"Permiso:{code}", policy =>
            policy.RequireAuthenticatedUser()
                  .RequireAssertion(ctx =>
                      ctx.User.HasClaim("permiso", code) ||
                      ctx.User.IsInRole("ADMIN_SISTEMA")));
    }
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program { }
