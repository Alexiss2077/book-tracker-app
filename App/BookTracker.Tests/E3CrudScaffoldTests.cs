using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using BookTracker.Web.Configuration;
using BookTracker.Web.Controllers.Admin;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookTracker.Tests;

public class E3CrudScaffoldTests
{
    private sealed class AdminTestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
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

            foreach (var perm in AdminCatalogRegistry.AllPermissionCodes)
            {
                claims.Add(new Claim("permiso", perm));
            }

            var identity = new ClaimsIdentity(claims, "TestAdminScheme");
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "TestAdminScheme")));
        }
    }

    private static string ResolveWebRootPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "BookTracker.Web");
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "BookTracker.Web.csproj")))
            {
                return candidate;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("No se pudo localizar BookTracker.Web.");
    }

    [Fact]
    public void Scaffold_Generates100Controllers_100ViewFolders_AndSubmoduleRegistry()
    {
        var webRoot = ResolveWebRootPath();

        var controllers = Directory.GetFiles(Path.Combine(webRoot, "Controllers", "Admin"), "*Controller.cs")
            .Select(Path.GetFileName)
            .Where(n => n is not ("AdminController.cs" or "HotSwapController.cs" or "BajasController.cs")) // controladores del panel, no de tablas
            .OrderBy(n => n)
            .ToList();

        var viewFolders = Directory.GetDirectories(Path.Combine(webRoot, "Views"))
            .Select(Path.GetFileName)
            .Where(n => n is not ("Home" or "Shared" or "Admin" or "Security" or "Privacy" or "Catalog" or "Library" or "Reading" or "Reviews" or "Habits" or "Notifications" or "Stats" or "Clubs"))
            .OrderBy(n => n)
            .ToList();

        Assert.Equal(100, controllers.Count);
        Assert.Equal(100, viewFolders.Count);

        var allRegistered = AdminCatalogRegistry.Submodules.SelectMany(s => s.Entities).ToList();
        Assert.Equal(18, AdminCatalogRegistry.Submodules.Count);
        Assert.Equal(100, allRegistered.Count);
        Assert.Equal(50, allRegistered.Count(e => e.TableNumber <= 50));
        Assert.Equal(50, allRegistered.Count(e => e.TableNumber > 50));
    }

    [Fact]
    public void SecretEntities_AreReadOnlyWithoutSecretColumns_AndAuditFieldsAreRemovedFromForms()
    {
        var webRoot = ResolveWebRootPath();
        var secretControllers = new HashSet<string>(StringComparer.Ordinal)
        {
            "CredencialUsuario",
            "HistorialCredencial",
            "SesionUsuario",
            "Metodo2fa",
            "CodigoRespaldo2fa",
            "TokenRecuperacion",
            "DispositivoUsuario",
            // La bitácora de auditoría tampoco se modifica desde el panel
            "AuditoriaTransaccion",
            "AuditoriaDetalleCambio"
        };
        var forbiddenSecretProps = new[]
        {
            "HashContrasena",
            "HashAnterior",
            "HashToken",
            "SecretoCifrado",
            "HashCodigo",
            "HuellaDispositivo"
        };
        var forbiddenAuditFields = new[]
        {
            "CreadoPor",
            "FechaCreacion",
            "ModificadoPor",
            "FechaModificacion",
            "EliminadoPor",
            "FechaEliminacion",
            "Estatus"
        };

        var controllerTypes = typeof(AdminController).Assembly
            .GetTypes()
            .Where(t => t.Namespace == "BookTracker.Web.Controllers_Admin" && t.IsSubclassOf(typeof(Controller)))
            .ToList();

        Assert.Equal(100, controllerTypes.Count);

        foreach (var ctrlType in controllerTypes)
        {
            var entityName = ctrlType.Name[..^"Controller".Length];
            var authAttr = ctrlType.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authAttr);
            Assert.StartsWith("Permiso:", authAttr!.Policy ?? string.Empty);

            var ctrlSource = File.ReadAllText(Path.Combine(webRoot, "Controllers", "Admin", $"{ctrlType.Name}.cs"));
            Assert.Contains(".Skip((page - 1) * pageSize)", ctrlSource);
            Assert.Contains(".Take(pageSize)", ctrlSource);

            foreach (Match m in Regex.Matches(ctrlSource, @"\[Bind\(""([^""]+)""\)\]"))
            {
                var boundCols = m.Groups[1].Value.Split(',');
                foreach (var audit in forbiddenAuditFields)
                {
                    Assert.DoesNotContain(audit, boundCols);
                }
            }

            var viewsDir = Path.Combine(webRoot, "Views", entityName);
            if (secretControllers.Contains(entityName))
            {
                var actionNames = ctrlType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Select(m => m.Name)
                    .Distinct()
                    .OrderBy(n => n)
                    .ToList();

                Assert.Equal(new[] { "Details", "Index" }, actionNames);
                Assert.False(File.Exists(Path.Combine(viewsDir, "Create.cshtml")));
                Assert.False(File.Exists(Path.Combine(viewsDir, "Edit.cshtml")));
                Assert.False(File.Exists(Path.Combine(viewsDir, "Delete.cshtml")));

                foreach (var roView in new[] { "Index.cshtml", "Details.cshtml" })
                {
                    var html = File.ReadAllText(Path.Combine(viewsDir, roView));
                    foreach (var secProp in forbiddenSecretProps)
                    {
                        Assert.DoesNotContain(secProp, html);
                    }
                }
            }
            else
            {
                foreach (var formView in new[] { "Create.cshtml", "Edit.cshtml" })
                {
                    var formHtml = File.ReadAllText(Path.Combine(viewsDir, formView));
                    foreach (var audit in forbiddenAuditFields)
                    {
                        Assert.DoesNotContain($"asp-for=\"{audit}\"", formHtml);
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task All100IndexRoutes_AndAdminMenu_Return200Ok_OnBothEngines(string engine)
    {
        await using var baseFactory = new WebApplicationFactory<Program>();
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, cfg) =>
            {
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["active_engine"] = engine
                });
            });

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

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // Verificar que sin autenticacion se bloquea
        var unauth = await client.GetAsync("/Admin/Libro");
        Assert.NotEqual(HttpStatusCode.OK, unauth.StatusCode);

        client.DefaultRequestHeaders.Add("X-Test-Admin", "1");

        // Verificar menú agrupado A1..B9
        var adminResp = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.OK, adminResp.StatusCode);
        var adminHtml = await adminResp.Content.ReadAsStringAsync();
        Assert.Contains("A1", adminHtml);
        Assert.Contains("A9", adminHtml);
        Assert.Contains("B1", adminHtml);
        Assert.Contains("B9", adminHtml);
        Assert.Contains("/Admin/Libro", adminHtml);

        // Hacer GET al Index de las 100 entidades bajo /Admin/<Entidad> en el motor activo
        var entities = AdminCatalogRegistry.Submodules.SelectMany(s => s.Entities).ToList();
        Assert.Equal(100, entities.Count);

        foreach (var entity in entities)
        {
            var resp = await client.GetAsync($"/Admin/{entity.ControllerName}");
            Assert.True(resp.StatusCode == HttpStatusCode.OK,
                $"Fallo GET /Admin/{entity.ControllerName} en {engine}: {(int)resp.StatusCode} {resp.StatusCode}");
        }
    }
}
