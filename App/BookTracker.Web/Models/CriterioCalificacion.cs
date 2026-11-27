using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("criterio_calificacion")]
[Index("CodigoCriterio", Name = "uq_criterio_calificacion_codigo_criterio", IsUnique = true)]
public partial class CriterioCalificacion
{
    [Key]
    [Column("id_criterio_calificacion")]
    public long IdCriterioCalificacion { get; set; }

    [Column("codigo_criterio")]
    [StringLength(50)]
    public string CodigoCriterio { get; set; } = null!;

    [Column("nombre_criterio")]
    [StringLength(255)]
    public string NombreCriterio { get; set; } = null!;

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

    [InverseProperty("IdCriterioCalificacionNavigation")]
    public virtual ICollection<CalificacionCriterio> CalificacionCriterio { get; set; } = new List<CalificacionCriterio>();
}
