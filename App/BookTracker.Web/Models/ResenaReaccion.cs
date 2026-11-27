using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("resena_reaccion")]
[Index("IdResena", Name = "idx_resena_reaccion_id_resena")]
[Index("IdUsuario", Name = "idx_resena_reaccion_id_usuario")]
[Index("IdResena", "IdUsuario", Name = "uq_resena_reaccion_comp", IsUnique = true)]
public partial class ResenaReaccion
{
    [Key]
    [Column("id_resena_reaccion")]
    public long IdResenaReaccion { get; set; }

    [Column("id_resena")]
    public long IdResena { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("tipo_reaccion")]
    [StringLength(50)]
    public string TipoReaccion { get; set; } = null!;

    [Column("fecha_reaccion")]
    public DateTime FechaReaccion { get; set; }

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

    [ForeignKey("IdResena")]
    [InverseProperty("ResenaReaccion")]
    public virtual Resena IdResenaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("ResenaReaccionIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
