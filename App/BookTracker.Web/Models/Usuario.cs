using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("usuario")]
[Index("Estatus", Name = "idx_usuario_estatus")]
[Index("Correo", Name = "uq_usuario_correo", IsUnique = true)]
[Index("NombreUsuario", Name = "uq_usuario_nombre_usuario", IsUnique = true)]
public partial class Usuario
{
    [Key]
    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_usuario")]
    [StringLength(80)]
    public string NombreUsuario { get; set; } = null!;

    [Column("correo")]
    [StringLength(150)]
    public string Correo { get; set; } = null!;

    [Column("correo_confirmado")]
    public bool CorreoConfirmado { get; set; }

    [Column("ultimo_acceso")]
    public DateTime? UltimoAcceso { get; set; }

    [Column("descripcion")]
    [StringLength(255)]
    public string? Descripcion { get; set; }

    [Column("creado_por")]
    public long? CreadoPor { get; set; }

    [Column("fecha_creacion")]
    public DateTime FechaCreacion { get; set; }

    [Column("modificado_por")]
    public long? ModificadoPor { get; set; }

    [Column("fecha_modificacion")]
    public DateTime? FechaModificacion { get; set; }

    [Column("eliminado_por")]
    public long? EliminadoPor { get; set; }

    [Column("fecha_eliminacion")]
    public DateTime? FechaEliminacion { get; set; }

    [Column("estatus")]
    [StringLength(15)]
    public string Estatus { get; set; } = null!;

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<AuditoriaTransaccion> AuditoriaTransaccionIdUsuarioNavigation { get; set; } = new List<AuditoriaTransaccion>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<BitacoraAcceso> BitacoraAccesoIdUsuarioNavigation { get; set; } = new List<BitacoraAcceso>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<BloqueoCuenta> BloqueoCuentaIdUsuarioNavigation { get; set; } = new List<BloqueoCuenta>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ClubLectura> ClubLecturaIdUsuarioNavigation { get; set; } = new List<ClubLectura>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Coleccion> ColeccionIdUsuarioNavigation { get; set; } = new List<Coleccion>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ConsentimientoPrivacidad> ConsentimientoPrivacidadIdUsuarioNavigation { get; set; } = new List<ConsentimientoPrivacidad>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual CredencialUsuario? CredencialUsuarioIdUsuarioNavigation { get; set; }

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<DispositivoUsuario> DispositivoUsuarioIdUsuarioNavigation { get; set; } = new List<DispositivoUsuario>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<EjemplarUsuario> EjemplarUsuarioIdUsuarioNavigation { get; set; } = new List<EjemplarUsuario>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<EstadisticaDiaria> EstadisticaDiariaIdUsuarioNavigation { get; set; } = new List<EstadisticaDiaria>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<EstadisticaMensual> EstadisticaMensualIdUsuarioNavigation { get; set; } = new List<EstadisticaMensual>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Estante> EstanteIdUsuarioNavigation { get; set; } = new List<Estante>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Etiqueta> EtiquetaIdUsuarioNavigation { get; set; } = new List<Etiqueta>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ExportacionDatos> ExportacionDatosIdUsuarioNavigation { get; set; } = new List<ExportacionDatos>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<HabitoLectura> HabitoLecturaIdUsuarioNavigation { get; set; } = new List<HabitoLectura>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<HistorialCredencial> HistorialCredencialIdUsuarioNavigation { get; set; } = new List<HistorialCredencial>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ImportacionBiblioteca> ImportacionBibliotecaIdUsuarioNavigation { get; set; } = new List<ImportacionBiblioteca>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<LogroUsuario> LogroUsuarioIdUsuarioNavigation { get; set; } = new List<LogroUsuario>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<LugarLectura> LugarLecturaIdUsuarioNavigation { get; set; } = new List<LugarLectura>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<MensajeClub> MensajeClubIdUsuarioNavigation { get; set; } = new List<MensajeClub>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<MetaLectura> MetaLecturaIdUsuarioNavigation { get; set; } = new List<MetaLectura>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Metodo2fa> Metodo2faIdUsuarioNavigation { get; set; } = new List<Metodo2fa>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<MiembroClub> MiembroClubIdUsuarioNavigation { get; set; } = new List<MiembroClub>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<MovimientoPuntos> MovimientoPuntosIdUsuarioNavigation { get; set; } = new List<MovimientoPuntos>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<Notificacion> NotificacionIdUsuarioNavigation { get; set; } = new List<Notificacion>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ParticipanteReto> ParticipanteRetoIdUsuarioNavigation { get; set; } = new List<ParticipanteReto>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual PerfilUsuario? PerfilUsuarioIdUsuarioNavigation { get; set; }

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<PreferenciaNotificacion> PreferenciaNotificacionIdUsuarioNavigation { get; set; } = new List<PreferenciaNotificacion>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual PreferenciaUsuario? PreferenciaUsuarioIdUsuarioNavigation { get; set; }

    [InverseProperty("IdUsuarioEmisorNavigation")]
    public virtual ICollection<RecomendacionLibro> RecomendacionLibroIdUsuarioEmisorNavigation { get; set; } = new List<RecomendacionLibro>();

    [InverseProperty("IdUsuarioReceptorNavigation")]
    public virtual ICollection<RecomendacionLibro> RecomendacionLibroIdUsuarioReceptorNavigation { get; set; } = new List<RecomendacionLibro>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ReporteGenerado> ReporteGeneradoIdUsuarioNavigation { get; set; } = new List<ReporteGenerado>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ResenaComentario> ResenaComentarioIdUsuarioNavigation { get; set; } = new List<ResenaComentario>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<ResenaReaccion> ResenaReaccionIdUsuarioNavigation { get; set; } = new List<ResenaReaccion>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<RetoLectura> RetoLecturaIdUsuarioNavigation { get; set; } = new List<RetoLectura>();

    [InverseProperty("IdUsuarioSeguidoNavigation")]
    public virtual ICollection<SeguimientoUsuario> SeguimientoUsuarioIdUsuarioSeguidoNavigation { get; set; } = new List<SeguimientoUsuario>();

    [InverseProperty("IdUsuarioSeguidorNavigation")]
    public virtual ICollection<SeguimientoUsuario> SeguimientoUsuarioIdUsuarioSeguidorNavigation { get; set; } = new List<SeguimientoUsuario>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<SesionUsuario> SesionUsuarioIdUsuarioNavigation { get; set; } = new List<SesionUsuario>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<SolicitudArco> SolicitudArcoIdUsuarioNavigation { get; set; } = new List<SolicitudArco>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<SuscripcionLectura> SuscripcionLecturaIdUsuarioNavigation { get; set; } = new List<SuscripcionLectura>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<TokenRecuperacion> TokenRecuperacionIdUsuarioNavigation { get; set; } = new List<TokenRecuperacion>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<UbicacionFisica> UbicacionFisicaIdUsuarioNavigation { get; set; } = new List<UbicacionFisica>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<UsuarioRol> UsuarioRolIdUsuarioNavigation { get; set; } = new List<UsuarioRol>();

    [InverseProperty("IdUsuarioNavigation")]
    public virtual ICollection<WishlistItem> WishlistItemIdUsuarioNavigation { get; set; } = new List<WishlistItem>();
}
