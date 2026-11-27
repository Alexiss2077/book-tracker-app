using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("usuario_rol")]
[Index("IdRol", Name = "idx_usuario_rol_id_rol")]
[Index("IdUsuario", Name = "idx_usuario_rol_id_usuario")]
[Index("IdUsuario", "IdRol", Name = "uq_usuario_rol_comp", IsUnique = true)]
public partial class UsuarioRol
{
    [Key]
    [Column("id_usuario_rol")]
    public long IdUsuarioRol { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_rol")]
    public long IdRol { get; set; }

    [Column("fecha_asignacion")]
    public DateTime FechaAsignacion { get; set; }

    [Column("fecha_expiracion")]
    public DateTime? FechaExpiracion { get; set; }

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

    [ForeignKey("IdRol")]
    [InverseProperty("UsuarioRol")]
    public virtual Rol IdRolNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("UsuarioRolIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
