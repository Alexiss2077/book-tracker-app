using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("rol_permiso")]
[Index("IdPermiso", Name = "idx_rol_permiso_id_permiso")]
[Index("IdRol", Name = "idx_rol_permiso_id_rol")]
[Index("IdRol", "IdPermiso", Name = "uq_rol_permiso_comp", IsUnique = true)]
public partial class RolPermiso
{
    [Key]
    [Column("id_rol_permiso")]
    public long IdRolPermiso { get; set; }

    [Column("id_rol")]
    public long IdRol { get; set; }

    [Column("id_permiso")]
    public long IdPermiso { get; set; }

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

    [ForeignKey("IdPermiso")]
    [InverseProperty("RolPermiso")]
    public virtual Permiso IdPermisoNavigation { get; set; } = null!;

    [ForeignKey("IdRol")]
    [InverseProperty("RolPermiso")]
    public virtual Rol IdRolNavigation { get; set; } = null!;
}
