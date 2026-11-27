using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("movimiento_puntos")]
[Index("IdLogro", Name = "idx_movimiento_puntos_id_logro")]
[Index("IdUsuario", Name = "idx_movimiento_puntos_id_usuario")]
public partial class MovimientoPuntos
{
    [Key]
    [Column("id_movimiento_puntos")]
    public long IdMovimientoPuntos { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_logro")]
    public long? IdLogro { get; set; }

    [Column("tipo_movimiento")]
    [StringLength(50)]
    public string TipoMovimiento { get; set; } = null!;

    [Column("cantidad_puntos")]
    public int CantidadPuntos { get; set; }

    [Column("motivo")]
    [StringLength(255)]
    public string Motivo { get; set; } = null!;

    [Column("fecha_movimiento")]
    public DateTime FechaMovimiento { get; set; }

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
    [InverseProperty("MovimientoPuntos")]
    public virtual Logro? IdLogroNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("MovimientoPuntosIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
