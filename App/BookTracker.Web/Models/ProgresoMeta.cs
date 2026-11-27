using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("progreso_meta")]
[Index("IdMetaLectura", Name = "idx_progreso_meta_id_meta_lectura")]
public partial class ProgresoMeta
{
    [Key]
    [Column("id_progreso_meta")]
    public long IdProgresoMeta { get; set; }

    [Column("id_meta_lectura")]
    public long IdMetaLectura { get; set; }

    [Column("valor_acumulado")]
    public int ValorAcumulado { get; set; }

    [Column("porcentaje_cumplimiento")]
    [Precision(5, 2)]
    public decimal PorcentajeCumplimiento { get; set; }

    [Column("fecha_corte")]
    public DateOnly FechaCorte { get; set; }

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

    [ForeignKey("IdMetaLectura")]
    [InverseProperty("ProgresoMeta")]
    public virtual MetaLectura IdMetaLecturaNavigation { get; set; } = null!;
}
