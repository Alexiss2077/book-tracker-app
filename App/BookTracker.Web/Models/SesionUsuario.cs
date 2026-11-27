using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("sesion_usuario")]
[Index("IdDispositivoUsuario", Name = "idx_sesion_usuario_id_dispositivo_usuario")]
[Index("IdUsuario", Name = "idx_sesion_usuario_id_usuario")]
[Index("HashToken", Name = "uq_sesion_usuario_hash_token", IsUnique = true)]
public partial class SesionUsuario
{
    [Key]
    [Column("id_sesion_usuario")]
    public long IdSesionUsuario { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_dispositivo_usuario")]
    public long IdDispositivoUsuario { get; set; }

    [Column("hash_token")]
    [StringLength(255)]
    public string HashToken { get; set; } = null!;

    [Column("ip_origen")]
    [StringLength(50)]
    public string IpOrigen { get; set; } = null!;

    [Column("agente_usuario")]
    [StringLength(255)]
    public string AgenteUsuario { get; set; } = null!;

    [Column("fecha_inicio")]
    public DateTime FechaInicio { get; set; }

    [Column("fecha_expiracion")]
    public DateTime FechaExpiracion { get; set; }

    [Column("fecha_cierre")]
    public DateTime? FechaCierre { get; set; }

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

    [InverseProperty("IdSesionUsuarioNavigation")]
    public virtual ICollection<BitacoraAcceso> BitacoraAcceso { get; set; } = new List<BitacoraAcceso>();

    [ForeignKey("IdDispositivoUsuario")]
    [InverseProperty("SesionUsuario")]
    public virtual DispositivoUsuario IdDispositivoUsuarioNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("SesionUsuarioIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
