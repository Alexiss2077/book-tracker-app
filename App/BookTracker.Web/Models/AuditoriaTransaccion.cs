using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("auditoria_transaccion")]
[Index("FechaOperacion", Name = "idx_auditoria_transaccion_fecha_operacion")]
[Index("IdUsuario", Name = "idx_auditoria_transaccion_id_usuario")]
[Index("TipoOperacion", Name = "idx_auditoria_transaccion_tipo_operacion")]
public partial class AuditoriaTransaccion
{
    [Key]
    [Column("id_auditoria_transaccion")]
    public long IdAuditoriaTransaccion { get; set; }

    [Column("id_usuario")]
    public long? IdUsuario { get; set; }

    [Column("nombre_tabla")]
    [StringLength(80)]
    public string NombreTabla { get; set; } = null!;

    [Column("id_registro_afectado")]
    public long IdRegistroAfectado { get; set; }

    [Column("tipo_operacion")]
    [StringLength(30)]
    public string TipoOperacion { get; set; } = null!;

    [Column("ip_origen")]
    [StringLength(50)]
    public string? IpOrigen { get; set; }

    [Column("fecha_operacion")]
    public DateTime FechaOperacion { get; set; }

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

    [InverseProperty("IdAuditoriaTransaccionNavigation")]
    public virtual ICollection<AuditoriaDetalleCambio> AuditoriaDetalleCambio { get; set; } = new List<AuditoriaDetalleCambio>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("AuditoriaTransaccionIdUsuarioNavigation")]
    public virtual Usuario? IdUsuarioNavigation { get; set; }
}
