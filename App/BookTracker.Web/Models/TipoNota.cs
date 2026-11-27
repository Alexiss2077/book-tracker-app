using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("tipo_nota")]
[Index("CodigoTipo", Name = "uq_tipo_nota_codigo_tipo", IsUnique = true)]
public partial class TipoNota
{
    [Key]
    [Column("id_tipo_nota")]
    public long IdTipoNota { get; set; }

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

    [InverseProperty("IdTipoNotaNavigation")]
    public virtual ICollection<Nota> Nota { get; set; } = new List<Nota>();
}
