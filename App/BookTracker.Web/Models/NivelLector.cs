using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("nivel_lector")]
[Index("NombreNivel", Name = "uq_nivel_lector_nombre_nivel", IsUnique = true)]
[Index("NumeroNivel", Name = "uq_nivel_lector_numero_nivel", IsUnique = true)]
public partial class NivelLector
{
    [Key]
    [Column("id_nivel_lector")]
    public long IdNivelLector { get; set; }

    [Column("numero_nivel")]
    public int NumeroNivel { get; set; }

    [Column("nombre_nivel")]
    [StringLength(255)]
    public string NombreNivel { get; set; } = null!;

    [Column("puntos_minimos")]
    public int PuntosMinimos { get; set; }

    [Column("puntos_maximos")]
    public int PuntosMaximos { get; set; }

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

    [InverseProperty("IdNivelLectorNavigation")]
    public virtual ICollection<EstadisticaMensual> EstadisticaMensual { get; set; } = new List<EstadisticaMensual>();
}
