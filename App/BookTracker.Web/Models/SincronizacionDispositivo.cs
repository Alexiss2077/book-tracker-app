using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("sincronizacion_dispositivo")]
[Index("IdDispositivoUsuario", Name = "idx_sincronizacion_dispositivo_id_dispositivo_usuario")]
public partial class SincronizacionDispositivo
{
    [Key]
    [Column("id_sincronizacion_dispositivo")]
    public long IdSincronizacionDispositivo { get; set; }

    [Column("id_dispositivo_usuario")]
    public long IdDispositivoUsuario { get; set; }

    [Column("tipo_sincronizacion")]
    [StringLength(50)]
    public string TipoSincronizacion { get; set; } = null!;

    [Column("registros_sincronizados")]
    public int RegistrosSincronizados { get; set; }

    [Column("resultado_sync")]
    [StringLength(30)]
    public string ResultadoSync { get; set; } = null!;

    [Column("fecha_sincronizacion")]
    public DateTime FechaSincronizacion { get; set; }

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

    [ForeignKey("IdDispositivoUsuario")]
    [InverseProperty("SincronizacionDispositivo")]
    public virtual DispositivoUsuario IdDispositivoUsuarioNavigation { get; set; } = null!;
}
