using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("historial_credencial")]
[Index("IdUsuario", Name = "idx_historial_credencial_id_usuario")]
public partial class HistorialCredencial
{
    [Key]
    [Column("id_historial_credencial")]
    public long IdHistorialCredencial { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("hash_anterior")]
    [StringLength(255)]
    public string HashAnterior { get; set; } = null!;

    [Column("algoritmo_hash")]
    [StringLength(30)]
    public string AlgoritmoHash { get; set; } = null!;

    [Column("fecha_registro")]
    public DateTime FechaRegistro { get; set; }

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
    [InverseProperty("HistorialCredencialIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
