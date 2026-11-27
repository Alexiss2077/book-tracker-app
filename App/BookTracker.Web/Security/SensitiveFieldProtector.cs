using System.Security.Claims;
using BookTracker.Web.Models;

namespace BookTracker.Web.Security;

/// <summary>
/// Enmascara contenido sensible (Categoría F de TLI 6.1) en listados y detalles administrativos
/// cuando el registro pertenece a otro usuario, e impide editar/eliminar registros sensibles ajenos.
/// </summary>
public static class SensitiveFieldProtector
{
    public const string RedactedText = "[CONTENIDO PROTEGIDO POR PRIVACIDAD]";

    public static long? GetEnforcedActorId(ClaimsPrincipal user) =>
        user.HasClaim(c => c.Type == "bt:session_hash") &&
        long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)
            ? uid
            : null;

    public static bool IsOwner(ClaimsPrincipal user, long ownerUserId) =>
        GetEnforcedActorId(user) is not long actorId || actorId == ownerUserId;

    public static bool IsOwner(ClaimsPrincipal user, Cita item) =>
        IsOwner(user, item.IdCicloLecturaNavigation?.IdEjemplarUsuarioNavigation?.IdUsuario ?? -1L);

    public static bool IsOwner(ClaimsPrincipal user, Resena item) =>
        IsOwner(user, item.IdCicloLecturaNavigation?.IdEjemplarUsuarioNavigation?.IdUsuario ?? -1L);

    public static bool IsOwner(ClaimsPrincipal user, MensajeClub item) =>
        IsOwner(user, item.IdUsuario);

    public static bool IsOwner(ClaimsPrincipal user, SolicitudArco item) =>
        IsOwner(user, item.IdUsuario);

    public static bool IsOwner(ClaimsPrincipal user, PerfilUsuario item) =>
        IsOwner(user, item.IdUsuario);

    public static void MaskIfNotOwner(ClaimsPrincipal user, Cita item)
    {
        if (!IsOwner(user, item))
        {
            item.TextoCita = RedactedText;
            if (!string.IsNullOrEmpty(item.ComentarioPersonal))
            {
                item.ComentarioPersonal = RedactedText;
            }
        }
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, IEnumerable<Cita> items)
    {
        foreach (var item in items) MaskIfNotOwner(user, item);
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, Resena item)
    {
        if (!IsOwner(user, item))
        {
            item.ContenidoResena = RedactedText;
        }
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, IEnumerable<Resena> items)
    {
        foreach (var item in items) MaskIfNotOwner(user, item);
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, MensajeClub item)
    {
        if (!IsOwner(user, item))
        {
            item.ContenidoMensaje = RedactedText;
        }
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, IEnumerable<MensajeClub> items)
    {
        foreach (var item in items) MaskIfNotOwner(user, item);
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, SolicitudArco item)
    {
        if (!IsOwner(user, item))
        {
            item.DetalleSolicitud = RedactedText;
        }
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, IEnumerable<SolicitudArco> items)
    {
        foreach (var item in items) MaskIfNotOwner(user, item);
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, PerfilUsuario item)
    {
        if (!IsOwner(user, item) && !string.IsNullOrEmpty(item.Biografia))
        {
            item.Biografia = RedactedText;
        }
    }

    public static void MaskIfNotOwner(ClaimsPrincipal user, IEnumerable<PerfilUsuario> items)
    {
        foreach (var item in items) MaskIfNotOwner(user, item);
    }
}
