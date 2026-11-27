using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("seguimiento_usuario")]
[Index("IdUsuarioSeguido", Name = "idx_seguimiento_usuario_id_usuario_seguido")]
[Index("IdUsuarioSeguidor", Name = "idx_seguimiento_usuario_id_usuario_seguidor")]
[Index("IdUsuarioSeguidor", "IdUsuarioSeguido", Name = "uq_seguimiento_usuario_comp", IsUnique = true)]
public partial class SeguimientoUsuario
{
    [Key]
    [Column("id_seguimiento_usuario")]
    public long IdSeguimientoUsuario { get; set; }

    [Column("id_usuario_seguidor")]
    public long IdUsuarioSeguidor { get; set; }

    [Column("id_usuario_seguido")]
    public long IdUsuarioSeguido { get; set; }

    [Column("fecha_seguimiento")]
    public DateTime FechaSeguimiento { get; set; }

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

    [ForeignKey("IdUsuarioSeguido")]
    [InverseProperty("SeguimientoUsuarioIdUsuarioSeguidoNavigation")]
    public virtual Usuario IdUsuarioSeguidoNavigation { get; set; } = null!;

    [ForeignKey("IdUsuarioSeguidor")]
    [InverseProperty("SeguimientoUsuarioIdUsuarioSeguidorNavigation")]
    public virtual Usuario IdUsuarioSeguidorNavigation { get; set; } = null!;
}
