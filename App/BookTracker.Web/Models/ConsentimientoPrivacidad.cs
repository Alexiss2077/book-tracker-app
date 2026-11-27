using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("consentimiento_privacidad")]
[Index("IdUsuario", Name = "idx_consentimiento_privacidad_id_usuario")]
[Index("IdVersionAvisoPrivacidad", Name = "idx_consentimiento_privacidad_id_version_aviso_privacidad")]
public partial class ConsentimientoPrivacidad
{
    [Key]
    [Column("id_consentimiento_privacidad")]
    public long IdConsentimientoPrivacidad { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_version_aviso_privacidad")]
    public long IdVersionAvisoPrivacidad { get; set; }

    [Column("fecha_aceptacion")]
    public DateTime FechaAceptacion { get; set; }

    [Column("ip_aceptacion")]
    [StringLength(50)]
    public string IpAceptacion { get; set; } = null!;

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
    [InverseProperty("ConsentimientoPrivacidadIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [ForeignKey("IdVersionAvisoPrivacidad")]
    [InverseProperty("ConsentimientoPrivacidad")]
    public virtual VersionAvisoPrivacidad IdVersionAvisoPrivacidadNavigation { get; set; } = null!;
}
