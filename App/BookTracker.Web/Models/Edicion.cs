using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("edicion")]
[Index("IdEditorial", Name = "idx_edicion_id_editorial")]
[Index("IdFormatoLibro", Name = "idx_edicion_id_formato_libro")]
[Index("IdIdioma", Name = "idx_edicion_id_idioma")]
[Index("IdLibro", Name = "idx_edicion_id_libro")]
[Index("Isbn13", Name = "uq_edicion_isbn_13", IsUnique = true)]
public partial class Edicion
{
    [Key]
    [Column("id_edicion")]
    public long IdEdicion { get; set; }

    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("id_editorial")]
    public long IdEditorial { get; set; }

    [Column("id_idioma")]
    public long IdIdioma { get; set; }

    [Column("id_formato_libro")]
    public long IdFormatoLibro { get; set; }

    [Column("isbn_10")]
    [Unicode(false)] // VARCHAR en ambos DDL: evita conversiones implicitas y permite usar el indice
    [StringLength(10)]
    public string? Isbn10 { get; set; }

    [Column("isbn_13")]
    [Unicode(false)] // VARCHAR en ambos DDL: evita conversiones implicitas y permite usar el indice
    [StringLength(13)]
    public string Isbn13 { get; set; } = null!;

    [Column("anio_edicion")]
    public int AnioEdicion { get; set; }

    [Column("numero_paginas")]
    public int NumeroPaginas { get; set; }

    [Column("url_portada")]
    [StringLength(500)]
    public string? UrlPortada { get; set; }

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

    [InverseProperty("IdEdicionNavigation")]
    public virtual ICollection<EjemplarUsuario> EjemplarUsuario { get; set; } = new List<EjemplarUsuario>();

    [ForeignKey("IdEditorial")]
    [InverseProperty("Edicion")]
    public virtual Editorial IdEditorialNavigation { get; set; } = null!;

    [ForeignKey("IdFormatoLibro")]
    [InverseProperty("Edicion")]
    public virtual FormatoLibro IdFormatoLibroNavigation { get; set; } = null!;

    [ForeignKey("IdIdioma")]
    [InverseProperty("Edicion")]
    public virtual Idioma IdIdiomaNavigation { get; set; } = null!;

    [ForeignKey("IdLibro")]
    [InverseProperty("Edicion")]
    public virtual Libro IdLibroNavigation { get; set; } = null!;
}
