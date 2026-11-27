using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("bitacora_acceso")]
[Index("FechaEvento", Name = "idx_bitacora_acceso_fecha_evento")]
[Index("IdSesionUsuario", Name = "idx_bitacora_acceso_id_sesion_usuario")]
[Index("IdUsuario", Name = "idx_bitacora_acceso_id_usuario")]
[Index("Resultado", Name = "idx_bitacora_acceso_resultado")]
public partial class BitacoraAcceso
{
    [Key]
    [Column("id_bitacora_acceso")]
    public long IdBitacoraAcceso { get; set; }

    [Column("id_usuario")]
    public long? IdUsuario { get; set; }

    [Column("id_sesion_usuario")]
    public long? IdSesionUsuario { get; set; }

    [Column("correo_intentado")]
    [StringLength(150)]
    public string CorreoIntentado { get; set; } = null!;

    [Column("ip_origen")]
    [StringLength(50)]
    public string IpOrigen { get; set; } = null!;

    [Column("resultado")]
    [StringLength(30)]
    public string Resultado { get; set; } = null!;

    [Column("motivo_fallo")]
    [StringLength(255)]
    public string? MotivoFallo { get; set; }

    [Column("fecha_evento")]
    public DateTime FechaEvento { get; set; }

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

    [ForeignKey("IdSesionUsuario")]
    [InverseProperty("BitacoraAcceso")]
    public virtual SesionUsuario? IdSesionUsuarioNavigation { get; set; }

    [ForeignKey("IdUsuario")]
    [InverseProperty("BitacoraAccesoIdUsuarioNavigation")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
