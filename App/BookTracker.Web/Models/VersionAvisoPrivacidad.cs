using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("version_aviso_privacidad")]
[Index("NumeroVersion", Name = "uq_version_aviso_privacidad_numero_version", IsUnique = true)]
public partial class VersionAvisoPrivacidad
{
    [Key]
    [Column("id_version_aviso_privacidad")]
    public long IdVersionAvisoPrivacidad { get; set; }

    [Column("numero_version")]
    [StringLength(50)]
    public string NumeroVersion { get; set; } = null!;

    [Column("contenido_legal")]
    public string ContenidoLegal { get; set; } = null!;

    [Column("fecha_vigencia")]
    public DateOnly FechaVigencia { get; set; }

    [Column("es_vigente")]
    public bool EsVigente { get; set; }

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

    [InverseProperty("IdVersionAvisoPrivacidadNavigation")]
    public virtual ICollection<ConsentimientoPrivacidad> ConsentimientoPrivacidad { get; set; } = new List<ConsentimientoPrivacidad>();
}
