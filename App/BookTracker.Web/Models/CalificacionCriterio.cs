using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("calificacion_criterio")]
[Index("IdCalificacion", Name = "idx_calificacion_criterio_id_calificacion")]
[Index("IdCriterioCalificacion", Name = "idx_calificacion_criterio_id_criterio_calificacion")]
[Index("IdCalificacion", "IdCriterioCalificacion", Name = "uq_calificacion_criterio_comp", IsUnique = true)]
public partial class CalificacionCriterio
{
    [Key]
    [Column("id_calificacion_criterio")]
    public long IdCalificacionCriterio { get; set; }

    [Column("id_calificacion")]
    public long IdCalificacion { get; set; }

    [Column("id_criterio_calificacion")]
    public long IdCriterioCalificacion { get; set; }

    [Column("puntaje_criterio")]
    [Precision(3, 2)]
    public decimal PuntajeCriterio { get; set; }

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

    [ForeignKey("IdCalificacion")]
    [InverseProperty("CalificacionCriterio")]
    public virtual Calificacion IdCalificacionNavigation { get; set; } = null!;

    [ForeignKey("IdCriterioCalificacion")]
    [InverseProperty("CalificacionCriterio")]
    public virtual CriterioCalificacion IdCriterioCalificacionNavigation { get; set; } = null!;
}
