using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("idioma")]
[Index("CodigoIso", Name = "uq_idioma_codigo_iso", IsUnique = true)]
public partial class Idioma
{
    [Key]
    [Column("id_idioma")]
    public long IdIdioma { get; set; }

    [Column("codigo_iso")]
    [StringLength(10)]
    public string CodigoIso { get; set; } = null!;

    [Column("nombre_idioma")]
    [StringLength(255)]
    public string NombreIdioma { get; set; } = null!;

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

    [InverseProperty("IdIdiomaNavigation")]
    public virtual ICollection<Edicion> Edicion { get; set; } = new List<Edicion>();

    [InverseProperty("IdIdiomaNavigation")]
    public virtual ICollection<PreferenciaUsuario> PreferenciaUsuario { get; set; } = new List<PreferenciaUsuario>();
}
