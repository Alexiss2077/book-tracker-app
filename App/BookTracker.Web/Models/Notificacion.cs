using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("notificacion")]
[Index("IdCanalNotificacion", Name = "idx_notificacion_id_canal_notificacion")]
[Index("IdTipoEventoNotificacion", Name = "idx_notificacion_id_tipo_evento_notificacion")]
[Index("IdUsuario", Name = "idx_notificacion_id_usuario")]
[Index("Leida", Name = "idx_notificacion_leida")]
public partial class Notificacion
{
    [Key]
    [Column("id_notificacion")]
    public long IdNotificacion { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_tipo_evento_notificacion")]
    public long IdTipoEventoNotificacion { get; set; }

    [Column("id_canal_notificacion")]
    public long IdCanalNotificacion { get; set; }

    [Column("titulo")]
    [StringLength(255)]
    public string Titulo { get; set; } = null!;

    [Column("mensaje")]
    public string Mensaje { get; set; } = null!;

    [Column("leida")]
    public bool Leida { get; set; }

    [Column("fecha_envio")]
    public DateTime FechaEnvio { get; set; }

    [Column("fecha_lectura")]
    public DateTime? FechaLectura { get; set; }

    [Column("descripcion")]
    [StringLength(255)]
    public string? Descripcion { get; set; }

    [Column("creado_por")]
    public long CreadoPor { get; set; }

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

    [ForeignKey("IdCanalNotificacion")]
    [InverseProperty("Notificacion")]
    public virtual CanalNotificacion IdCanalNotificacionNavigation { get; set; } = null!;

    [ForeignKey("IdTipoEventoNotificacion")]
    [InverseProperty("Notificacion")]
    public virtual TipoEventoNotificacion IdTipoEventoNotificacionNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("NotificacionIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
