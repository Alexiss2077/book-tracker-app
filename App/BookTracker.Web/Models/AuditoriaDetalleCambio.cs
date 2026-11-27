using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("auditoria_detalle_cambio")]
[Index("IdAuditoriaTransaccion", Name = "idx_auditoria_detalle_cambio_id_auditoria_transaccion")]
public partial class AuditoriaDetalleCambio
{
    [Key]
    [Column("id_auditoria_detalle_cambio")]
    public long IdAuditoriaDetalleCambio { get; set; }

    [Column("id_auditoria_transaccion")]
    public long IdAuditoriaTransaccion { get; set; }

    [Column("nombre_columna")]
    [StringLength(80)]
    public string NombreColumna { get; set; } = null!;

    [Column("valor_anterior")]
    public string? ValorAnterior { get; set; }

    [Column("valor_nuevo")]
    public string? ValorNuevo { get; set; }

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

    [ForeignKey("IdAuditoriaTransaccion")]
    [InverseProperty("AuditoriaDetalleCambio")]
    public virtual AuditoriaTransaccion IdAuditoriaTransaccionNavigation { get; set; } = null!;
}
