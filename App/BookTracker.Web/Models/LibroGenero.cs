using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("libro_genero")]
[Index("IdGenero", Name = "idx_libro_genero_id_genero")]
[Index("IdLibro", Name = "idx_libro_genero_id_libro")]
[Index("IdLibro", "IdGenero", Name = "uq_libro_genero_comp", IsUnique = true)]
public partial class LibroGenero
{
    [Key]
    [Column("id_libro_genero")]
    public long IdLibroGenero { get; set; }

    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("id_genero")]
    public long IdGenero { get; set; }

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

    [ForeignKey("IdGenero")]
    [InverseProperty("LibroGenero")]
    public virtual Genero IdGeneroNavigation { get; set; } = null!;

    [ForeignKey("IdLibro")]
    [InverseProperty("LibroGenero")]
    public virtual Libro IdLibroNavigation { get; set; } = null!;
}
