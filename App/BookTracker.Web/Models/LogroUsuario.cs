using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("logro_usuario")]
[Index("IdLogro", Name = "idx_logro_usuario_id_logro")]
[Index("IdUsuario", Name = "idx_logro_usuario_id_usuario")]
[Index("IdLogro", "IdUsuario", Name = "uq_logro_usuario_comp", IsUnique = true)]
public partial class LogroUsuario
{
    [Key]
    [Column("id_logro_usuario")]
    public long IdLogroUsuario { get; set; }

    [Column("id_logro")]
    public long IdLogro { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("fecha_obtencion")]
    public DateTime FechaObtencion { get; set; }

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

    [ForeignKey("IdLogro")]
    [InverseProperty("LogroUsuario")]
    public virtual Logro IdLogroNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("LogroUsuarioIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
