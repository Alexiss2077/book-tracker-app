using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("registro_habito")]
[Index("IdHabitoLectura", Name = "idx_registro_habito_id_habito_lectura")]
[Index("IdSesionLectura", Name = "idx_registro_habito_id_sesion_lectura")]
[Index("IdHabitoLectura", "FechaCumplimiento", Name = "uq_registro_habito_comp", IsUnique = true)]
public partial class RegistroHabito
{
    [Key]
    [Column("id_registro_habito")]
    public long IdRegistroHabito { get; set; }

    [Column("id_habito_lectura")]
    public long IdHabitoLectura { get; set; }

    [Column("id_sesion_lectura")]
    public long? IdSesionLectura { get; set; }

    [Column("fecha_cumplimiento")]
    public DateOnly FechaCumplimiento { get; set; }

    [Column("minutos_registrados")]
    public int MinutosRegistrados { get; set; }

    [Column("cumplido")]
    public bool Cumplido { get; set; }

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
    [InverseProperty("RegistroHabito")]
    public virtual HabitoLectura IdHabitoLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdSesionLectura")]
    [InverseProperty("RegistroHabito")]
    public virtual SesionLectura? IdSesionLecturaNavigation { get; set; }
}
