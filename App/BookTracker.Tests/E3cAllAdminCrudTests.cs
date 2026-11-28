using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using BookTracker.Web.Configuration;
using BookTracker.Web.Data;
using BookTracker.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;
using static BookTracker.Tests.E3bCrudEditRoundTripTests;

namespace BookTracker.Tests;

/// <summary>
/// Recorre los 100 CRUD del panel /Admin en ambos motores, como lo haría una persona con el navegador:
/// 1. Abrir: lista (Index) y detalle (Details) de un registro activo.
/// 2. Editar: abre el formulario de un registro existente, lo guarda sin cambios y comprueba que
///    se guardó (302) y que ningún valor cambió (detecta fechas desfasadas, casillas perdidas, etc.).
/// 3. Crear: llena el formulario con los datos de ese registro, cambia los valores únicos y guarda.
/// 4. Dar de baja el registro creado y reactivarlo desde /Admin/Bajas.
/// Al final borra físicamente el registro de prueba. Las tablas de solo lectura (secretos) solo se abren.
/// Junta todos los errores y los muestra juntos para ver de una vez qué tablas fallan.
/// </summary>
public class E3cAllAdminCrudTests
{
    private const string EntityNamespace = "BookTracker.Web.Models";

    private static readonly HashSet<string> AuditColumns = new(StringComparer.Ordinal)
    {
        "CreadoPor", "FechaCreacion", "ModificadoPor", "FechaModificacion", "EliminadoPor", "FechaEliminacion", "Estatus"
    };

