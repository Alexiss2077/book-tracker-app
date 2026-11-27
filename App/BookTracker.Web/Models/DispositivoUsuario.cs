using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("dispositivo_usuario")]
[Index("IdUsuario", Name = "idx_dispositivo_usuario_id_usuario")]
public partial class DispositivoUsuario
{
    [Key]
    [Column("id_dispositivo_usuario")]
    public long IdDispositivoUsuario { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_dispositivo")]
    [StringLength(255)]
    public string NombreDispositivo { get; set; } = null!;

    [Column("sistema_operativo")]
    [StringLength(100)]
    public string SistemaOperativo { get; set; } = null!;

    [Column("huella_dispositivo")]
    [StringLength(255)]
    public string HuellaDispositivo { get; set; } = null!;

    [Column("es_confiable")]
    public bool EsConfiable { get; set; }

    [Column("ultimo_acceso")]
    public DateTime? UltimoAcceso { get; set; }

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
    [InverseProperty("DispositivoUsuarioIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdDispositivoUsuarioNavigation")]
    public virtual ICollection<SesionLectura> SesionLectura { get; set; } = new List<SesionLectura>();

    [InverseProperty("IdDispositivoUsuarioNavigation")]
    public virtual ICollection<SesionUsuario> SesionUsuario { get; set; } = new List<SesionUsuario>();

    [InverseProperty("IdDispositivoUsuarioNavigation")]
    public virtual ICollection<SincronizacionDispositivo> SincronizacionDispositivo { get; set; } = new List<SincronizacionDispositivo>();
}
