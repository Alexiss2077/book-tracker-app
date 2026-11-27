using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("permiso")]
[Index("CodigoPermiso", Name = "uq_permiso_codigo_permiso", IsUnique = true)]
public partial class Permiso
{
    [Key]
    [Column("id_permiso")]
    public long IdPermiso { get; set; }

    [Column("codigo_permiso")]
    [StringLength(50)]
    public string CodigoPermiso { get; set; } = null!;

    [Column("modulo")]
    [StringLength(80)]
    public string Modulo { get; set; } = null!;

    [Column("accion")]
    [StringLength(80)]
    public string Accion { get; set; } = null!;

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

    [InverseProperty("IdPermisoNavigation")]
    public virtual ICollection<RolPermiso> RolPermiso { get; set; } = new List<RolPermiso>();
}
