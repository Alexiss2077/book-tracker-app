using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("reporte_generado")]
[Index("IdUsuario", Name = "idx_reporte_generado_id_usuario")]
public partial class ReporteGenerado
{
    [Key]
    [Column("id_reporte_generado")]
    public long IdReporteGenerado { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("tipo_reporte")]
    [StringLength(50)]
    public string TipoReporte { get; set; } = null!;

    [Column("formato_exportacion")]
    [StringLength(30)]
    public string FormatoExportacion { get; set; } = null!;

    [Column("ruta_archivo")]
    [StringLength(500)]
    public string RutaArchivo { get; set; } = null!;

    [Column("fecha_generacion")]
    public DateTime FechaGeneracion { get; set; }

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
    [InverseProperty("ReporteGeneradoIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
