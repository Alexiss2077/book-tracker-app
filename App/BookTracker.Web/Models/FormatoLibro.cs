using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("formato_libro")]
[Index("CodigoFormato", Name = "uq_formato_libro_codigo_formato", IsUnique = true)]
public partial class FormatoLibro
{
    [Key]
    [Column("id_formato_libro")]
    public long IdFormatoLibro { get; set; }

    [Column("codigo_formato")]
    [StringLength(50)]
    public string CodigoFormato { get; set; } = null!;

    [Column("nombre_formato")]
    [StringLength(255)]
    public string NombreFormato { get; set; } = null!;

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

    [InverseProperty("IdFormatoLibroNavigation")]
    public virtual ICollection<Edicion> Edicion { get; set; } = new List<Edicion>();
}
