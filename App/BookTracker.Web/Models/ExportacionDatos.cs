using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("exportacion_datos")]
[Index("IdUsuario", Name = "idx_exportacion_datos_id_usuario")]
public partial class ExportacionDatos
{
    [Key]
    [Column("id_exportacion_datos")]
    public long IdExportacionDatos { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("formato_archivo")]
    [StringLength(30)]
    public string FormatoArchivo { get; set; } = null!;

    [Column("estado_exportacion")]
    [StringLength(50)]
    public string EstadoExportacion { get; set; } = null!;

    [Column("hash_sha256")]
    [StringLength(64)]
    public string HashSha256 { get; set; } = null!;

    [Column("fecha_solicitud")]
    public DateTime FechaSolicitud { get; set; }

    [Column("fecha_expiracion")]
    public DateTime? FechaExpiracion { get; set; }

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
    [InverseProperty("ExportacionDatosIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
