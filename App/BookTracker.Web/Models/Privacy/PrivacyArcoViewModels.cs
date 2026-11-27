using System.ComponentModel.DataAnnotations;
using BookTracker.Web.Models;

namespace BookTracker.Web.Models.Privacy;

public sealed class PrivacyNoticePageViewModel
{
    public VersionAvisoPrivacidad ActiveVersion { get; set; } = null!;
    public IReadOnlyList<VersionAvisoPrivacidad> AllVersions { get; set; } = [];
    public bool IsAuthenticated { get; set; }
    public bool HasAcceptedActiveVersion { get; set; }
    public IReadOnlyList<ConsentimientoPrivacidad> UserConsents { get; set; } = [];
}

public sealed class TermsEulaViewModel
{
    public VersionAvisoPrivacidad ActiveVersion { get; set; } = null!;
    public bool IsAuthenticated { get; set; }
    public bool HasAcceptedActiveVersion { get; set; }
}

public sealed class ArcoRequestSummaryViewModel
{
    public long IdSolicitudArco { get; set; }
    public string Folio { get; set; } = string.Empty;
    public string CodigoArco { get; set; } = string.Empty;
    public string NombreTipo { get; set; } = string.Empty;
    public string EstadoSolicitud { get; set; } = string.Empty;
    public string DetalleSolicitud { get; set; } = string.Empty;
    public string? Resolucion { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime FechaLimiteHabil { get; set; }
    public int PlazoDiasHabiles { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public string SolicitanteUsuario { get; set; } = string.Empty;
    public string SolicitanteCorreo { get; set; } = string.Empty;
}

public sealed class SubmitArcoInputModel
{
    [Required(ErrorMessage = "Selecciona el tipo de solicitud ARCO.")]
    public string CodigoArco { get; set; } = "ACCESO";

    [Required(ErrorMessage = "Describe tu solicitud con claridad.")]
    [StringLength(1500, MinimumLength = 10)]
    public string DetalleSolicitud { get; set; } = string.Empty;

    [StringLength(100)]
    public string? RectificarNombre { get; set; }

    [StringLength(100)]
    public string? RectificarApellidoPaterno { get; set; }

    [StringLength(100)]
    public string? RectificarApellidoMaterno { get; set; }

    [StringLength(80)]
    public string? RectificarPais { get; set; }

    [StringLength(500)]
    public string? RectificarBiografia { get; set; }
}

public sealed class OppositionPreferencesInputModel
{
    public bool PermitirFinalidadesSecundarias { get; set; }
    public bool PermitirNotificacionesOpcionales { get; set; }

    [StringLength(500)]
    public string? Motivo { get; set; }
}

public sealed class ArcoPortalViewModel
{
    public IReadOnlyList<TipoSolicitudArco> AvailableTypes { get; set; } = [];
    public IReadOnlyList<ArcoRequestSummaryViewModel> MyRequests { get; set; } = [];
    public IReadOnlyList<ExportacionDatos> MyExports { get; set; } = [];
    public PerfilUsuario? CurrentProfile { get; set; }
    public PreferenciaUsuario? CurrentPreferences { get; set; }
    public bool OptionalNotificationsEnabled { get; set; }
    public bool SecondaryPurposesAllowed { get; set; }
    public bool HasRecentPortabilityExport { get; set; }
    public SubmitArcoInputModel NewRequest { get; set; } = new();
    public OppositionPreferencesInputModel Opposition { get; set; } = new();
}

public sealed class ResolveArcoInputModel
{
    [Required]
    public long IdSolicitudArco { get; set; }

    [Required]
    public string Accion { get; set; } = "RESUELTA";

    [Required(ErrorMessage = "Ingresa el fundamento de la resolución conforme al Art. 32 LFPDPPP.")]
    [StringLength(1500, MinimumLength = 5)]
    public string Resolucion { get; set; } = string.Empty;
}

public sealed class PublishPrivacyVersionModel
{
    [Required(ErrorMessage = "Especifica el número de versión (ej. 2.1).")]
    [StringLength(50)]
    [Display(Name = "Número de versión")]
    public string NumeroVersion { get; set; } = string.Empty;

    [Required(ErrorMessage = "El texto legal es obligatorio.")]
    [Display(Name = "Contenido legal del Aviso / Términos")]
    public string ContenidoLegal { get; set; } = string.Empty;

    [StringLength(255)]
    [Display(Name = "Resumen del cambio")]
    public string? Descripcion { get; set; }
}

public sealed class ArcoOfficerDashboardViewModel
{
    public IReadOnlyList<ArcoRequestSummaryViewModel> PendingRequests { get; set; } = [];
    public IReadOnlyList<ArcoRequestSummaryViewModel> ClosedRequests { get; set; } = [];
    public VersionAvisoPrivacidad ActiveVersion { get; set; } = null!;
    public int TotalConsentsCount { get; set; }
    public int ActiveUsersAcceptedCount { get; set; }
    public int TotalActiveUsersCount { get; set; }
    public PublishPrivacyVersionModel NewVersion { get; set; } = new();
}
