using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("libro_serie")]
[Index("IdLibro", Name = "idx_libro_serie_id_libro")]
[Index("IdSerieLibro", Name = "idx_libro_serie_id_serie_libro")]
[Index("IdLibro", "IdSerieLibro", Name = "uq_libro_serie_comp", IsUnique = true)]
public partial class LibroSerie
{
    [Key]
    [Column("id_libro_serie")]
    public long IdLibroSerie { get; set; }

    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("id_serie_libro")]
    public long IdSerieLibro { get; set; }

    [Column("numero_volumen")]
    [Precision(6, 2)]
    public decimal NumeroVolumen { get; set; }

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

    [ForeignKey("IdLibro")]
    [InverseProperty("LibroSerie")]
    public virtual Libro IdLibroNavigation { get; set; } = null!;

    [ForeignKey("IdSerieLibro")]
    [InverseProperty("LibroSerie")]
    public virtual SerieLibro IdSerieLibroNavigation { get; set; } = null!;
}
