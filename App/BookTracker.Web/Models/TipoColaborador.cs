using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("tipo_colaborador")]
[Index("CodigoTipo", Name = "uq_tipo_colaborador_codigo_tipo", IsUnique = true)]
public partial class TipoColaborador
{
    [Key]
    [Column("id_tipo_colaborador")]
    public long IdTipoColaborador { get; set; }

    [Column("codigo_tipo")]
    [StringLength(50)]
    public string CodigoTipo { get; set; } = null!;

    [Column("nombre_tipo")]
    [StringLength(255)]
    public string NombreTipo { get; set; } = null!;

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

    [InverseProperty("IdTipoColaboradorNavigation")]
    public virtual ICollection<LibroAutor> LibroAutor { get; set; } = new List<LibroAutor>();
}
