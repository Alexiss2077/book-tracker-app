using System.Data;
using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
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

public class E7bCommunityStatsAlgebraTests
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
                new(ClaimTypes.Name, $"user_{actorId}"),
                new("bt:session_hash", "e7b-db-verify")
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "E7bScheme"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "E7bScheme")));
        }
    }

    private static WebApplicationFactory<Program> CreateFactory(string engine) =>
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
                    options.DefaultAuthenticateScheme = "E7bScheme";
                    options.DefaultChallengeScheme = "E7bScheme";
                    options.DefaultForbidScheme = "E7bScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, ActorHeaderAuthHandler>("E7bScheme", _ => { });
            });
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, long userId)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("X-Db-Actor-Id", userId.ToString());
        return client;
    }

    private static string ExtractAntiForgeryToken(string html, string? formActionSubstring = null)
    {
        var searchArea = html;
        if (!string.IsNullOrEmpty(formActionSubstring))
        {
            var idx = html.IndexOf(formActionSubstring, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) searchArea = html[idx..];
        }

        var match = Regex.Match(
            searchArea,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);
        Assert.True(match.Success, "No se encontró __RequestVerificationToken en el HTML.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "FBD")) &&
                Directory.Exists(Path.Combine(dir.FullName, "App")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("No se encontró la raíz del repositorio.");
    }

    private static List<string> ExtractScript03Queries(string engine)
    {
        var root = ResolveRepoRoot();
        var scriptPath = engine == HotSwapOptions.PostgresEngine
            ? Path.Combine(root, "FBD", "scripts", "postgresql", "03_consultas_algebra_relacional_postgresql.sql")
            : Path.Combine(root, "FBD", "scripts", "sqlserver", "03_consultas_algebra_relacional_sqlserver.sql");

        var text = File.ReadAllText(scriptPath);
        // Extraer bloques que comienzan con SELECT ... hasta el siguiente ';' o 'GO'
        var lines = text.Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .Where(l =>
            {
                var t = l.TrimStart();
                return !t.StartsWith("--") &&
                       !t.Equals("SET search_path TO public;", StringComparison.OrdinalIgnoreCase) &&
                       !t.StartsWith("USE ", StringComparison.OrdinalIgnoreCase) &&
                       !t.Equals("GO", StringComparison.OrdinalIgnoreCase);
            });

        var cleanSql = string.Join('\n', lines);
        var statements = cleanSql
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => s.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Equal(10, statements.Count);
        return statements;
    }

    private static async Task<List<Dictionary<string, object?>>> ExecuteRawSqlAsync(BookTrackerContext db, string sql)
    {
        var rows = new List<Dictionary<string, object?>>();
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync();
        }

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await using DbDataReader reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < reader.FieldCount; i++)
            {
                dict[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }
            rows.Add(dict);
        }
        return rows;
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task AlgebraRelacional_All10LinqQueries_MatchScript03Sql_OnBothEngines(string engine)
    {
        var sqlQueries = ExtractScript03Queries(engine);

        await using var factory = CreateFactory(engine);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
        var statsSvc = scope.ServiceProvider.GetRequiredService<IStatsSyncService>();

        var report = await statsSvc.ExecuteAll10RelationalAlgebraQueriesAsync();

        // Q1
        var sqlQ1 = await ExecuteRawSqlAsync(db, sqlQueries[0]);
        Assert.Equal(sqlQ1.Count, report.Q1.Count);
        for (var i = 0; i < sqlQ1.Count; i++)
        {
            Assert.Equal(Convert.ToInt64(sqlQ1[i]["id_usuario"]), report.Q1[i].IdUsuario);
            Assert.Equal(Convert.ToString(sqlQ1[i]["codigo_rol"]), report.Q1[i].CodigoRol);
            Assert.Equal(Convert.ToString(sqlQ1[i]["algoritmo_hash"]), report.Q1[i].AlgoritmoHash);
        }

        // Q2
        var sqlQ2 = await ExecuteRawSqlAsync(db, sqlQueries[1]);
        Assert.Equal(sqlQ2.Count, report.Q2.Count);
        for (var i = 0; i < sqlQ2.Count; i++)
        {
            Assert.Equal(Convert.ToInt64(sqlQ2[i]["id_libro"]), report.Q2[i].IdLibro);
            Assert.Equal(Convert.ToInt32(sqlQ2[i]["total_lectores_unicos"]), report.Q2[i].TotalLectoresUnicos);
            Assert.Equal(Convert.ToInt32(sqlQ2[i]["total_ejemplares"]), report.Q2[i].TotalEjemplares);
        }

        // Q3
        var sqlQ3 = (await ExecuteRawSqlAsync(db, sqlQueries[2]))
            .OrderByDescending(r => Convert.ToDecimal(r["inversion_total"]))
            .ThenBy(r => Convert.ToInt64(r["id_usuario"]))
            .ThenBy(r => Convert.ToString(r["moneda"]))
            .ToList();
        var linqQ3 = report.Q3
            .OrderByDescending(r => r.InversionTotal)
            .ThenBy(r => r.IdUsuario)
            .ThenBy(r => r.Moneda)
            .ToList();
        Assert.Equal(sqlQ3.Count, linqQ3.Count);
        for (var i = 0; i < sqlQ3.Count; i++)
        {
            Assert.Equal(Convert.ToInt64(sqlQ3[i]["id_usuario"]), linqQ3[i].IdUsuario);
            Assert.Equal(Convert.ToString(sqlQ3[i]["moneda"]), linqQ3[i].Moneda);
            Assert.Equal(Convert.ToDecimal(sqlQ3[i]["inversion_total"]), linqQ3[i].InversionTotal);
        }

        // Q4 (EXCEPT)
        var sqlQ4 = await ExecuteRawSqlAsync(db, sqlQueries[3]);
        Assert.Equal(sqlQ4.Select(r => Convert.ToInt64(r["id_usuario"])), report.Q4.Select(r => r.IdUsuario));

        // Q5 (PPM sobre promedio global)
        var sqlQ5 = (await ExecuteRawSqlAsync(db, sqlQueries[4]))
            .OrderByDescending(r => Convert.ToDecimal(r["promedio_ppm"]))
            .ThenBy(r => Convert.ToInt64(r["id_usuario"]))
            .ThenBy(r => Convert.ToString(r["nombre_genero"]))
            .ToList();
        var linqQ5 = report.Q5
            .OrderByDescending(r => r.PromedioPpm)
            .ThenBy(r => r.IdUsuario)
            .ThenBy(r => r.NombreGenero)
            .ToList();
        Assert.Equal(sqlQ5.Count, linqQ5.Count);
        for (var i = 0; i < sqlQ5.Count; i++)
        {
            Assert.Equal(Convert.ToInt64(sqlQ5[i]["id_usuario"]), linqQ5[i].IdUsuario);
            Assert.Equal(Convert.ToString(sqlQ5[i]["nombre_genero"]), linqQ5[i].NombreGenero);
            Assert.Equal(Convert.ToInt32(sqlQ5[i]["minutos_totales"]), linqQ5[i].MinutosTotales);
            Assert.True(Math.Abs(Convert.ToDecimal(sqlQ5[i]["promedio_ppm"]) - linqQ5[i].PromedioPpm) <= 0.01m);
        }

        // Q6 (Reseñas y criterios)
        var sqlQ6 = (await ExecuteRawSqlAsync(db, sqlQueries[5]))
            .OrderByDescending(r => Convert.ToDecimal(r["puntaje_global_promedio"]))
            .ThenByDescending(r => Convert.ToInt32(r["total_reacciones"]))
            .ThenBy(r => Convert.ToInt64(r["id_libro"]))
            .ToList();
        var linqQ6 = report.Q6
            .OrderByDescending(r => r.PuntajeGlobalPromedio)
            .ThenByDescending(r => r.TotalReacciones)
            .ThenBy(r => r.IdLibro)
            .ToList();
        Assert.Equal(sqlQ6.Count, linqQ6.Count);
        for (var i = 0; i < sqlQ6.Count; i++)
        {
            Assert.Equal(Convert.ToInt64(sqlQ6[i]["id_libro"]), linqQ6[i].IdLibro);
            Assert.True(Math.Abs(Convert.ToDecimal(sqlQ6[i]["puntaje_global_promedio"]) - linqQ6[i].PuntajeGlobalPromedio) <= 0.01m);
            Assert.Equal(Convert.ToInt32(sqlQ6[i]["resenas_sin_spoilers"]), linqQ6[i].ResenasSinSpoilers);
            Assert.Equal(Convert.ToInt32(sqlQ6[i]["total_reacciones"]), linqQ6[i].TotalReacciones);
        }

        // Q7 (Racha, nivel, puntos y >=2 logros)
        var sqlQ7 = (await ExecuteRawSqlAsync(db, sqlQueries[6]))
            .OrderByDescending(r => Convert.ToInt32(r["puntos_acumulados"]))
            .ThenBy(r => Convert.ToInt64(r["id_usuario"]))
            .ToList();
        var linqQ7 = report.Q7
            .OrderByDescending(r => r.PuntosAcumulados)
            .ThenBy(r => r.IdUsuario)
            .ToList();
        Assert.Equal(sqlQ7.Count, linqQ7.Count);
        for (var i = 0; i < sqlQ7.Count; i++)
        {
            Assert.Equal(Convert.ToInt64(sqlQ7[i]["id_usuario"]), linqQ7[i].IdUsuario);
            Assert.Equal(Convert.ToInt32(sqlQ7[i]["dias_racha_actual"]), linqQ7[i].DiasRachaActual);
            Assert.Equal(Convert.ToInt32(sqlQ7[i]["total_logros_desbloqueados"]), linqQ7[i].TotalLogrosDesbloqueados);
            Assert.Equal(Convert.ToInt32(sqlQ7[i]["puntos_acumulados"]), linqQ7[i].PuntosAcumulados);
        }

        // Q8 (Clubes)
        var sqlQ8 = (await ExecuteRawSqlAsync(db, sqlQueries[7]))
            .OrderByDescending(r => Convert.ToInt32(r["total_miembros"]))
            .ThenByDescending(r => Convert.ToInt32(r["total_reuniones"]))
            .ThenBy(r => Convert.ToInt64(r["id_club_lectura"]))
            .ToList();
        var linqQ8 = report.Q8
            .OrderByDescending(r => r.TotalMiembros)
            .ThenByDescending(r => r.TotalReuniones)
            .ThenBy(r => r.IdClubLectura)
            .ToList();
        Assert.Equal(sqlQ8.Count, linqQ8.Count);
        for (var i = 0; i < sqlQ8.Count; i++)
        {
            Assert.Equal(Convert.ToInt64(sqlQ8[i]["id_club_lectura"]), linqQ8[i].IdClubLectura);
            Assert.Equal(Convert.ToInt32(sqlQ8[i]["total_miembros"]), linqQ8[i].TotalMiembros);
            Assert.Equal(Convert.ToInt32(sqlQ8[i]["total_libros_asignados"]), linqQ8[i].TotalLibrosAsignados);
            Assert.Equal(Convert.ToInt32(sqlQ8[i]["total_reuniones"]), linqQ8[i].TotalReuniones);
        }

        // Q9 (UNION ALL)
        var sqlQ9 = await ExecuteRawSqlAsync(db, sqlQueries[8]);
        Assert.Equal(sqlQ9.Count, report.Q9.Count);
        Assert.Equal(
            sqlQ9.Select(r => (Convert.ToString(r["origen_evento"]), Convert.ToString(r["tipo_evento"]), Convert.ToString(r["detalle"])))
                 .OrderBy(x => x.Item1).ThenBy(x => x.Item2).ThenBy(x => x.Item3),
            report.Q9.Select(r => ((string?)r.OrigenEvento, (string?)r.TipoEvento, (string?)r.Detalle))
                 .OrderBy(x => x.Item1).ThenBy(x => x.Item2).ThenBy(x => x.Item3));

        // Q10 (División relacional FISICO + EBOOK)
        var sqlQ10 = await ExecuteRawSqlAsync(db, sqlQueries[9]);
        Assert.Equal(
            sqlQ10.Select(r => Convert.ToInt64(r["id_usuario"])),
            report.Q10.Select(r => r.IdUsuario));
        Assert.True(report.Q10.Count >= 5);
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task E7b_B5B6B7B8B9_AndS05ClubMeetings_WorkEndToEnd_OnBothEngines(string engine)
    {
        await using var factory = CreateFactory(engine);

        long founderId = 0, memberId = 0;
        long? clubId = null, retoId = null, recId = null;
        string? generatedReportPath = null;

        try
        {
            founderId = await CreateTempUserAsync(factory.Services, $"e7b_f_{Guid.NewGuid():N}"[..18]);
            memberId = await CreateTempUserAsync(factory.Services, $"e7b_m_{Guid.NewGuid():N}"[..18]);

            long habitoId, canalId, eventoId, dispositivoId, libroId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var habito = new HabitoLectura
                {
                    IdUsuario = founderId,
                    NombreHabito = "Hábito E7b",
                    MinutosObjetivoDiario = 15,
                    FechaInicio = DateOnly.FromDateTime(DateTime.UtcNow),
                    ActivoHabito = true
                };
                db.HabitoLectura.Add(habito);

                var disp = new DispositivoUsuario
                {
                    IdUsuario = founderId,
                    NombreDispositivo = "Kindle E7b",
                    SistemaOperativo = "Linux",
                    HuellaDispositivo = Guid.NewGuid().ToString("N"),
                    EsConfiable = true,
                    UltimoAcceso = DateTime.UtcNow
                };
                db.DispositivoUsuario.Add(disp);
                await db.SaveChangesAsync();

                habitoId = habito.IdHabitoLectura;
                dispositivoId = disp.IdDispositivoUsuario;
                canalId = await db.CanalNotificacion.OrderBy(c => c.IdCanalNotificacion).Select(c => c.IdCanalNotificacion).FirstAsync();
                eventoId = await db.TipoEventoNotificacion.OrderBy(e => e.IdTipoEventoNotificacion).Select(e => e.IdTipoEventoNotificacion).FirstAsync();
                libroId = await db.Libro.OrderBy(l => l.IdLibro).Select(l => l.IdLibro).FirstAsync();
            }

            var founderClient = CreateClient(factory, founderId);
            var memberClient = CreateClient(factory, memberId);

            // B5: Recordatorio, preferencia, notificación y lectura
            var notifHtml = await founderClient.GetStringAsync("/Notifications");
            var notifToken = ExtractAntiForgeryToken(notifHtml, "CreateReminder");

            Assert.Equal(HttpStatusCode.Redirect, (await founderClient.PostAsync("/Notifications/CreateReminder", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = notifToken,
                ["idHabitoLectura"] = habitoId.ToString(),
                ["idCanalNotificacion"] = canalId.ToString(),
                ["horaRecordatorio"] = "20:00",
                ["frecuencia"] = "DIARIO"
            }))).StatusCode);

            Assert.Equal(HttpStatusCode.Redirect, (await founderClient.PostAsync("/Notifications/SetPreference", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = notifToken,
                ["idCanalNotificacion"] = canalId.ToString(),
                ["idTipoEventoNotificacion"] = eventoId.ToString(),
                ["habilitado"] = "true"
            }))).StatusCode);

            // B8 + S05: Club, rol FUNDADOR vs MIEMBRO, 403 al miembro al convocar, 201 al fundador, notificaciones + asistencia + mensajes + retos + recomendación
            var clubsHtml = await founderClient.GetStringAsync("/Clubs");
            var clubTokenFounder = ExtractAntiForgeryToken(clubsHtml);
            var clubName = $"ClubE7b_{Guid.NewGuid():N}"[..20];

            Assert.Equal(HttpStatusCode.Redirect, (await founderClient.PostAsync("/Clubs/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = clubTokenFounder,
                ["nombreClub"] = clubName,
                ["privacidad"] = "PUBLICO",
                ["limiteMiembros"] = "20"
            }))).StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                clubId = await db.ClubLectura.Where(c => c.NombreClub == clubName).Select(c => c.IdClubLectura).FirstAsync();
            }

            var memberClubsHtml = await memberClient.GetStringAsync("/Clubs");
            var clubTokenMember = ExtractAntiForgeryToken(memberClubsHtml);

            Assert.Equal(HttpStatusCode.Redirect, (await memberClient.PostAsync("/Clubs/Join", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = clubTokenMember,
                ["idClubLectura"] = clubId.Value.ToString()
            }))).StatusCode);

            // S05: MIEMBRO común intenta convocar reunión -> 403 Forbidden
            var forbiddenResp = await memberClient.PostAsJsonAsync("/api/clubs/meetings", new
            {
                idClubLectura = clubId.Value,
                tituloReunion = "Reunión no autorizada",
                fechaReunion = DateTime.UtcNow.AddDays(2),
                modalidad = "VIRTUAL"
            });
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

            // S05: FUNDADOR convoca reunión -> 201 Created, total_invitados == 2, auditoría y notificaciones
            var okMeetingResp = await founderClient.PostAsJsonAsync("/api/clubs/meetings", new
            {
                idClubLectura = clubId.Value,
                tituloReunion = "Sesión E7b S05",
                fechaReunion = DateTime.UtcNow.AddDays(3),
                modalidad = "VIRTUAL",
                enlaceOLugar = "https://meet.local/e7b"
            });
            Assert.Equal(HttpStatusCode.Created, okMeetingResp.StatusCode);
            var meetingJson = await okMeetingResp.Content.ReadFromJsonAsync<JsonElement>();
            var reunionId = meetingJson.GetProperty("reunion_id").GetInt64();
            Assert.Equal(2, meetingJson.GetProperty("total_invitados").GetInt32());

            long founderNotifId, msgId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                Assert.True(await db.AuditoriaTransaccion.AnyAsync(a => a.NombreTabla == "reunion_club" && a.IdRegistroAfectado == reunionId));

                var nF = await db.Notificacion.FirstOrDefaultAsync(n => n.IdUsuario == founderId);
                var nM = await db.Notificacion.FirstOrDefaultAsync(n => n.IdUsuario == memberId);
                Assert.NotNull(nF);
                Assert.NotNull(nM);
                founderNotifId = nF!.IdNotificacion;
            }

            // Marcar notificación como leída (B5)
            await founderClient.PostAsync("/Notifications/MarkRead", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = notifToken,
                ["idNotificacion"] = founderNotifId.ToString()
            }));

            // Confirmar asistencia, publicar y moderar mensaje (B8)
            await memberClient.PostAsync("/Clubs/ConfirmAttendance", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = clubTokenMember,
                ["idReunionClub"] = reunionId.ToString(),
                ["estadoAsistencia"] = "CONFIRMADA"
            }));
            await memberClient.PostAsync("/Clubs/PostMessage", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = clubTokenMember,
                ["idClubLectura"] = clubId.Value.ToString(),
                ["contenido"] = "Mensaje de prueba E7b"
            }));

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                msgId = await db.MensajeClub.Where(m => m.IdClubLectura == clubId.Value).Select(m => m.IdMensajeClub).FirstAsync();
            }

            await founderClient.PostAsync("/Clubs/ModerateMessage", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = clubTokenFounder,
                ["idMensajeClub"] = msgId.ToString()
            }));

            // B6: Evaluar logros tras crear club -> ANFITRION_CLUB (+300 pts, Explorador)
            await founderClient.PostAsync("/Notifications/EvaluateAchievements", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = notifToken
            }));

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                Assert.True(await db.LogroUsuario.AnyAsync(lu => lu.IdUsuario == founderId && lu.IdLogroNavigation.CodigoLogro == "ANFITRION_CLUB"));
                Assert.True(await db.MovimientoPuntos.Where(m => m.IdUsuario == founderId).SumAsync(m => m.CantidadPuntos) >= 300);
            }

            // Reto + recomendación + seguir
            await founderClient.PostAsync("/Clubs/CreateChallenge", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = clubTokenFounder,
                ["nombreReto"] = "Reto E7b",
                ["metaLibros"] = "3",
                ["fechaInicio"] = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd"),
                ["fechaFin"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)).ToString("yyyy-MM-dd")
            }));
            await founderClient.PostAsync("/Clubs/RecommendBook", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = clubTokenFounder,
                ["idUsuarioReceptor"] = memberId.ToString(),
                ["idLibro"] = libroId.ToString(),
                ["mensaje"] = "Muy recomendado"
            }));

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                retoId = await db.RetoLectura.Where(r => r.IdUsuario == founderId).Select(r => r.IdRetoLectura).FirstAsync();
                recId = await db.RecomendacionLibro.Where(r => r.IdUsuarioEmisor == founderId).Select(r => r.IdRecomendacionLibro).FirstAsync();
            }

            // B7 & B9: Estadísticas personales (usuario normal NO ve Q1-Q10), reporte CSV, sincronización y menú agrupado
            var statsHtml = WebUtility.HtmlDecode(await founderClient.GetStringAsync("/Stats"));
            Assert.DoesNotContain("Consultas LINQ Equivalentes", statsHtml);
            Assert.DoesNotContain("Q10 · División relacional", statsHtml);
            Assert.Contains("Mi lectura", statsHtml);
            Assert.Contains("Comunidad", statsHtml);
            Assert.Contains("Legal", statsHtml);
            Assert.DoesNotContain("Administración", statsHtml);
            var statsToken = ExtractAntiForgeryToken(statsHtml, "Consolidate");

            await founderClient.PostAsync("/Stats/Consolidate", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = statsToken
            }));
            var reportResp = await founderClient.GetAsync("/Stats/DownloadReport?format=CSV");
            Assert.Equal(HttpStatusCode.OK, reportResp.StatusCode);
            Assert.Contains("Anio,Mes,Nivel", await reportResp.Content.ReadAsStringAsync());

            await founderClient.PostAsync("/Stats/SyncDevice", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = statsToken,
                ["idDispositivoUsuario"] = dispositivoId.ToString(),
                ["tipoSincronizacion"] = "INCREMENTAL"
            }));

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                Assert.True(await db.EstadisticaDiaria.AnyAsync(d => d.IdUsuario == founderId));
                Assert.True(await db.EstadisticaMensual.AnyAsync(m => m.IdUsuario == founderId));
                Assert.True(await db.SincronizacionDispositivo.AnyAsync(s => s.IdDispositivoUsuario == dispositivoId));
                var rep = await db.ReporteGenerado.FirstAsync(r => r.IdUsuario == founderId);
                generatedReportPath = rep.RutaArchivo;
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(generatedReportPath) && File.Exists(generatedReportPath))
            {
                File.Delete(generatedReportPath);
            }

            await CleanupE7bArtifactsAsync(factory.Services, founderId, memberId, clubId, retoId, recId);
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task Stats_GlobalAlgebraQueries_RestrictedToAdmin_HiddenAndForbiddenForLectorEstandar(string engine)
    {
        await using var factory = CreateFactory(engine);

        long lectorEstandarId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
            lectorEstandarId = await db.UsuarioRol
                .Where(ur => ur.IdRolNavigation.CodigoRol == "LECTOR_ESTANDAR")
                .OrderBy(ur => ur.IdUsuario)
                .Select(ur => ur.IdUsuario)
                .FirstAsync();
        }

        // LECTOR_ESTANDAR: puede ver sus propias estadísticas, pero NO ve Q1-Q10 ni puede acceder a /Stats/RelationalAlgebra
        var lectorClient = CreateClient(factory, lectorEstandarId);
        var lectorStatsHtml = WebUtility.HtmlDecode(await lectorClient.GetStringAsync("/Stats"));
        Assert.Contains("Minutos totales leídos", lectorStatsHtml);
        Assert.DoesNotContain("Consultas LINQ Equivalentes", lectorStatsHtml);
        Assert.DoesNotContain("Q1 · Usuarios activos", lectorStatsHtml);
        Assert.DoesNotContain("Administración", lectorStatsHtml);
        Assert.Contains("Mi lectura", lectorStatsHtml);
        Assert.Contains("Comunidad", lectorStatsHtml);
        Assert.Contains("Legal", lectorStatsHtml);

        var forbiddenGlobalResp = await lectorClient.GetAsync("/Stats/RelationalAlgebra");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenGlobalResp.StatusCode);

        // ADMIN_SISTEMA (id=1): sí ve las 10 consultas LINQ Q1-Q10, el menú Administración y accede a /Stats/RelationalAlgebra
        var adminClient = CreateClient(factory, 1);
        var adminStatsHtml = WebUtility.HtmlDecode(await adminClient.GetStringAsync("/Stats"));
        Assert.Contains("Consultas LINQ Equivalentes", adminStatsHtml);
        Assert.Contains("Q10 · División relacional", adminStatsHtml);
        Assert.Contains("Administración", adminStatsHtml);
        Assert.Contains("Panel A1–B9", adminStatsHtml);
        Assert.Contains("Hot-Swap", adminStatsHtml);

        var okGlobalResp = await adminClient.GetAsync("/Stats/RelationalAlgebra");
        Assert.Equal(HttpStatusCode.OK, okGlobalResp.StatusCode);
    }

    private static async Task<long> CreateTempUserAsync(IServiceProvider services, string username)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
        var u = new Usuario
        {
            NombreUsuario = username,
            Correo = $"{username}@test.local",
            CorreoConfirmado = true,
            Descripcion = "Usuario temporal E7b"
        };
        db.Usuario.Add(u);
        await db.SaveChangesAsync();
        return u.IdUsuario;
    }

    private static async Task CleanupE7bArtifactsAsync(
        IServiceProvider services,
        long founderId,
        long memberId,
        long? clubId,
        long? retoId,
        long? recId)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

        var userIds = new[] { founderId, memberId }.Where(id => id > 20).ToList();
        var reunionIds = clubId.HasValue
            ? await db.ReunionClub.IgnoreQueryFilters().Where(r => r.IdClubLectura == clubId.Value).Select(r => r.IdReunionClub).ToListAsync()
            : [];

        var audIds = await db.AuditoriaTransaccion.IgnoreQueryFilters()
            .Where(a =>
                (a.IdUsuario.HasValue && userIds.Contains(a.IdUsuario.Value)) ||
                userIds.Contains(a.CreadoPor) ||
                (a.NombreTabla == "usuario" && userIds.Contains(a.IdRegistroAfectado)) ||
                (reunionIds.Count > 0 && a.NombreTabla == "reunion_club" && reunionIds.Contains(a.IdRegistroAfectado)))
            .Select(a => a.IdAuditoriaTransaccion)
            .Distinct()
            .ToListAsync();

        if (audIds.Count > 0)
        {
            await db.AuditoriaDetalleCambio.IgnoreQueryFilters().Where(d => audIds.Contains(d.IdAuditoriaTransaccion)).ExecuteDeleteAsync();
            await db.AuditoriaTransaccion.IgnoreQueryFilters().Where(a => audIds.Contains(a.IdAuditoriaTransaccion)).ExecuteDeleteAsync();
        }

        if (recId.HasValue)
        {
            await db.RecomendacionLibro.IgnoreQueryFilters().Where(r => r.IdRecomendacionLibro == recId.Value).ExecuteDeleteAsync();
        }
        if (retoId.HasValue)
        {
            await db.ParticipanteReto.IgnoreQueryFilters().Where(p => p.IdRetoLectura == retoId.Value).ExecuteDeleteAsync();
            await db.RetoLectura.IgnoreQueryFilters().Where(r => r.IdRetoLectura == retoId.Value).ExecuteDeleteAsync();
        }
        if (clubId.HasValue)
        {
            if (reunionIds.Count > 0)
            {
                await db.AsistenciaReunion.IgnoreQueryFilters().Where(a => reunionIds.Contains(a.IdReunionClub)).ExecuteDeleteAsync();
                await db.ReunionClub.IgnoreQueryFilters().Where(r => r.IdClubLectura == clubId.Value).ExecuteDeleteAsync();
            }
            await db.MensajeClub.IgnoreQueryFilters().Where(m => m.IdClubLectura == clubId.Value).ExecuteDeleteAsync();
            await db.LibroClub.IgnoreQueryFilters().Where(l => l.IdClubLectura == clubId.Value).ExecuteDeleteAsync();
            await db.MiembroClub.IgnoreQueryFilters().Where(m => m.IdClubLectura == clubId.Value).ExecuteDeleteAsync();
            await db.ClubLectura.IgnoreQueryFilters().Where(c => c.IdClubLectura == clubId.Value).ExecuteDeleteAsync();
        }

        if (userIds.Count > 0)
        {
            var habIds = await db.HabitoLectura.IgnoreQueryFilters().Where(h => userIds.Contains(h.IdUsuario)).Select(h => h.IdHabitoLectura).ToListAsync();
            var dispIds = await db.DispositivoUsuario.IgnoreQueryFilters().Where(d => userIds.Contains(d.IdUsuario)).Select(d => d.IdDispositivoUsuario).ToListAsync();

            if (habIds.Count > 0)
            {
                await db.Recordatorio.IgnoreQueryFilters().Where(r => r.IdHabitoLectura.HasValue && habIds.Contains(r.IdHabitoLectura.Value)).ExecuteDeleteAsync();
                await db.HabitoLectura.IgnoreQueryFilters().Where(h => habIds.Contains(h.IdHabitoLectura)).ExecuteDeleteAsync();
            }
            if (dispIds.Count > 0)
            {
                await db.SincronizacionDispositivo.IgnoreQueryFilters().Where(s => dispIds.Contains(s.IdDispositivoUsuario)).ExecuteDeleteAsync();
                await db.DispositivoUsuario.IgnoreQueryFilters().Where(d => dispIds.Contains(d.IdDispositivoUsuario)).ExecuteDeleteAsync();
            }

            await db.Notificacion.IgnoreQueryFilters().Where(n => userIds.Contains(n.IdUsuario)).ExecuteDeleteAsync();
            await db.PreferenciaNotificacion.IgnoreQueryFilters().Where(p => userIds.Contains(p.IdUsuario)).ExecuteDeleteAsync();
            await db.MovimientoPuntos.IgnoreQueryFilters().Where(m => userIds.Contains(m.IdUsuario)).ExecuteDeleteAsync();
            await db.LogroUsuario.IgnoreQueryFilters().Where(l => userIds.Contains(l.IdUsuario)).ExecuteDeleteAsync();
            await db.EstadisticaDiaria.IgnoreQueryFilters().Where(d => userIds.Contains(d.IdUsuario)).ExecuteDeleteAsync();
            await db.EstadisticaMensual.IgnoreQueryFilters().Where(m => userIds.Contains(m.IdUsuario)).ExecuteDeleteAsync();
            await db.ReporteGenerado.IgnoreQueryFilters().Where(r => userIds.Contains(r.IdUsuario)).ExecuteDeleteAsync();
            await db.Usuario.IgnoreQueryFilters().Where(u => userIds.Contains(u.IdUsuario)).ExecuteDeleteAsync();
        }
    }
}
