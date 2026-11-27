using BookTracker.Web.Data;
using BookTracker.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BookTracker.Tests;

public class E1ModelScaffoldTests
{
    private static BookTrackerContext CreatePostgresModelContext()
    {
        var options = new DbContextOptionsBuilder<BookTrackerContext>()
            .UseNpgsql("Host=unused;Database=unused;")
            .Options;
        return new BookTrackerContext(options);
    }

    private static BookTrackerContext CreateSqlServerModelContext()
    {
        var options = new DbContextOptionsBuilder<BookTrackerContext>()
            .UseSqlServer("Server=unused;Database=unused;")
            .Options;
        return new BookTrackerContext(options);
    }

    [Fact]
    public void Model_HasExactly100EntityTypes_OnBothProviders()
    {
        using var pgCtx = CreatePostgresModelContext();
        using var ssCtx = CreateSqlServerModelContext();

        var pgEntities = pgCtx.Model.GetEntityTypes().Select(e => e.ClrType.Name).OrderBy(n => n).ToList();
        var ssEntities = ssCtx.Model.GetEntityTypes().Select(e => e.ClrType.Name).OrderBy(n => n).ToList();

        Assert.Equal(100, pgEntities.Count);
        Assert.Equal(100, ssEntities.Count);
        Assert.Equal(pgEntities, ssEntities);
    }

    [Fact]
    public void Model_Removes300AuditNavigations_AndKeeps132BusinessForeignKeys()
    {
        using var pgCtx = CreatePostgresModelContext();
        var entities = pgCtx.Model.GetEntityTypes().ToList();

        var allForeignKeys = entities.SelectMany(e => e.GetForeignKeys()).ToList();
        Assert.Equal(132, allForeignKeys.Count);

        var auditNavNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "CreadoPorNavigation",
            "ModificadoPorNavigation",
            "EliminadoPorNavigation"
        };

        foreach (var entity in entities)
        {
            Assert.NotNull(entity.FindProperty("CreadoPor"));
            Assert.NotNull(entity.FindProperty("ModificadoPor"));
            Assert.NotNull(entity.FindProperty("EliminadoPor"));
            Assert.NotNull(entity.FindProperty("FechaCreacion"));
            Assert.NotNull(entity.FindProperty("FechaModificacion"));
            Assert.NotNull(entity.FindProperty("FechaEliminacion"));
            Assert.NotNull(entity.FindProperty("Descripcion"));
            Assert.NotNull(entity.FindProperty("Estatus"));

            foreach (var nav in entity.GetNavigations())
            {
                Assert.DoesNotContain(nav.Name, auditNavNames);
            }
        }

        var usuarioType = pgCtx.Model.FindEntityType(typeof(Usuario))!;
        var usuarioNavs = usuarioType.GetNavigations().ToList();
        Assert.Equal(44, usuarioNavs.Count);
        Assert.DoesNotContain(usuarioNavs, n =>
            n.Name.EndsWith("CreadoPorNavigation", StringComparison.Ordinal) ||
            n.Name.EndsWith("ModificadoPorNavigation", StringComparison.Ordinal) ||
            n.Name.EndsWith("EliminadoPorNavigation", StringComparison.Ordinal));
    }

    [Fact]
    public void Model_HasNoEngineSpecificSqlDefaultsOrColumnTypes()
    {
        using var pgCtx = CreatePostgresModelContext();
        using var ssCtx = CreateSqlServerModelContext();

        foreach (var ctx in new[] { pgCtx, ssCtx })
        {
            Assert.DoesNotContain(
                ctx.Model.GetAnnotations(),
                a => a.Name.StartsWith("Npgsql:PostgresExtension:", StringComparison.Ordinal));

            foreach (var entity in ctx.Model.GetEntityTypes())
            {
                foreach (var prop in entity.GetProperties())
                {
                    Assert.Null(prop.FindAnnotation(RelationalAnnotationNames.DefaultValueSql));
                    Assert.Null(prop.FindAnnotation(RelationalAnnotationNames.ColumnType));
                }
            }
        }
    }
}
