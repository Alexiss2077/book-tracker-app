using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("bloqueo_cuenta")]
[Index("IdUsuario", Name = "idx_bloqueo_cuenta_id_usuario")]
public partial class BloqueoCuenta
{
    [Key]
    [Column("id_bloqueo_cuenta")]
    public long IdBloqueoCuenta { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("tipo_bloqueo")]
    [StringLength(30)]
    public string TipoBloqueo { get; set; } = null!;

    [Column("motivo")]
    [StringLength(255)]
    public string Motivo { get; set; } = null!;

    [Column("fecha_inicio")]
    public DateTime FechaInicio { get; set; }

    [Column("fecha_desbloqueo")]
    public DateTime? FechaDesbloqueo { get; set; }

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

    [ForeignKey("IdUsuario")]
    [InverseProperty("BloqueoCuentaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
