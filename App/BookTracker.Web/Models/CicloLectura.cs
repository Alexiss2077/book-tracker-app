using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("ciclo_lectura")]
[Index("IdEjemplarUsuario", Name = "idx_ciclo_lectura_id_ejemplar_usuario")]
[Index("IdEjemplarUsuario", "NumeroLectura", Name = "uq_ciclo_lectura_comp", IsUnique = true)]
public partial class CicloLectura
{
    [Key]
    [Column("id_ciclo_lectura")]
    public long IdCicloLectura { get; set; }

    [Column("id_ejemplar_usuario")]
    public long IdEjemplarUsuario { get; set; }

    [Column("numero_lectura")]
    public int NumeroLectura { get; set; }

    [Column("fecha_inicio")]
    public DateOnly FechaInicio { get; set; }

    [Column("fecha_fin")]
    public DateOnly? FechaFin { get; set; }

    [Column("estado_ciclo")]
    [StringLength(50)]
    public string EstadoCiclo { get; set; } = null!;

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

    [InverseProperty("IdCicloLecturaNavigation")]
    public virtual Calificacion? Calificacion { get; set; }

    [InverseProperty("IdCicloLecturaNavigation")]
    public virtual ICollection<Cita> Cita { get; set; } = new List<Cita>();

    [ForeignKey("IdEjemplarUsuario")]
    [InverseProperty("CicloLectura")]
    public virtual EjemplarUsuario IdEjemplarUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdCicloLecturaNavigation")]
    public virtual ICollection<Nota> Nota { get; set; } = new List<Nota>();

    [InverseProperty("IdCicloLecturaNavigation")]
    public virtual ICollection<ProgresoLectura> ProgresoLectura { get; set; } = new List<ProgresoLectura>();

    [InverseProperty("IdCicloLecturaNavigation")]
    public virtual ICollection<Resena> Resena { get; set; } = new List<Resena>();

    [InverseProperty("IdCicloLecturaNavigation")]
    public virtual ICollection<SesionLectura> SesionLectura { get; set; } = new List<SesionLectura>();
}
