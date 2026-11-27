using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("serie_libro")]
[Index("NombreSerie", Name = "uq_serie_libro_nombre_serie", IsUnique = true)]
public partial class SerieLibro
{
    [Key]
    [Column("id_serie_libro")]
    public long IdSerieLibro { get; set; }

    [Column("nombre_serie")]
    [StringLength(255)]
    public string NombreSerie { get; set; } = null!;

    [Column("total_volumenes")]
    public int? TotalVolumenes { get; set; }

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

    [InverseProperty("IdSerieLibroNavigation")]
    public virtual ICollection<LibroSerie> LibroSerie { get; set; } = new List<LibroSerie>();
}
