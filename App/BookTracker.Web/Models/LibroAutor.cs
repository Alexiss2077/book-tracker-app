using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("libro_autor")]
[Index("IdAutor", Name = "idx_libro_autor_id_autor")]
[Index("IdLibro", Name = "idx_libro_autor_id_libro")]
[Index("IdTipoColaborador", Name = "idx_libro_autor_id_tipo_colaborador")]
[Index("IdLibro", "IdAutor", "IdTipoColaborador", Name = "uq_libro_autor_comp", IsUnique = true)]
public partial class LibroAutor
{
    [Key]
    [Column("id_libro_autor")]
    public long IdLibroAutor { get; set; }

    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("id_autor")]
    public long IdAutor { get; set; }

    [Column("id_tipo_colaborador")]
    public long IdTipoColaborador { get; set; }

    [Column("orden_credito")]
    public int OrdenCredito { get; set; }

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

    [ForeignKey("IdAutor")]
    [InverseProperty("LibroAutor")]
    public virtual Autor IdAutorNavigation { get; set; } = null!;

    [ForeignKey("IdLibro")]
    [InverseProperty("LibroAutor")]
    public virtual Libro IdLibroNavigation { get; set; } = null!;

    [ForeignKey("IdTipoColaborador")]
    [InverseProperty("LibroAutor")]
    public virtual TipoColaborador IdTipoColaboradorNavigation { get; set; } = null!;
}
