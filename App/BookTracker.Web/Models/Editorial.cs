using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("editorial")]
[Index("NombreEditorial", Name = "uq_editorial_nombre_editorial", IsUnique = true)]
public partial class Editorial
{
    [Key]
    [Column("id_editorial")]
    public long IdEditorial { get; set; }

    [Column("nombre_editorial")]
    [StringLength(255)]
    public string NombreEditorial { get; set; } = null!;

    [Column("pais")]
    [StringLength(80)]
    public string? Pais { get; set; }

    [Column("sitio_web")]
    [StringLength(500)]
    public string? SitioWeb { get; set; }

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

    [InverseProperty("IdEditorialNavigation")]
    public virtual ICollection<Edicion> Edicion { get; set; } = new List<Edicion>();
}
