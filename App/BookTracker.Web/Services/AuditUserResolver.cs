using BookTracker.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Services;

public interface IAuditUserResolver
{
    Task<string> ResolveAsync(long userId, CancellationToken cancellationToken = default);
    Task<string> ResolveAsync(long? userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Resuelve identificadores de usuario de auditoría (creado_por, modificado_por, eliminado_por)
/// a su nombre_usuario legible, cacheando por solicitud HTTP.
/// </summary>
public sealed class AuditUserResolver : IAuditUserResolver
{
    private readonly BookTrackerContext _db;
    private readonly Dictionary<long, string> _cache = new();

    public AuditUserResolver(BookTrackerContext db)
    {
        _db = db;
    }

    public Task<string> ResolveAsync(long userId, CancellationToken cancellationToken = default) =>
        ResolveAsync((long?)userId, cancellationToken);

    public async Task<string> ResolveAsync(long? userId, CancellationToken cancellationToken = default)
    {
        if (userId is null or <= 0)
        {
            return "—";
        }

        var id = userId.Value;
        if (_cache.TryGetValue(id, out var cached))
        {
            return cached;
        }

        var username = await _db.Usuario
            .IgnoreQueryFilters()
            .Where(u => u.IdUsuario == id)
            .Select(u => u.NombreUsuario)
            .FirstOrDefaultAsync(cancellationToken);

        var resolved = string.IsNullOrWhiteSpace(username) ? $"Usuario #{id}" : username;
        _cache[id] = resolved;
        return resolved;
    }
}
