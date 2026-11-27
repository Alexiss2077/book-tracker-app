using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("estante")]
[Index("IdUsuario", Name = "idx_estante_id_usuario")]
[Index("IdUsuario", "NombreEstante", Name = "uq_estante_comp", IsUnique = true)]
public partial class Estante
{
    [Key]
    [Column("id_estante")]
    public long IdEstante { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_estante")]
    [StringLength(255)]
    public string NombreEstante { get; set; } = null!;

    [Column("es_publico")]
    public bool EsPublico { get; set; }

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

    [InverseProperty("IdEstanteNavigation")]
    public virtual ICollection<EstanteEjemplar> EstanteEjemplar { get; set; } = new List<EstanteEjemplar>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("EstanteIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
