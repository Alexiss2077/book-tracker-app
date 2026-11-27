using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("recordatorio")]
[Index("IdCanalNotificacion", Name = "idx_recordatorio_id_canal_notificacion")]
[Index("IdHabitoLectura", Name = "idx_recordatorio_id_habito_lectura")]
[Index("IdMetaLectura", Name = "idx_recordatorio_id_meta_lectura")]
public partial class Recordatorio
{
    [Key]
    [Column("id_recordatorio")]
    public long IdRecordatorio { get; set; }

    [Column("id_habito_lectura")]
    public long? IdHabitoLectura { get; set; }

    [Column("id_meta_lectura")]
    public long? IdMetaLectura { get; set; }

    [Column("id_canal_notificacion")]
    public long IdCanalNotificacion { get; set; }

    [Column("hora_recordatorio")]
    [Precision(0)]
    public TimeOnly HoraRecordatorio { get; set; }

    [Column("frecuencia")]
    [StringLength(30)]
    public string Frecuencia { get; set; } = null!;

    [Column("activo_recordatorio")]
    public bool ActivoRecordatorio { get; set; }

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
    [InverseProperty("Recordatorio")]
    public virtual CanalNotificacion IdCanalNotificacionNavigation { get; set; } = null!;

    [ForeignKey("IdHabitoLectura")]
    [InverseProperty("Recordatorio")]
    public virtual HabitoLectura? IdHabitoLecturaNavigation { get; set; }

    [ForeignKey("IdMetaLectura")]
    [InverseProperty("Recordatorio")]
    public virtual MetaLectura? IdMetaLecturaNavigation { get; set; }
}
