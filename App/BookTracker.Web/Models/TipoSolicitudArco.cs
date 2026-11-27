using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("tipo_solicitud_arco")]
[Index("CodigoArco", Name = "uq_tipo_solicitud_arco_codigo_arco", IsUnique = true)]
public partial class TipoSolicitudArco
{
    [Key]
    [Column("id_tipo_solicitud_arco")]
    public long IdTipoSolicitudArco { get; set; }

    [Column("codigo_arco")]
    [StringLength(50)]
    public string CodigoArco { get; set; } = null!;

    [Column("nombre_tipo")]
    [StringLength(255)]
    public string NombreTipo { get; set; } = null!;

    [Column("plazo_dias_habiles")]
    public int PlazoDiasHabiles { get; set; }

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

    [InverseProperty("IdTipoSolicitudArcoNavigation")]
    public virtual ICollection<SolicitudArco> SolicitudArco { get; set; } = new List<SolicitudArco>();
}
