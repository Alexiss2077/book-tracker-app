using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("solicitud_arco")]
[Index("IdTipoSolicitudArco", Name = "idx_solicitud_arco_id_tipo_solicitud_arco")]
[Index("IdUsuario", Name = "idx_solicitud_arco_id_usuario")]
[Index("Folio", Name = "uq_solicitud_arco_folio", IsUnique = true)]
public partial class SolicitudArco
{
    [Key]
    [Column("id_solicitud_arco")]
    public long IdSolicitudArco { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_tipo_solicitud_arco")]
    public long IdTipoSolicitudArco { get; set; }

    [Column("folio")]
    [StringLength(50)]
    public string Folio { get; set; } = null!;

    [Column("estado_solicitud")]
    [StringLength(50)]
    public string EstadoSolicitud { get; set; } = null!;

    [Column("detalle_solicitud")]
    public string DetalleSolicitud { get; set; } = null!;

    [Column("resolucion")]
    public string? Resolucion { get; set; }

    [Column("fecha_solicitud")]
    public DateTime FechaSolicitud { get; set; }

    [Column("fecha_resolucion")]
    public DateTime? FechaResolucion { get; set; }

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

    [ForeignKey("IdTipoSolicitudArco")]
    [InverseProperty("SolicitudArco")]
    public virtual TipoSolicitudArco IdTipoSolicitudArcoNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("SolicitudArcoIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
