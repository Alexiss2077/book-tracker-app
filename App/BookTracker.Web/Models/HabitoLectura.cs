using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("habito_lectura")]
[Index("IdUsuario", Name = "idx_habito_lectura_id_usuario")]
public partial class HabitoLectura
{
    [Key]
    [Column("id_habito_lectura")]
    public long IdHabitoLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_habito")]
    [StringLength(255)]
    public string NombreHabito { get; set; } = null!;

    [Column("minutos_objetivo_diario")]
    public int MinutosObjetivoDiario { get; set; }

    [Column("fecha_inicio")]
    public DateOnly FechaInicio { get; set; }

    [Column("activo_habito")]
    public bool ActivoHabito { get; set; }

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

    [InverseProperty("IdHabitoLecturaNavigation")]
    public virtual ICollection<HabitoProgramacion> HabitoProgramacion { get; set; } = new List<HabitoProgramacion>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("HabitoLecturaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdHabitoLecturaNavigation")]
    public virtual ICollection<RachaLectura> RachaLectura { get; set; } = new List<RachaLectura>();

    [InverseProperty("IdHabitoLecturaNavigation")]
    public virtual ICollection<Recordatorio> Recordatorio { get; set; } = new List<Recordatorio>();

    [InverseProperty("IdHabitoLecturaNavigation")]
    public virtual ICollection<RegistroHabito> RegistroHabito { get; set; } = new List<RegistroHabito>();
}
