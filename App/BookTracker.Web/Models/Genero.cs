using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("genero")]
[Index("IdGeneroPadre", Name = "idx_genero_id_genero_padre")]
[Index("NombreGenero", Name = "uq_genero_nombre_genero", IsUnique = true)]
public partial class Genero
{
    [Key]
    [Column("id_genero")]
    public long IdGenero { get; set; }

    [Column("id_genero_padre")]
    public long? IdGeneroPadre { get; set; }

    [Column("nombre_genero")]
    [StringLength(255)]
    public string NombreGenero { get; set; } = null!;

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

    [ForeignKey("IdGeneroPadre")]
    [InverseProperty("InverseIdGeneroPadreNavigation")]
    public virtual Genero? IdGeneroPadreNavigation { get; set; }

    [InverseProperty("IdGeneroPadreNavigation")]
    public virtual ICollection<Genero> InverseIdGeneroPadreNavigation { get; set; } = new List<Genero>();

    [InverseProperty("IdGeneroNavigation")]
    public virtual ICollection<LibroGenero> LibroGenero { get; set; } = new List<LibroGenero>();
}
