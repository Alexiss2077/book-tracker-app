using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("libro")]
public partial class Libro
{
    [Key]
    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("titulo_original")]
    [StringLength(255)]
    public string TituloOriginal { get; set; } = null!;

    [Column("anio_publicacion_original")]
    public int? AnioPublicacionOriginal { get; set; }

    [Column("sinopsis")]
    public string? Sinopsis { get; set; }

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

    [InverseProperty("IdLibroNavigation")]
    public virtual ICollection<Edicion> Edicion { get; set; } = new List<Edicion>();

    [InverseProperty("IdLibroNavigation")]
    public virtual ICollection<LibroAutor> LibroAutor { get; set; } = new List<LibroAutor>();

    [InverseProperty("IdLibroNavigation")]
    public virtual ICollection<LibroClub> LibroClub { get; set; } = new List<LibroClub>();

    [InverseProperty("IdLibroNavigation")]
    public virtual ICollection<LibroGenero> LibroGenero { get; set; } = new List<LibroGenero>();

    [InverseProperty("IdLibroNavigation")]
    public virtual ICollection<LibroSerie> LibroSerie { get; set; } = new List<LibroSerie>();

    [InverseProperty("IdLibroNavigation")]
    public virtual ICollection<RecomendacionLibro> RecomendacionLibro { get; set; } = new List<RecomendacionLibro>();

    [InverseProperty("IdLibroNavigation")]
    public virtual ICollection<WishlistItem> WishlistItem { get; set; } = new List<WishlistItem>();
}
