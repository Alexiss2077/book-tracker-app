using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BookTracker.Web.Infrastructure;

/// <summary>
/// Errores que la base de datos rechaza al guardar un formulario del panel (valor único repetido, regla CHECK,
/// llave foránea o columna obligatoria). En lugar de la página de error, el formulario se vuelve a mostrar
/// con el motivo y el nombre de la restricción, igual en PostgreSQL 18 y SQL Server 2022.
/// </summary>
public static class DbUpdateErrorExtensions
{
    public static void AddDbUpdateError(this Controller controller, DbUpdateException ex, DbContext db)
    {
        // Lo que no se guardó se descarta para que el DbContext quede limpio
        foreach (var entry in ex.Entries)
        {
            entry.State = EntityState.Detached;
        }

        controller.ModelState.AddModelError(string.Empty, Describe(ex));
    }

    public static string Describe(DbUpdateException ex)
    {
        var (kind, constraint) = ex.InnerException switch
        {
            PostgresException pg => (pg.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => "unique",
                PostgresErrorCodes.CheckViolation => "check",
                PostgresErrorCodes.ForeignKeyViolation => "fk",
                PostgresErrorCodes.NotNullViolation => "notnull",
                _ => "other"
            }, pg.ConstraintName ?? pg.ColumnName),
            SqlException sql => (sql.Number switch
            {
                2601 or 2627 => "unique",
                547 when sql.Message.Contains("CHECK", StringComparison.OrdinalIgnoreCase) => "check",
                547 => "fk",
                515 => "notnull",
                _ => "other"
            }, Regex.Match(sql.Message, @"(?:constraint|index|column) ['""]([^'""]+)['""]", RegexOptions.IgnoreCase) is { Success: true } m ? m.Groups[1].Value : null),
            _ => ("other", null)
        };

        var detail = constraint is null ? string.Empty : $" (restricción {constraint})";
        return kind switch
        {
            "unique" => $"No se guardó: ya existe otro registro con esos mismos valores únicos{detail}. Cambia el valor repetido.",
            "check" => $"No se guardó: un valor no cumple una regla de la base de datos{detail}. Revisa los rangos y valores permitidos.",
            "fk" => $"No se guardó: el registro relacionado no existe o todavía tiene registros que dependen de él{detail}.",
            "notnull" => $"No se guardó: falta un dato obligatorio{detail}.",
            _ => "No se guardó: la base de datos rechazó el cambio. Revisa los datos e inténtalo de nuevo."
        };
    }
}
