using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookTracker.Tests;

public class E7aReadingReviewsHabitsTests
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
                new(ClaimTypes.Name, $"reader_{actorId}"),
                new("bt:session_hash", "e7a-db-verify")
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "E7aScheme"));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "E7aScheme")));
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
                    options.DefaultAuthenticateScheme = "E7aScheme";
                    options.DefaultChallengeScheme = "E7aScheme";
                    options.DefaultForbidScheme = "E7aScheme";
                })
                .AddScheme<AuthenticationSchemeOptions, ActorHeaderAuthHandler>("E7aScheme", _ => { });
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

    private static string GenerateValidIsbn13(int seedOffset)
    {
        var num = (Math.Abs(Environment.TickCount + seedOffset) % 89999) + 10000;
        var base12 = $"9789980{num:D5}";
        var sum = 0;
        for (var i = 0; i < 12; i++) sum += (base12[i] - '0') * (i % 2 == 0 ? 1 : 3);
        var check = (10 - (sum % 10)) % 10;
        return base12 + check;
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task E7a_ReadingSessionsS04_NotesPrivacy_ReviewsAndHabits_WorkEndToEnd(string engine)
    {
        await using var factory = CreateFactory(engine);

        long readerAId = 0, readerBId = 0, tempLibroId = 0, tempEdicionId = 0;
        string? noteAttachmentPath = null;

        try
        {
            // 1. Preparar dos lectores temporales + 1 libro/edición temporal de 200 páginas
            readerAId = await CreateTempUserAsync(factory.Services, $"e7a_a_{Guid.NewGuid():N}"[..18]);
            readerBId = await CreateTempUserAsync(factory.Services, $"e7a_b_{Guid.NewGuid():N}"[..18]);
            (tempLibroId, tempEdicionId) = await CreateTempBookWithGenreAsync(factory.Services, GenerateValidIsbn13(engine == HotSwapOptions.PostgresEngine ? 17 : 29));

            long idEjemplarA;
            long idTipoNota, idCriterio1, idCriterio2, idTipoMetaPag;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var estadoPorLeer = await db.EstadoLectura.FirstAsync(e => e.CodigoEstado == "POR_LEER");
                var ej = new EjemplarUsuario
                {
                    IdUsuario = readerAId,
                    IdEdicion = tempEdicionId,
                    IdEstadoLectura = estadoPorLeer.IdEstadoLectura,
                    EsFavorito = false,
                    FechaAltaBiblioteca = DateOnly.FromDateTime(DateTime.UtcNow),
                    Descripcion = "Ejemplar E7a"
                };
                db.EjemplarUsuario.Add(ej);
                await db.SaveChangesAsync();
                idEjemplarA = ej.IdEjemplarUsuario;

                idTipoNota = await db.TipoNota.Select(t => t.IdTipoNota).FirstAsync();
                var criterios = await db.CriterioCalificacion.OrderBy(c => c.IdCriterioCalificacion).Take(2).ToListAsync();
                idCriterio1 = criterios[0].IdCriterioCalificacion;
                idCriterio2 = criterios[1].IdCriterioCalificacion;
                idTipoMetaPag = await db.TipoMeta.Where(t => t.CodigoTipo == "PAGINAS_MES").Select(t => t.IdTipoMeta).FirstAsync();
            }

            var clientA = CreateClient(factory, readerAId);
            var clientB = CreateClient(factory, readerBId);

            // Verificar cambio de menú: "Mi cuenta (<usuario>)" en lugar de "2FA (<usuario>)"
            var homeHtml = WebUtility.HtmlDecode(await clientA.GetStringAsync("/"));
            Assert.Contains($"Mi cuenta (reader_{readerAId})", homeHtml);
            Assert.DoesNotContain($"2FA (reader_{readerAId})", homeHtml);

            // 2. B4: Crear meta (100 págs/mes) y hábito diario (20 min/día) para readerA
            var habitsHtml = await clientA.GetStringAsync("/Habits");
            var habitToken = ExtractAntiForgeryToken(habitsHtml, "CreateMeta");

            var metaPost = await clientA.PostAsync("/Habits/CreateMeta", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = habitToken,
                ["NewMeta.IdTipoMeta"] = idTipoMetaPag.ToString(),
                ["NewMeta.TituloMeta"] = "Meta E7a 100 páginas",
                ["NewMeta.ValorObjetivo"] = "100",
                ["NewMeta.FechaInicio"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
                ["NewMeta.FechaFin"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)).ToString("yyyy-MM-dd")
            }));
            Assert.Equal(HttpStatusCode.Redirect, metaPost.StatusCode);

            var habPost = await clientA.PostAsync("/Habits/CreateHabito", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = habitToken,
                ["NewHabito.NombreHabito"] = "Lectura E7a",
                ["NewHabito.MinutosObjetivoDiario"] = "20",
                ["NewHabito.DiaSemana"] = "2",
                ["NewHabito.HoraProgramada"] = "20:00"
            }));
            Assert.Equal(HttpStatusCode.Redirect, habPost.StatusCode);

            // 3. B1 (S04): Sesión con cronómetro (30 min totales - 10 min pausa = 20 min netos, 60 págs -> 3.00 PPM, 30%)
            // Las dos sesiones no se cruzan (una persona no lee dos sesiones a la vez)
            var tIni = DateTime.UtcNow.AddMinutes(-55);
            var tFin = tIni.AddMinutes(30);
            var tFin2 = DateTime.UtcNow;
            var pausasJson = JsonSerializer.Serialize(new[]
            {
                new { horaInicio = tIni.AddMinutes(5), horaFin = tIni.AddMinutes(15), segundosPausa = 600, motivo = "Café" }
            });

            var s04Resp1 = await clientA.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = idEjemplarA,
                fechaInicio = tIni,
                fechaFin = tFin,
                paginaInicio = 0,
                paginaFin = 60,
                pausasJson,
                nuevoLugarNombre = "Sala E7a",
                descripcion = "Primera sesión S04"
            });
            Assert.Equal(HttpStatusCode.Created, s04Resp1.StatusCode);
            var s04Body1 = await s04Resp1.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(20, s04Body1.GetProperty("net_minutes").GetInt32());
            Assert.Equal(3.00m, s04Body1.GetProperty("pages_per_minute").GetDecimal());
            Assert.Equal(30.00m, s04Body1.GetProperty("progress_percentage").GetDecimal());
            Assert.Equal(1, s04Body1.GetProperty("new_streak").GetInt32());
            Assert.False(s04Body1.GetProperty("book_completed").GetBoolean());

            // Segunda sesión concluyendo las 200 páginas (100% -> LEIDO + PRIMER_LIBRO + Meta CUMPLIDA)
            var s04Resp2 = await clientA.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = idEjemplarA,
                fechaInicio = tFin2.AddMinutes(-20),
                fechaFin = tFin2,
                paginaInicio = 60,
                paginaFin = 200,
                descripcion = "Cierre 100% S04"
            });
            Assert.Equal(HttpStatusCode.Created, s04Resp2.StatusCode);
            var s04Body2 = await s04Resp2.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(100.00m, s04Body2.GetProperty("progress_percentage").GetDecimal());
            Assert.True(s04Body2.GetProperty("book_completed").GetBoolean());
            Assert.True(s04Body2.GetProperty("achievement_unlocked").GetBoolean());

            long idCicloA;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var ciclo = await db.CicloLectura.FirstAsync(c => c.IdEjemplarUsuario == idEjemplarA && c.NumeroLectura == 1);
                idCicloA = ciclo.IdCicloLectura;
                Assert.Equal("COMPLETADO", ciclo.EstadoCiclo);

                var meta = await db.MetaLectura.Include(m => m.ProgresoMeta).FirstAsync(m => m.IdUsuario == readerAId);
                Assert.Equal("CUMPLIDA", meta.EstadoMeta);
                Assert.True(meta.ProgresoMeta.Max(p => p.ValorAcumulado) >= 200);
            }

            // Iniciar ciclo de relectura (#2)
            var readingHtmlA = await clientA.GetStringAsync($"/Reading?idEjemplar={idEjemplarA}");
            var readTokenA = ExtractAntiForgeryToken(readingHtmlA);
            var rereadResp = await clientA.PostAsync("/Reading/StartCycle", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = readTokenA,
                ["idEjemplarUsuario"] = idEjemplarA.ToString(),
                ["esRelectura"] = "true"
            }));
            Assert.Equal(HttpStatusCode.Redirect, rereadResp.StatusCode);

            // 4. B2: Nota privada (con adjunto PNG) vs Nota pública + Cita; readerB NO debe ver la privada
            var privateNoteSecret = $"SecretoPrivado_{Guid.NewGuid():N}";
            var publicNoteText = $"NotaPublica_{Guid.NewGuid():N}";

            var pngHeader = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
            using (var privForm = new MultipartFormDataContent
            {
                { new StringContent(readTokenA), "__RequestVerificationToken" },
                { new StringContent(idEjemplarA.ToString()), "idEjemplar" },
                { new StringContent(idCicloA.ToString()), "IdCicloLectura" },
                { new StringContent(idTipoNota.ToString()), "IdTipoNota" },
                { new StringContent("Mi Nota Privada E7a"), "TituloNota" },
                { new StringContent(privateNoteSecret), "Contenido" },
                { new StringContent("42"), "NumeroPagina" },
                { new StringContent("true"), "EsPrivada" }
            })
            {
                var imgContent = new ByteArrayContent(pngHeader);
                imgContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                privForm.Add(imgContent, "Adjunto", "evidencia.png");
                var respPriv = await clientA.PostAsync("/Reading/CreateNote", privForm);
                Assert.Equal(HttpStatusCode.Redirect, respPriv.StatusCode);
            }

            var respPub = await clientA.PostAsync("/Reading/CreateNote", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = readTokenA,
                ["idEjemplar"] = idEjemplarA.ToString(),
                ["IdCicloLectura"] = idCicloA.ToString(),
                ["IdTipoNota"] = idTipoNota.ToString(),
                ["TituloNota"] = "Mi Nota Pública E7a",
                ["Contenido"] = publicNoteText,
                ["EsPrivada"] = "false"
            }));
            Assert.Equal(HttpStatusCode.Redirect, respPub.StatusCode);

            long idAdjuntoPriv;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var adj = await db.AdjuntoNota
                    .FirstAsync(a => a.IdNotaNavigation.IdCicloLectura == idCicloA);
                idAdjuntoPriv = adj.IdAdjuntoNota;
                noteAttachmentPath = adj.RutaArchivo;
            }

            // El dueño ve su adjunto privado (en línea, no como descarga); readerB es regresado a Lectura sin la imagen y no ve privateNoteSecret
            var ownerImgResp = await clientA.GetAsync($"/Reading/NoteAttachment/{idAdjuntoPriv}");
            Assert.Equal(HttpStatusCode.OK, ownerImgResp.StatusCode);
            Assert.Equal("image/png", ownerImgResp.Content.Headers.ContentType?.MediaType);
            Assert.Equal("inline", ownerImgResp.Content.Headers.ContentDisposition?.DispositionType);

            var readingHtmlB = WebUtility.HtmlDecode(await clientB.GetStringAsync("/Reading"));
            Assert.Contains(publicNoteText, readingHtmlB);
            Assert.DoesNotContain(privateNoteSecret, readingHtmlB);
            var foreignImgResp = await clientB.GetAsync($"/Reading/NoteAttachment/{idAdjuntoPriv}");
            Assert.Equal(HttpStatusCode.Redirect, foreignImgResp.StatusCode);
            Assert.StartsWith("/Reading", foreignImgResp.Headers.Location?.OriginalString);
            Assert.NotEqual("image/png", foreignImgResp.Content.Headers.ContentType?.MediaType);

            // Adjuntos de los datos de muestra (02 DML, ruta virtual /vault/notas/): la imagen existe y se sirve
            var sampleImgResp = await clientB.GetAsync("/Reading/NoteAttachment/1");
            Assert.Equal(HttpStatusCode.OK, sampleImgResp.StatusCode);
            Assert.Equal("image/png", sampleImgResp.Content.Headers.ContentType?.MediaType);
            var sampleBytes = await sampleImgResp.Content.ReadAsByteArrayAsync();
            Assert.True(sampleBytes.Length > 1000 && sampleBytes[0] == 0x89 && sampleBytes[1] == (byte)'P', "La imagen de muestra debe ser un PNG válido");

            // 5. B3: Reseña pública con criterios y spoiler + reseña privada oculta a readerB + reacción + comentario + baja lógica
            var revHtmlA = await clientA.GetStringAsync("/Reviews");
            var revTokenA = ExtractAntiForgeryToken(revHtmlA);
            var spoilerBody = $"SpoilerOculto_{Guid.NewGuid():N}";
            var privateReviewText = $"ResenaPrivada_{Guid.NewGuid():N}";

            var submitPub = await clientA.PostAsync("/Reviews/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = revTokenA,
                ["NewReview.IdCicloLectura"] = idCicloA.ToString(),
                ["NewReview.TituloResena"] = "Reseña Pública E7a",
                ["NewReview.ContenidoResena"] = spoilerBody,
                ["NewReview.PuntajeGlobal"] = "3.0",
                ["NewReview.Visibilidad"] = "PUBLICO",
                ["NewReview.ContieneSpoilers"] = "true",
                ["NewReview.Criterios[0].IdCriterioCalificacion"] = idCriterio1.ToString(),
                ["NewReview.Criterios[0].NombreCriterio"] = "Crit1",
                ["NewReview.Criterios[0].Puntaje"] = "5.0",
                ["NewReview.Criterios[1].IdCriterioCalificacion"] = idCriterio2.ToString(),
                ["NewReview.Criterios[1].NombreCriterio"] = "Crit2",
                ["NewReview.Criterios[1].Puntaje"] = "4.0"
            }));
            Assert.Equal(HttpStatusCode.Redirect, submitPub.StatusCode);

            var submitPriv = await clientA.PostAsync("/Reviews/Submit", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = revTokenA,
                ["NewReview.IdCicloLectura"] = idCicloA.ToString(),
                ["NewReview.TituloResena"] = "Reseña Privada E7a",
                ["NewReview.ContenidoResena"] = privateReviewText,
                ["NewReview.PuntajeGlobal"] = "4.5",
                ["NewReview.Visibilidad"] = "PRIVADO"
            }));
            Assert.Equal(HttpStatusCode.Redirect, submitPriv.StatusCode);

            long idResenaPub;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var resPub = await db.Resena.FirstAsync(r => r.IdCicloLectura == idCicloA && r.Visibilidad == "PUBLICO");
                idResenaPub = resPub.IdResena;
                var cal = await db.Calificacion.FirstAsync(c => c.IdCicloLectura == idCicloA);
                Assert.Equal(4.50m, cal.PuntajeGlobal);
            }

            var revHtmlB = WebUtility.HtmlDecode(await clientB.GetStringAsync($"/Reviews?idLibro={tempLibroId}"));
            Assert.Contains("Reseña Pública E7a", revHtmlB);
            Assert.Contains("Contiene spoilers", revHtmlB);
            Assert.DoesNotContain(privateReviewText, revHtmlB);

            var revTokenB = ExtractAntiForgeryToken(revHtmlB, "React");
            await clientB.PostAsync("/Reviews/React", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = revTokenB,
                ["idResena"] = idResenaPub.ToString(),
                ["tipoReaccion"] = "UTIL",
                ["idLibro"] = tempLibroId.ToString()
            }));
            await clientB.PostAsync("/Reviews/Comment", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = revTokenB,
                ["idResena"] = idResenaPub.ToString(),
                ["contenido"] = "Excelente análisis E7a",
                ["idLibro"] = tempLibroId.ToString()
            }));

            // Autor desactiva reseña pública (baja lógica INACTIVO)
            var delResp = await clientA.PostAsync("/Reviews/DeactivateReview", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = revTokenA,
                ["idResena"] = idResenaPub.ToString()
            }));
            Assert.Equal(HttpStatusCode.Redirect, delResp.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var inactive = await db.Resena.IgnoreQueryFilters().FirstAsync(r => r.IdResena == idResenaPub);
                Assert.Equal("INACTIVO", inactive.Estatus);
            }
        }
        finally
        {
            if (!string.IsNullOrEmpty(noteAttachmentPath) && File.Exists(noteAttachmentPath))
            {
                File.Delete(noteAttachmentPath);
            }

            await CleanupE7aArtifactsAsync(factory.Services, readerAId, readerBId, tempLibroId);
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task E7a_B1Fixes_PercentageRecalculation_CompletedCycleBlock_MexicoTimeAndPauses_WorkProperly(string engine)
    {
        await using var factory = CreateFactory(engine);
        long userId = 0, bookId = 0, edId = 0;

        try
        {
            userId = await CreateTempUserAsync(factory.Services, $"e7a_fix_{Guid.NewGuid():N}"[..18]);
            (bookId, edId) = await CreateTempBookWithGenreAsync(factory.Services, GenerateValidIsbn13(engine == HotSwapOptions.PostgresEngine ? 501 : 601), numeroPaginas: 496);

            long ejId, cicloId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var estadoLeyendo = await db.EstadoLectura.FirstAsync(e => e.CodigoEstado == "LEYENDO");
                var ej = new EjemplarUsuario
                {
                    IdUsuario = userId,
                    IdEdicion = edId,
                    IdEstadoLectura = estadoLeyendo.IdEstadoLectura,
                    FechaAltaBiblioteca = DateOnly.FromDateTime(DateTime.UtcNow)
                };
                db.EjemplarUsuario.Add(ej);
                await db.SaveChangesAsync();
                ejId = ej.IdEjemplarUsuario;

                var ciclo = new CicloLectura
                {
                    IdEjemplarUsuario = ejId,
                    NumeroLectura = 1,
                    FechaInicio = DateOnly.FromDateTime(DateTime.UtcNow),
                    EstadoCiclo = "EN_CURSO"
                };
                db.CicloLectura.Add(ciclo);
                await db.SaveChangesAsync();
                cicloId = ciclo.IdCicloLectura;

                // Caso 2: Dato guardado erróneo en BD (23.00% cuando pág. actual = 40 / 496 => debe mostrar 8.06%)
                db.ProgresoLectura.Add(new ProgresoLectura
                {
                    IdCicloLectura = cicloId,
                    PaginaActual = 40,
                    PorcentajeAvance = 23.00m,
                    FechaRegistro = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
            }

            var client = CreateClient(factory, userId);

            // 2) Recálculo en vivo de porcentaje (40 / 496 = 8.06%, nunca 23%) + 5) aviso de cronómetro + 1) reinicio de pausas en JS
            var dashHtml = WebUtility.HtmlDecode(await client.GetStringAsync($"/Reading?idEjemplar={ejId}"));
            Assert.Contains("Pág. 40 / 496 (8.06%)", dashHtml);
            Assert.DoesNotContain("(23%)", dashHtml);
            Assert.Contains("Hora México", dashHtml);
            Assert.Contains("Sesión terminada", dashHtml);
            Assert.Contains("Terminar sesión", dashHtml);
            Assert.DoesNotContain("Aplicar al formulario", dashHtml);
            Assert.Contains("pauses.length = 0;", dashHtml);
            Assert.Contains("inputPausas.value = '';", dashHtml);
            Assert.Matches("<input name=\"FechaInicio\"(?![^>]*value=)[^>]*>", dashHtml);
            Assert.Matches("<input name=\"FechaFin\"(?![^>]*value=)[^>]*>", dashHtml);
            Assert.Matches("<input name=\"PaginaFin\"(?![^>]*value=)[^>]*>", dashHtml);

            // 1) Aislamiento de pausas entre sesiones + 4) Conversión Hora México (11:27..11:47 -> 17:27Z..17:47Z en UTC-6)
            var formToken = ExtractAntiForgeryToken(dashHtml, "CompleteSession");
            var twoPauses = JsonSerializer.Serialize(new[]
            {
                new { horaInicio = "2026-11-27T17:30:00Z", horaFin = "2026-11-27T17:32:00Z", segundosPausa = 120, motivo = "Pausa 1" },
                new { horaInicio = "2026-11-27T17:40:00Z", horaFin = "2026-11-27T17:41:00Z", segundosPausa = 60, motivo = "Pausa 2" }
            });
            var mvcSessionResp = await client.PostAsync("/Reading/CompleteSession", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = formToken,
                ["IdEjemplarUsuario"] = ejId.ToString(),
                ["FechaInicio"] = "2026-11-27T11:27",
                ["FechaFin"] = "2026-11-27T11:47",
                ["PaginaInicio"] = "40",
                ["PaginaFin"] = "55",
                ["PausasJson"] = twoPauses
            }));
            Assert.Equal(HttpStatusCode.Redirect, mvcSessionResp.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var s = await db.SesionLectura
                    .Include(x => x.PausaSesionLectura)
                    .OrderByDescending(x => x.IdSesionLectura)
                    .FirstAsync(x => x.IdCicloLectura == cicloId);

                Assert.Equal(2, s.PausaSesionLectura.Count);
                Assert.Equal(17, s.FechaInicio.Hour);
                Assert.Equal(27, s.FechaInicio.Minute);
                Assert.Equal(17, s.FechaFin!.Value.Hour);
                Assert.Equal(47, s.FechaFin.Value.Minute);
                Assert.Equal(17, s.MinutosNetos); // 20 min - 3 min pausas = 17 min netos
            }

            var afterMvcHtml = WebUtility.HtmlDecode(await client.GetStringAsync($"/Reading?idEjemplar={ejId}"));
            Assert.Contains("11:27", afterMvcHtml);
            Assert.Contains("11:47", afterMvcHtml);

            // Segunda sesión sin pausas: debe quedar en 0 pausas (sin acumular las 2 anteriores) y marcar ciclo COMPLETADO al llegar a 496
            var completeResp = await client.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = ejId,
                fechaInicio = DateTime.UtcNow.AddMinutes(-60),
                fechaFin = DateTime.UtcNow.AddMinutes(-30),
                paginaInicio = 55,
                paginaFin = 496
            });
            Assert.Equal(HttpStatusCode.Created, completeResp.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var sessions = await db.SesionLectura.Include(x => x.PausaSesionLectura)
                    .Where(x => x.IdCicloLectura == cicloId)
                    .OrderBy(x => x.IdSesionLectura)
                    .ToListAsync();
                Assert.Equal(2, sessions.Count);
                Assert.Equal(2, sessions[0].PausaSesionLectura.Count);
                Assert.Empty(sessions[1].PausaSesionLectura);
            }

            // 3) Bloqueo si el ciclo activo está COMPLETADO
            var blockedApiResp = await client.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = ejId,
                fechaInicio = DateTime.UtcNow.AddMinutes(-10),
                fechaFin = DateTime.UtcNow,
                paginaInicio = 1,
                paginaFin = 5
            });
            Assert.Equal(HttpStatusCode.Conflict, blockedApiResp.StatusCode);
            var blockedJson = await blockedApiResp.Content.ReadAsStringAsync();
            Assert.Contains("relectura", blockedJson, StringComparison.OrdinalIgnoreCase);

            var completedHtml = WebUtility.HtmlDecode(await client.GetStringAsync($"/Reading?idEjemplar={ejId}"));
            Assert.Contains("Inicia un ciclo de relectura", completedHtml);
            Assert.Contains("Pág. 496 / 496 (100%)", completedHtml);

            // Tras iniciar ciclo de relectura, ya permite guardar nueva sesión
            var rereadToken = ExtractAntiForgeryToken(completedHtml, "StartCycle");
            var startReread = await client.PostAsync("/Reading/StartCycle", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = rereadToken,
                ["idEjemplarUsuario"] = ejId.ToString(),
                ["esRelectura"] = "true"
            }));
            Assert.Equal(HttpStatusCode.Redirect, startReread.StatusCode);

            var rereadSessionResp = await client.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = ejId,
                fechaInicio = DateTime.UtcNow.AddMinutes(-10),
                fechaFin = DateTime.UtcNow,
                paginaInicio = 0,
                paginaFin = 20
            });
            Assert.Equal(HttpStatusCode.Created, rereadSessionResp.StatusCode);

            // Una sesión que se cruza con otra ya guardada (p. ej. guardar dos veces) se rechaza
            var overlapResp = await client.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = ejId,
                fechaInicio = DateTime.UtcNow.AddMinutes(-25),
                fechaFin = DateTime.UtcNow.AddMinutes(-5),
                paginaInicio = 20,
                paginaFin = 35
            });
            Assert.Equal(HttpStatusCode.Conflict, overlapResp.StatusCode);
            Assert.Contains("se cruza", WebUtility.HtmlDecode(await overlapResp.Content.ReadAsStringAsync()), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await CleanupE7aArtifactsAsync(factory.Services, userId, 0, bookId);
        }
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task B1_SessionValidation_RejectsZeroDuration_AndUnderOneNetMinute_OnBothEngines(string engine)
    {
        await using var factory = CreateFactory(engine);
        long userId = 0, bookId = 0, edId = 0;

        try
        {
            userId = await CreateTempUserAsync(factory.Services, $"e7a_val_{Guid.NewGuid():N}"[..18]);
            (bookId, edId) = await CreateTempBookWithGenreAsync(factory.Services, GenerateValidIsbn13(engine == HotSwapOptions.PostgresEngine ? 701 : 801));

            long ejId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                var estadoPorLeer = await db.EstadoLectura.FirstAsync(e => e.CodigoEstado == "POR_LEER");
                var ej = new EjemplarUsuario
                {
                    IdUsuario = userId,
                    IdEdicion = edId,
                    IdEstadoLectura = estadoPorLeer.IdEstadoLectura,
                    FechaAltaBiblioteca = DateOnly.FromDateTime(DateTime.UtcNow)
                };
                db.EjemplarUsuario.Add(ej);
                await db.SaveChangesAsync();
                ejId = ej.IdEjemplarUsuario;
            }

            var client = CreateClient(factory, userId);

            // 1) Fin == Inicio (ej. 12:26 -> 12:26) debe rechazarse con 422
            var sameTime = new DateTime(2026, 11, 27, 18, 26, 0, DateTimeKind.Utc);
            var zeroDurationResp = await client.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = ejId,
                fechaInicio = sameTime,
                fechaFin = sameTime,
                paginaInicio = 0,
                paginaFin = 15
            });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, zeroDurationResp.StatusCode);
            Assert.Contains("estrictamente posterior", await zeroDurationResp.Content.ReadAsStringAsync());

            // 2) Menos de 1 minuto neto tras descontar pausas (60s totales - 30s pausa = 30s netos) debe rechazarse con 422
            var tStart = DateTime.UtcNow.AddSeconds(-60);
            var tEnd = tStart.AddSeconds(60);
            var underOneMinResp = await client.PostAsJsonAsync("/api/reading/sessions/complete", new
            {
                idEjemplarUsuario = ejId,
                fechaInicio = tStart,
                fechaFin = tEnd,
                paginaInicio = 0,
                paginaFin = 5,
                pausasJson = JsonSerializer.Serialize(new[]
                {
                    new { horaInicio = tStart.AddSeconds(10), horaFin = tStart.AddSeconds(40), segundosPausa = 30, motivo = "Pausa corta" }
                })
            });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, underOneMinResp.StatusCode);
            Assert.Contains("al menos 1 minuto neto", await underOneMinResp.Content.ReadAsStringAsync());

            // Verificar que no se persistió ninguna sesión inválida
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                Assert.False(await db.SesionLectura.AnyAsync(s => s.IdCicloLecturaNavigation.IdEjemplarUsuario == ejId));
            }
        }
        finally
        {
            await CleanupE7aArtifactsAsync(factory.Services, userId, 0, bookId);
        }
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
            Descripcion = "Usuario temporal E7a"
        };
        db.Usuario.Add(u);
        await db.SaveChangesAsync();

        var lectorRole = await db.Rol.FirstAsync(r => r.CodigoRol == "LECTOR_ESTANDAR");
        db.UsuarioRol.Add(new UsuarioRol
        {
            IdUsuario = u.IdUsuario,
            IdRol = lectorRole.IdRol,
            FechaAsignacion = DateTime.UtcNow,
            Descripcion = "Rol estándar para prueba E7a"
        });
        await db.SaveChangesAsync();
        return u.IdUsuario;
    }

    private static async Task<(long IdLibro, long IdEdicion)> CreateTempBookWithGenreAsync(
        IServiceProvider services,
        string isbn13,
        int numeroPaginas = 200)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
        var idEditorial = await db.Editorial.Select(e => e.IdEditorial).FirstAsync();
        var idIdioma = await db.Idioma.Select(i => i.IdIdioma).FirstAsync();
        var idFormato = await db.FormatoLibro.Select(f => f.IdFormatoLibro).FirstAsync();
        var idGenero = await db.Genero.Select(g => g.IdGenero).FirstAsync();

        var libro = new Libro
        {
            TituloOriginal = $"Libro E7a {Guid.NewGuid():N}"[..26],
            AnioPublicacionOriginal = 2024,
            Descripcion = "Temporal E7a"
        };
        db.Libro.Add(libro);
        await db.SaveChangesAsync();

        db.LibroGenero.Add(new LibroGenero { IdLibro = libro.IdLibro, IdGenero = idGenero });
        var ed = new Edicion
        {
            IdLibro = libro.IdLibro,
            IdEditorial = idEditorial,
            IdIdioma = idIdioma,
            IdFormatoLibro = idFormato,
            Isbn13 = isbn13,
            AnioEdicion = 2024,
            NumeroPaginas = numeroPaginas,
            Descripcion = "Edición temporal E7a"
        };
        db.Edicion.Add(ed);
        await db.SaveChangesAsync();

        return (libro.IdLibro, ed.IdEdicion);
    }

    private static async Task CleanupE7aArtifactsAsync(IServiceProvider services, long readerAId, long readerBId, long idLibro)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();

        var userIds = new[] { readerAId, readerBId }.Where(id => id > 20).ToList();
        if (userIds.Count > 0)
        {
            var ejIds = await db.EjemplarUsuario.IgnoreQueryFilters().Where(e => userIds.Contains(e.IdUsuario)).Select(e => e.IdEjemplarUsuario).ToListAsync();
            var cicloIds = ejIds.Count == 0 ? [] : await db.CicloLectura.IgnoreQueryFilters().Where(c => ejIds.Contains(c.IdEjemplarUsuario)).Select(c => c.IdCicloLectura).ToListAsync();
            var sesionIds = cicloIds.Count == 0 ? [] : await db.SesionLectura.IgnoreQueryFilters().Where(s => cicloIds.Contains(s.IdCicloLectura)).Select(s => s.IdSesionLectura).ToListAsync();
            var notaIds = cicloIds.Count == 0 ? [] : await db.Nota.IgnoreQueryFilters().Where(n => cicloIds.Contains(n.IdCicloLectura)).Select(n => n.IdNota).ToListAsync();
            var resenaIds = cicloIds.Count == 0 ? [] : await db.Resena.IgnoreQueryFilters().Where(r => cicloIds.Contains(r.IdCicloLectura)).Select(r => r.IdResena).ToListAsync();
            var calIds = cicloIds.Count == 0 ? [] : await db.Calificacion.IgnoreQueryFilters().Where(c => cicloIds.Contains(c.IdCicloLectura)).Select(c => c.IdCalificacion).ToListAsync();
            var metaIds = await db.MetaLectura.IgnoreQueryFilters().Where(m => userIds.Contains(m.IdUsuario)).Select(m => m.IdMetaLectura).ToListAsync();
            var habitoIds = await db.HabitoLectura.IgnoreQueryFilters().Where(h => userIds.Contains(h.IdUsuario)).Select(h => h.IdHabitoLectura).ToListAsync();
            var urIds = await db.UsuarioRol.IgnoreQueryFilters().Where(ur => userIds.Contains(ur.IdUsuario)).Select(ur => ur.IdUsuarioRol).ToListAsync();

            var audIds = await db.AuditoriaTransaccion.IgnoreQueryFilters()
                .Where(a =>
                    (a.IdUsuario.HasValue && userIds.Contains(a.IdUsuario.Value)) ||
                    userIds.Contains(a.CreadoPor) ||
                    (a.NombreTabla == "usuario" && userIds.Contains(a.IdRegistroAfectado)) ||
                    (urIds.Count > 0 && a.NombreTabla == "usuario_rol" && urIds.Contains(a.IdRegistroAfectado)) ||
                    (a.NombreTabla == "libro" && a.IdRegistroAfectado == idLibro) ||
                    (sesionIds.Count > 0 && a.NombreTabla == "sesion_lectura" && sesionIds.Contains(a.IdRegistroAfectado)) ||
                    (resenaIds.Count > 0 && a.NombreTabla == "resena" && resenaIds.Contains(a.IdRegistroAfectado)))
                .Select(a => a.IdAuditoriaTransaccion)
                .Distinct()
                .ToListAsync();

            if (audIds.Count > 0)
            {
                await db.AuditoriaDetalleCambio.IgnoreQueryFilters().Where(d => audIds.Contains(d.IdAuditoriaTransaccion)).ExecuteDeleteAsync();
                await db.AuditoriaTransaccion.IgnoreQueryFilters().Where(a => audIds.Contains(a.IdAuditoriaTransaccion)).ExecuteDeleteAsync();
            }

            if (resenaIds.Count > 0)
            {
                await db.ResenaComentario.IgnoreQueryFilters().Where(x => resenaIds.Contains(x.IdResena)).ExecuteDeleteAsync();
                await db.ResenaReaccion.IgnoreQueryFilters().Where(x => resenaIds.Contains(x.IdResena)).ExecuteDeleteAsync();
                await db.Resena.IgnoreQueryFilters().Where(x => resenaIds.Contains(x.IdResena)).ExecuteDeleteAsync();
            }
            if (calIds.Count > 0)
            {
                await db.CalificacionCriterio.IgnoreQueryFilters().Where(x => calIds.Contains(x.IdCalificacion)).ExecuteDeleteAsync();
                await db.Calificacion.IgnoreQueryFilters().Where(x => calIds.Contains(x.IdCalificacion)).ExecuteDeleteAsync();
            }
            if (notaIds.Count > 0)
            {
                await db.AdjuntoNota.IgnoreQueryFilters().Where(x => notaIds.Contains(x.IdNota)).ExecuteDeleteAsync();
                await db.NotaEtiqueta.IgnoreQueryFilters().Where(x => notaIds.Contains(x.IdNota)).ExecuteDeleteAsync();
                await db.Nota.IgnoreQueryFilters().Where(x => notaIds.Contains(x.IdNota)).ExecuteDeleteAsync();
            }
            if (cicloIds.Count > 0)
            {
                await db.Cita.IgnoreQueryFilters().Where(x => cicloIds.Contains(x.IdCicloLectura)).ExecuteDeleteAsync();
                await db.ProgresoLectura.IgnoreQueryFilters().Where(x => cicloIds.Contains(x.IdCicloLectura)).ExecuteDeleteAsync();
            }
            if (habitoIds.Count > 0)
            {
                await db.RachaLectura.IgnoreQueryFilters().Where(x => habitoIds.Contains(x.IdHabitoLectura)).ExecuteDeleteAsync();
                await db.RegistroHabito.IgnoreQueryFilters().Where(x => habitoIds.Contains(x.IdHabitoLectura)).ExecuteDeleteAsync();
                await db.HabitoProgramacion.IgnoreQueryFilters().Where(x => habitoIds.Contains(x.IdHabitoLectura)).ExecuteDeleteAsync();
            }
            if (sesionIds.Count > 0)
            {
                await db.PausaSesionLectura.IgnoreQueryFilters().Where(x => sesionIds.Contains(x.IdSesionLectura)).ExecuteDeleteAsync();
                await db.SesionLectura.IgnoreQueryFilters().Where(x => sesionIds.Contains(x.IdSesionLectura)).ExecuteDeleteAsync();
            }
            await db.HabitoLectura.IgnoreQueryFilters().Where(x => userIds.Contains(x.IdUsuario)).ExecuteDeleteAsync();
            if (metaIds.Count > 0)
            {
                await db.ProgresoMeta.IgnoreQueryFilters().Where(x => metaIds.Contains(x.IdMetaLectura)).ExecuteDeleteAsync();
                await db.MetaLectura.IgnoreQueryFilters().Where(x => metaIds.Contains(x.IdMetaLectura)).ExecuteDeleteAsync();
            }
            if (cicloIds.Count > 0)
            {
                await db.CicloLectura.IgnoreQueryFilters().Where(x => cicloIds.Contains(x.IdCicloLectura)).ExecuteDeleteAsync();
            }
            await db.LugarLectura.IgnoreQueryFilters().Where(x => userIds.Contains(x.IdUsuario)).ExecuteDeleteAsync();
            await db.MovimientoPuntos.IgnoreQueryFilters().Where(x => userIds.Contains(x.IdUsuario)).ExecuteDeleteAsync();
            await db.LogroUsuario.IgnoreQueryFilters().Where(x => userIds.Contains(x.IdUsuario)).ExecuteDeleteAsync();
            await db.EjemplarUsuario.IgnoreQueryFilters().Where(x => userIds.Contains(x.IdUsuario)).ExecuteDeleteAsync();
            await db.UsuarioRol.IgnoreQueryFilters().Where(x => userIds.Contains(x.IdUsuario)).ExecuteDeleteAsync();
            await db.Usuario.IgnoreQueryFilters().Where(x => userIds.Contains(x.IdUsuario)).ExecuteDeleteAsync();
        }

        if (idLibro > 20)
        {
            await db.Edicion.IgnoreQueryFilters().Where(e => e.IdLibro == idLibro).ExecuteDeleteAsync();
            await db.LibroGenero.IgnoreQueryFilters().Where(lg => lg.IdLibro == idLibro).ExecuteDeleteAsync();
            await db.Libro.IgnoreQueryFilters().Where(l => l.IdLibro == idLibro).ExecuteDeleteAsync();
        }
    }
}
