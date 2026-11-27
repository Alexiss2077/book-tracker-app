using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("preferencia_usuario")]
[Index("IdIdioma", Name = "idx_preferencia_usuario_id_idioma")]
[Index("IdUsuario", Name = "idx_preferencia_usuario_id_usuario")]
[Index("IdUsuario", Name = "uq_preferencia_usuario_id_usuario", IsUnique = true)]
public partial class PreferenciaUsuario
{
    [Key]
    [Column("id_preferencia_usuario")]
    public long IdPreferenciaUsuario { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_idioma")]
    public long IdIdioma { get; set; }

    [Column("zona_horaria")]
    [StringLength(50)]
    public string ZonaHoraria { get; set; } = null!;

    [Column("tema_visual")]
    [StringLength(50)]
    public string TemaVisual { get; set; } = null!;

    [Column("visibilidad_perfil")]
    [StringLength(30)]
    public string VisibilidadPerfil { get; set; } = null!;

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

    [ForeignKey("IdIdioma")]
    [InverseProperty("PreferenciaUsuario")]
    public virtual Idioma IdIdiomaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("PreferenciaUsuarioIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
