using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("credencial_usuario")]
[Index("IdUsuario", Name = "idx_credencial_usuario_id_usuario")]
[Index("IdUsuario", Name = "uq_credencial_usuario_id_usuario", IsUnique = true)]
public partial class CredencialUsuario
{
    [Key]
    [Column("id_credencial_usuario")]
    public long IdCredencialUsuario { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("hash_contrasena")]
    [StringLength(255)]
    public string HashContrasena { get; set; } = null!;

    [Column("algoritmo_hash")]
    [StringLength(30)]
    public string AlgoritmoHash { get; set; } = null!;

    [Column("costo_hash")]
    public int CostoHash { get; set; }

    [Column("fecha_ultimo_cambio")]
    public DateTime FechaUltimoCambio { get; set; }

    [Column("requiere_cambio")]
    public bool RequiereCambio { get; set; }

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
    [InverseProperty("CredencialUsuarioIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
