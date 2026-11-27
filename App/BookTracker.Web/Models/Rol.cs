using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("rol")]
[Index("CodigoRol", Name = "uq_rol_codigo_rol", IsUnique = true)]
[Index("NombreRol", Name = "uq_rol_nombre_rol", IsUnique = true)]
public partial class Rol
{
    [Key]
    [Column("id_rol")]
    public long IdRol { get; set; }

    [Column("codigo_rol")]
    [StringLength(50)]
    public string CodigoRol { get; set; } = null!;

    [Column("nombre_rol")]
    [StringLength(255)]
    public string NombreRol { get; set; } = null!;

    [Column("nivel_jerarquia")]
    public int NivelJerarquia { get; set; }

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

    [InverseProperty("IdRolNavigation")]
    public virtual PoliticaContrasena? PoliticaContrasena { get; set; }

    [InverseProperty("IdRolNavigation")]
    public virtual ICollection<RolPermiso> RolPermiso { get; set; } = new List<RolPermiso>();

    [InverseProperty("IdRolNavigation")]
    public virtual ICollection<UsuarioRol> UsuarioRol { get; set; } = new List<UsuarioRol>();
}
