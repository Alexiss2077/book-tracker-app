using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("calificacion")]
[Index("IdCicloLectura", Name = "idx_calificacion_id_ciclo_lectura")]
[Index("IdCicloLectura", Name = "uq_calificacion_id_ciclo_lectura", IsUnique = true)]
public partial class Calificacion
{
    [Key]
    [Column("id_calificacion")]
    public long IdCalificacion { get; set; }

    [Column("id_ciclo_lectura")]
    public long IdCicloLectura { get; set; }

    [Column("puntaje_global")]
    [Precision(3, 2)]
    public decimal PuntajeGlobal { get; set; }

    [Column("fecha_calificacion")]
    public DateTime FechaCalificacion { get; set; }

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

    [InverseProperty("IdCalificacionNavigation")]
    public virtual ICollection<CalificacionCriterio> CalificacionCriterio { get; set; } = new List<CalificacionCriterio>();

    [ForeignKey("IdCicloLectura")]
    [InverseProperty("Calificacion")]
    public virtual CicloLectura IdCicloLecturaNavigation { get; set; } = null!;
}
