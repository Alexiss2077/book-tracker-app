using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("habito_programacion")]
[Index("IdHabitoLectura", Name = "idx_habito_programacion_id_habito_lectura")]
[Index("IdHabitoLectura", "DiaSemana", "HoraProgramada", Name = "uq_habito_programacion_comp", IsUnique = true)]
public partial class HabitoProgramacion
{
    [Key]
    [Column("id_habito_programacion")]
    public long IdHabitoProgramacion { get; set; }

    [Column("id_habito_lectura")]
    public long IdHabitoLectura { get; set; }

    [Column("dia_semana")]
    public int DiaSemana { get; set; }

    [Column("hora_programada")]
    [Precision(0)]
    public TimeOnly HoraProgramada { get; set; }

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

    [ForeignKey("IdHabitoLectura")]
    [InverseProperty("HabitoProgramacion")]
    public virtual HabitoLectura IdHabitoLecturaNavigation { get; set; } = null!;
}
