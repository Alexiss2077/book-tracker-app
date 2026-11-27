using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("tipo_evento_notificacion")]
[Index("CodigoEvento", Name = "uq_tipo_evento_notificacion_codigo_evento", IsUnique = true)]
public partial class TipoEventoNotificacion
{
    [Key]
    [Column("id_tipo_evento_notificacion")]
    public long IdTipoEventoNotificacion { get; set; }

    [Column("codigo_evento")]
    [StringLength(50)]
    public string CodigoEvento { get; set; } = null!;

    [Column("nombre_evento")]
    [StringLength(255)]
    public string NombreEvento { get; set; } = null!;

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

    [InverseProperty("IdTipoEventoNotificacionNavigation")]
    public virtual ICollection<Notificacion> Notificacion { get; set; } = new List<Notificacion>();

    [InverseProperty("IdTipoEventoNotificacionNavigation")]
    public virtual ICollection<PreferenciaNotificacion> PreferenciaNotificacion { get; set; } = new List<PreferenciaNotificacion>();
}
