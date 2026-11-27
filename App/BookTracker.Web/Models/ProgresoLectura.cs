using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("progreso_lectura")]
[Index("IdCicloLectura", Name = "idx_progreso_lectura_id_ciclo_lectura")]
[Index("IdSesionLectura", Name = "idx_progreso_lectura_id_sesion_lectura")]
public partial class ProgresoLectura
{
    [Key]
    [Column("id_progreso_lectura")]
    public long IdProgresoLectura { get; set; }

    [Column("id_ciclo_lectura")]
    public long IdCicloLectura { get; set; }

    [Column("id_sesion_lectura")]
    public long? IdSesionLectura { get; set; }

    [Column("pagina_actual")]
    public int PaginaActual { get; set; }

    [Column("porcentaje_avance")]
    [Precision(5, 2)]
    public decimal PorcentajeAvance { get; set; }

    [Column("fecha_registro")]
    public DateTime FechaRegistro { get; set; }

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

    [ForeignKey("IdCicloLectura")]
    [InverseProperty("ProgresoLectura")]
    public virtual CicloLectura IdCicloLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdSesionLectura")]
    [InverseProperty("ProgresoLectura")]
    public virtual SesionLectura? IdSesionLecturaNavigation { get; set; }
}
