using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("canal_notificacion")]
[Index("CodigoCanal", Name = "uq_canal_notificacion_codigo_canal", IsUnique = true)]
public partial class CanalNotificacion
{
    [Key]
    [Column("id_canal_notificacion")]
    public long IdCanalNotificacion { get; set; }

    [Column("codigo_canal")]
    [StringLength(50)]
    public string CodigoCanal { get; set; } = null!;

    [Column("nombre_canal")]
    [StringLength(255)]
    public string NombreCanal { get; set; } = null!;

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

    [InverseProperty("IdCanalNotificacionNavigation")]
    public virtual ICollection<Notificacion> Notificacion { get; set; } = new List<Notificacion>();

    [InverseProperty("IdCanalNotificacionNavigation")]
    public virtual ICollection<PreferenciaNotificacion> PreferenciaNotificacion { get; set; } = new List<PreferenciaNotificacion>();

    [InverseProperty("IdCanalNotificacionNavigation")]
    public virtual ICollection<Recordatorio> Recordatorio { get; set; } = new List<Recordatorio>();
}
