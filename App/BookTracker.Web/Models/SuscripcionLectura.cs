using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("suscripcion_lectura")]
[Index("IdFuenteAdquisicion", Name = "idx_suscripcion_lectura_id_fuente_adquisicion")]
[Index("IdUsuario", Name = "idx_suscripcion_lectura_id_usuario")]
public partial class SuscripcionLectura
{
    [Key]
    [Column("id_suscripcion_lectura")]
    public long IdSuscripcionLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_fuente_adquisicion")]
    public long IdFuenteAdquisicion { get; set; }

    [Column("nombre_plan")]
    [StringLength(255)]
    public string NombrePlan { get; set; } = null!;

    [Column("estado_suscripcion")]
    [StringLength(50)]
    public string EstadoSuscripcion { get; set; } = null!;

    [Column("fecha_inicio")]
    public DateOnly FechaInicio { get; set; }

    [Column("fecha_vencimiento")]
    public DateOnly? FechaVencimiento { get; set; }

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

    [InverseProperty("IdSuscripcionLecturaNavigation")]
    public virtual ICollection<ArchivoDigital> ArchivoDigital { get; set; } = new List<ArchivoDigital>();

    [ForeignKey("IdFuenteAdquisicion")]
    [InverseProperty("SuscripcionLectura")]
    public virtual FuenteAdquisicion IdFuenteAdquisicionNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("SuscripcionLecturaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