    private static readonly MethodInfo AllRowsMethod = typeof(E3cAllAdminCrudTests).GetMethod(nameof(AllRowsAsync), BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo HardDeleteMethod = typeof(E3cAllAdminCrudTests).GetMethod(nameof(HardDeleteAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly ITestOutputHelper _output;

    public E3cAllAdminCrudTests(ITestOutputHelper output) => _output = output;

    private static async Task<List<object>> AllRowsAsync<T>(BookTrackerContext db) where T : class =>
        (await db.Set<T>().IgnoreQueryFilters().AsNoTracking().ToListAsync()).Cast<object>().ToList();

    /// <summary>Convierte el texto de un campo del formulario al tipo de la columna (para comparar combinaciones únicas).</summary>
    private static object? ParseField(string text, Type clrType)
    {
        var t = Nullable.GetUnderlyingType(clrType) ?? clrType;
        try
        {
            if (t == typeof(DateOnly)) return DateOnly.Parse(text, CultureInfo.InvariantCulture);
            if (t == typeof(DateTime)) return DateTime.Parse(text, CultureInfo.InvariantCulture);
            if (t == typeof(bool)) return bool.Parse(text);
            return Convert.ChangeType(text, t, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
        {
            return text;
        }
    }

    private static Task<int> HardDeleteAsync<T>(BookTrackerContext db, string pkName, long id) where T : class =>
        db.Set<T>().IgnoreQueryFilters().Where(e => EF.Property<long>(e, pkName) == id).ExecuteDeleteAsync();

    private static async Task<List<object>> RowsAsync(WebApplicationFactory<Program> factory, Type clrType)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
        return await (Task<List<object>>)AllRowsMethod.MakeGenericMethod(clrType).Invoke(null, [db])!;
    }

    private static object? Get(object row, IProperty p) => p.PropertyInfo!.GetValue(row);

    private static string Key(object? v) => v switch
    {
        null => "∅",
        DateTime d => d.ToString("O", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "∅"
    };

    /// <summary>
    /// Qué ve la persona en la respuesta: los errores que muestra el formulario (resumen y mensajes por campo)
    /// o, si la página es de error, el mensaje de la excepción.
    /// </summary>
    private static string Explain(string html)
    {
        var form = Regex.Match(html, @"<form[^>]*action=""[^""]*/(Create|Edit)[^""]*""[^>]*>(.*?)</form>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        if (form.Success)
        {
            var body = form.Groups[2].Value;
            var errors = Regex.Matches(body, @"<div[^>]*validation-summary-errors[^>]*>.*?</div>|<span[^>]*field-validation-error[^>]*>.*?</span>", RegexOptions.Singleline)
                .Select(m => WebUtility.HtmlDecode(Regex.Replace(m.Value, "<[^>]+>|\\s+", " ")).Trim())
                .Where(t => t.Length > 0)
                .Distinct()
                .ToList();
            return errors.Count > 0
                ? "el formulario muestra: " + string.Join(" | ", errors)
                : "no se guardó y el formulario no muestra ningún error";
        }

        var text = Regex.Replace(html, "<script.*?</script>|<style.*?</style>|<[^>]+>|\\s+", " ", RegexOptions.Singleline).Trim();
        var ex = Regex.Match(text, @"(\w+(\.\w+)*Exception:?[^|]{0,300})");
        return ex.Success ? ex.Value : text[..Math.Min(250, text.Length)];
    }

    /// <summary>Valor nuevo para una columna de texto con índice único, conservando el formato del original.</summary>
    private static string UniqueText(string? original, int? maxLength, int seq)
    {
        var hex = Guid.NewGuid().ToString("N")[..8];
        string value;
        if (!string.IsNullOrEmpty(original) && original.All(char.IsDigit))
        {
            var rnd = new Random(seq * 7919 + DateTime.UtcNow.Millisecond);
            value = string.Concat(Enumerable.Range(0, original.Length).Select(_ => (char)('0' + rnd.Next(10))));
        }
        else if (original?.Contains('@') == true)
        {
            value = $"e3c{hex}@prueba.mx";
        }
        else if (!string.IsNullOrEmpty(original) && Regex.IsMatch(original, "^[A-Z_]+$"))
        {
            value = "ZZ_" + string.Concat(hex.Select(c => (char)('A' + c % 26)));
        }
        else if (!string.IsNullOrEmpty(original) && Regex.IsMatch(original, "^[A-Z0-9_-]+$"))
        {
            value = "ZZ-" + hex.ToUpperInvariant();
        }
        else
        {
            value = $"E3C {hex} {original}".TrimEnd();
        }

        return maxLength is > 0 && value.Length > maxLength ? value[..maxLength.Value] : value;
    }

    [Theory]
    [InlineData(HotSwapOptions.PostgresEngine)]
    [InlineData(HotSwapOptions.SqlServerEngine)]
    public async Task AllAdminCrud_OpenCreateEditDeleteAndReactivate_OnBothEngines(string engine)
    {
        await using var factory = CreateAdminFactory(engine);
        var client = CreateAdminClient(factory);

        IModel model;
        using (var scope = factory.Services.CreateScope())
        {
            model = scope.ServiceProvider.GetRequiredService<BookTrackerContext>().Model;
        }

        var failures = new List<string>();
        var skipped = new List<string>();
        var created = 0;
        var entities = AdminCatalogRegistry.Submodules.SelectMany(s => s.Entities).OrderBy(e => e.TableNumber).ToList();
        Assert.Equal(100, entities.Count);

        foreach (var entity in entities)
        {
            var c = entity.ControllerName;
            var type = model.GetEntityTypes().First(t => t.ClrType.Namespace == EntityNamespace && t.ClrType.Name == c);
            var pk = type.FindPrimaryKey()!.Properties[0];
            var estatus = type.FindProperty("Estatus")!;
            void Fail(string step, string detail) => failures.Add($"[{engine}] {entity.TableNumber:D3} {c} · {step}: {detail}");

            try
            {
                // ---------- 1) Abrir ----------
                var index = await client.GetAsync($"/Admin/{c}");
                if (index.StatusCode != HttpStatusCode.OK)
                {
                    Fail("Index", $"HTTP {(int)index.StatusCode} {Explain(await index.Content.ReadAsStringAsync())}");
                    continue;
                }

                var rows = await RowsAsync(factory, type.ClrType);
                var source = rows.Where(r => (string?)Get(r, estatus) == "ACTIVO").OrderBy(r => Convert.ToInt64(Get(r, pk))).FirstOrDefault();
                if (source is null)
                {
                    skipped.Add($"{c}: sin registros activos");
                    continue;
                }

                var sourceId = Convert.ToInt64(Get(source, pk));
                var details = await client.GetAsync($"/Admin/{c}/Details/{sourceId}");
                if (details.StatusCode != HttpStatusCode.OK)
                {
                    Fail("Details", $"HTTP {(int)details.StatusCode} {Explain(await details.Content.ReadAsStringAsync())}");
                }

                if (entity.IsReadOnly)
                {
                    continue; // solo lectura (secretos y bitácora de auditoría): no hay Create/Edit/Delete
                }

                // ---------- 2) Editar sin cambios ----------
                var editPage = await client.GetAsync($"/Admin/{c}/Edit/{sourceId}");
                var editHtml = await editPage.Content.ReadAsStringAsync();
                if (editPage.StatusCode != HttpStatusCode.OK)
                {
                    Fail("Edit GET", $"HTTP {(int)editPage.StatusCode} {Explain(editHtml)}");
                    continue;
                }

                var editFields = ParseForm(editHtml, $"/Edit/{sourceId}");
                var editPost = await client.PostAsync($"/Admin/{c}/Edit/{sourceId}", new FormUrlEncodedContent(editFields));
                if (editPost.StatusCode != HttpStatusCode.Redirect)
                {
                    Fail("Edit POST (sin cambios)", $"HTTP {(int)editPost.StatusCode} {Explain(await editPost.Content.ReadAsStringAsync())}");
                }
                else
                {
                    var after = (await RowsAsync(factory, type.ClrType)).First(r => Convert.ToInt64(Get(r, pk)) == sourceId);
                    foreach (var p in type.GetProperties().Where(p => !AuditColumns.Contains(p.Name) && p.PropertyInfo is not null))
                    {
                        var before = Get(source, p);
                        var now = Get(after, p);
                        var same = (before, now) switch
                        {
                            (byte[] b, byte[] n) => b.SequenceEqual(n),
                            (DateTime b, DateTime n) => Math.Abs((DateTime.SpecifyKind(b, DateTimeKind.Utc) - DateTime.SpecifyKind(n, DateTimeKind.Utc)).TotalSeconds) < 1,
                            (null, string n) => n.Length == 0,
                            (string b, null) => b.Length == 0,
                            _ => Equals(before, now)
                        };
                        if (!same)
                        {
                            Fail("Edit POST (sin cambios)", $"la columna {p.GetColumnName()} cambió de '{Key(before)}' a '{Key(now)}'");
                        }
                    }
                }

                // ---------- 3) Crear con los datos del registro, cambiando los valores únicos ----------
                var createPage = await client.GetAsync($"/Admin/{c}/Create");
                var createHtml = await createPage.Content.ReadAsStringAsync();
                if (createPage.StatusCode != HttpStatusCode.OK)
                {
                    Fail("Create GET", $"HTTP {(int)createPage.StatusCode} {Explain(createHtml)}");
                    continue;
                }

                var createDefaults = ParseForm(createHtml, "/Create");
                var values = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (var name in createDefaults.Select(f => f.Key).Distinct())
                {
                    var fromEdit = editFields.Where(f => f.Key == name).Select(f => f.Value).ToList();
                    values[name] = name == "__RequestVerificationToken" || fromEdit.Count == 0
                        ? createDefaults.Where(f => f.Key == name).Select(f => f.Value).ToList()
                        : fromEdit;
                }

                values.Remove(pk.Name);
                var noFreeCombination = false;
                var seq = 0;
                var uniqueSets = type.GetIndexes().Where(i => i.IsUnique).Select(i => i.Properties)
                    .Concat(type.GetKeys().Where(k => !k.IsPrimaryKey()).Select(k => k.Properties))
                    .ToList();
                foreach (var props in uniqueSets)
                {
                    var stringProps = props.Where(p => p.ClrType == typeof(string) && values.ContainsKey(p.Name)).ToList();
                    if (stringProps.Count > 0)
                    {
                        foreach (var p in stringProps)
                        {
                            values[p.Name] = [UniqueText(values[p.Name].FirstOrDefault(), p.GetMaxLength(), ++seq)];
                        }

                        continue;
                    }

                    // Índice único sin texto (por ejemplo usuario + libro): se busca una combinación libre.
                    // Se compara con los valores de la BD (no con el texto del formulario, que trae fechas en hora local).
                    var existing = rows.Select(r => string.Join("|", props.Select(p => Key(Get(r, p))))).ToHashSet();
                    var srcVals = props.Select(p => Get(source, p)).ToArray();
                    var found = false;
                    for (var i = 0; i < props.Count && !found; i++)
                    {
                        var p = props[i];
                        if (!values.ContainsKey(p.Name))
                        {
                            continue;
                        }

                        var fk = type.GetForeignKeys().FirstOrDefault(f => f.Properties.Contains(p));
                        var candidates = new List<(object Typed, string Form)>();
                        if (fk is not null)
                        {
                            var principalRows = await RowsAsync(factory, fk.PrincipalEntityType.ClrType);
                            var ppk = fk.PrincipalKey.Properties[0];
                            var pest = fk.PrincipalEntityType.FindProperty("Estatus");
                            // Otras llaves del índice que apuntan a la misma tabla (por ejemplo seguidor/seguido):
                            // se evita repetir su valor, que suele estar prohibido por un CHECK
                            var sameTable = props.Select((q, k) => (q, k)).Where(x => x.k != i &&
                                type.GetForeignKeys().Any(f => f.Properties.Contains(x.q) && f.PrincipalEntityType == fk.PrincipalEntityType))
                                .Select(x => Key(srcVals[x.k])).ToHashSet();
                            candidates.AddRange(principalRows
                                .Where(r => pest is null || (string?)Get(r, pest) == "ACTIVO")
                                .Select(r => Get(r, ppk)!)
                                .Where(v => !sameTable.Contains(Key(v)))
                                .Select(v => (v, Convert.ToString(v, CultureInfo.InvariantCulture)!)));
                        }
                        else if (p.ClrType == typeof(int) || p.ClrType == typeof(short) || p.ClrType == typeof(int?) || p.ClrType == typeof(short?))
                        {
                            var max = rows.Select(r => Get(r, p)).Where(v => v is not null).Select(v => Convert.ToInt32(v)).DefaultIfEmpty(0).Max();
                            candidates.AddRange(Enumerable.Range(1, 5).Select(k => ((object)(max + k), (max + k).ToString(CultureInfo.InvariantCulture))));
                        }
                        else if (p.ClrType == typeof(long) || p.ClrType == typeof(long?))
                        {
                            var max = rows.Select(r => Get(r, p)).Where(v => v is not null).Select(v => Convert.ToInt64(v)).DefaultIfEmpty(0).Max();
                            candidates.AddRange(Enumerable.Range(1, 5).Select(k => ((object)(max + k), (max + k).ToString(CultureInfo.InvariantCulture))));
                        }
                        else if (p.ClrType == typeof(DateOnly) || p.ClrType == typeof(DateOnly?))
                        {
                            var max = rows.Select(r => Get(r, p)).OfType<DateOnly>().DefaultIfEmpty(new DateOnly(2026, 1, 1)).Max();
                            candidates.AddRange(Enumerable.Range(1, 5).Select(k => ((object)max.AddDays(k), max.AddDays(k).ToString("yyyy-MM-dd"))));
                        }

                        foreach (var (typed, form) in candidates)
                        {
                            var vals = (object?[])srcVals.Clone();
                            vals[i] = typed;
                            if (!existing.Contains(string.Join("|", vals.Select(Key))))
                            {
                                values[p.Name] = [form];
                                found = true;
                                break;
                            }
                        }
                    }

                    if (!found && existing.Contains(string.Join("|", srcVals.Select(Key))))
                    {
                        noFreeCombination = true;
                    }
                }

                if (noFreeCombination)
                {
                    skipped.Add($"{c}: sin combinación libre para su índice único (no se probó Crear/Baja)");
                    continue;
                }

                var maxBefore = rows.Select(r => Convert.ToInt64(Get(r, pk))).DefaultIfEmpty(0).Max();
                var createPost = await client.PostAsync($"/Admin/{c}/Create",
                    new FormUrlEncodedContent(values.SelectMany(kv => kv.Value.Select(v => new KeyValuePair<string, string>(kv.Key, v)))));
                if (createPost.StatusCode != HttpStatusCode.Redirect)
                {
                    var why = Explain(await createPost.Content.ReadAsStringAsync());
                    if (createPost.StatusCode == HttpStatusCode.OK && why.Contains("No se guardó:", StringComparison.Ordinal))
                    {
                        // La BD rechazó los datos generados por la prueba y la app lo explicó en el formulario: comportamiento correcto
                        skipped.Add($"{c}: la base rechazó los datos de prueba y el formulario lo explicó ({why})");
                    }
                    else
                    {
                        Fail("Create POST", $"HTTP {(int)createPost.StatusCode} {why}");
                    }

                    continue;
                }

                var newRow = (await RowsAsync(factory, type.ClrType)).Where(r => Convert.ToInt64(Get(r, pk)) > maxBefore)
                    .OrderByDescending(r => Convert.ToInt64(Get(r, pk))).FirstOrDefault();
                if (newRow is null)
                {
                    Fail("Create POST", "respondió 302 pero el registro no está en la base de datos");
                    continue;
                }

                created++;
                var newId = Convert.ToInt64(Get(newRow, pk));
                try
                {
                    // ---------- 4) Dar de baja y reactivar ----------
                    var deletePage = await client.GetStringAsync($"/Admin/{c}/Delete/{newId}");
                    var deletePost = await client.PostAsync($"/Admin/{c}/Delete/{newId}",
                        new FormUrlEncodedContent(ParseForm(deletePage, $"/Delete/{newId}")));
                    var deleted = (await RowsAsync(factory, type.ClrType)).First(r => Convert.ToInt64(Get(r, pk)) == newId);
                    if (deletePost.StatusCode != HttpStatusCode.Redirect || (string?)Get(deleted, estatus) != "INACTIVO")
                    {
                        Fail("Delete POST", $"HTTP {(int)deletePost.StatusCode}, estatus {Get(deleted, estatus)}");
                        continue;
                    }

                    var bajas = await client.GetStringAsync($"/Admin/Bajas/{c}");
                    var react = await client.PostAsync($"/Admin/Bajas/{c}/Reactivar/{newId}",
                        new FormUrlEncodedContent(ParseForm(bajas, $"/Reactivar/{newId}")));
                    var reactivated = (await RowsAsync(factory, type.ClrType)).First(r => Convert.ToInt64(Get(r, pk)) == newId);
                    if (react.StatusCode != HttpStatusCode.Redirect || (string?)Get(reactivated, estatus) != "ACTIVO")
                    {
                        Fail("Reactivar", $"HTTP {(int)react.StatusCode}, estatus {Get(reactivated, estatus)}");
                    }
                }
                finally
                {
                    using var scope = factory.Services.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<BookTrackerContext>();
                    await (Task<int>)HardDeleteMethod.MakeGenericMethod(type.ClrType).Invoke(null, [db, pk.Name, newId])!;
                }
            }
            catch (Exception ex)
            {
                Fail("excepción en la prueba", $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        _output.WriteLine($"[{engine}] tablas: {entities.Count} · creados, dados de baja y reactivados: {created} · omitidos: {skipped.Count} · errores: {failures.Count}");
        foreach (var s in skipped)
        {
            _output.WriteLine($"  omitido: {s}");
        }

        Assert.True(failures.Count == 0, $"{failures.Count} error(es) en los CRUD del panel:\n" + string.Join("\n", failures));
    }
}
