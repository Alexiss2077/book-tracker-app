using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("resena_comentario")]
[Index("IdResena", Name = "idx_resena_comentario_id_resena")]
[Index("IdUsuario", Name = "idx_resena_comentario_id_usuario")]
public partial class ResenaComentario
{
    [Key]
    [Column("id_resena_comentario")]
    public long IdResenaComentario { get; set; }

    [Column("id_resena")]
    public long IdResena { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("contenido_comentario")]
    public string ContenidoComentario { get; set; } = null!;

    [Column("fecha_comentario")]
    public DateTime FechaComentario { get; set; }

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
    [InverseProperty("ResenaComentario")]
    public virtual Resena IdResenaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("ResenaComentarioIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
