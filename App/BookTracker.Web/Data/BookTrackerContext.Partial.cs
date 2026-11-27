using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Data;

public partial class BookTrackerContext
{
    private static readonly Dictionary<(Type EntityType, string PropertyName), object> NeutralStringDefaults = new()
    {
        // Defaults neutrales equivalentes a los que antes dependian de SQL del motor
        [(typeof(Models.CredencialUsuario), "AlgoritmoHash")] = "argon2id",
        [(typeof(Models.HistorialCredencial), "AlgoritmoHash")] = "argon2id",
        [(typeof(Models.PreferenciaUsuario), "VisibilidadPerfil")] = "PUBLICO",
        [(typeof(Models.SolicitudArco), "EstadoSolicitud")] = "RECIBIDA",
        [(typeof(Models.Etiqueta), "ColorHex")] = "#3B82F6",
        [(typeof(Models.Adquisicion), "Moneda")] = "MXN",
        [(typeof(Models.Resena), "Visibilidad")] = "PUBLICO",
        [(typeof(Models.ClubLectura), "Privacidad")] = "PUBLICO"
    };

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        ApplyGlobalSoftDeleteFilter(modelBuilder);
        ApplyNeutralDefaults(modelBuilder);
    }

    private static void ApplyGlobalSoftDeleteFilter(ModelBuilder modelBuilder)
    {
        var efPropertyMethod = typeof(EF)
            .GetMethods()
            .Single(m => m.Name == nameof(EF.Property) && m.IsGenericMethod && m.GetParameters().Length == 2)
            .MakeGenericMethod(typeof(string));

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.FindProperty("Estatus") is null)
            {
                continue;
            }

            // Genera: e => EF.Property<string>(e, "Estatus") == "ACTIVO"
            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var estatusCall = Expression.Call(efPropertyMethod, parameter, Expression.Constant("Estatus"));
            var equalsExpr = Expression.Equal(estatusCall, Expression.Constant("ACTIVO"));
            var lambda = Expression.Lambda(equalsExpr, parameter);

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
        }
    }

    private static void ApplyNeutralDefaults(ModelBuilder modelBuilder)
    {
        foreach (var ((entityType, propName), defaultValue) in NeutralStringDefaults)
        {
            modelBuilder.Entity(entityType).Property(propName).HasDefaultValue(defaultValue);
        }
    }
}
