using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("meta_lectura")]
[Index("IdTipoMeta", Name = "idx_meta_lectura_id_tipo_meta")]
[Index("IdUsuario", Name = "idx_meta_lectura_id_usuario")]
public partial class MetaLectura
{
    [Key]
    [Column("id_meta_lectura")]
    public long IdMetaLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_tipo_meta")]
    public long IdTipoMeta { get; set; }

    [Column("titulo_meta")]
    [StringLength(255)]
    public string TituloMeta { get; set; } = null!;

    [Column("valor_objetivo")]
    public int ValorObjetivo { get; set; }

    [Column("fecha_inicio")]
    public DateOnly FechaInicio { get; set; }

    [Column("fecha_fin")]
    public DateOnly FechaFin { get; set; }

    [Column("estado_meta")]
    [StringLength(50)]
    public string EstadoMeta { get; set; } = null!;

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

    [ForeignKey("IdTipoMeta")]
    [InverseProperty("MetaLectura")]
    public virtual TipoMeta IdTipoMetaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("MetaLecturaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdMetaLecturaNavigation")]
    public virtual ICollection<ProgresoMeta> ProgresoMeta { get; set; } = new List<ProgresoMeta>();

    [InverseProperty("IdMetaLecturaNavigation")]
    public virtual ICollection<Recordatorio> Recordatorio { get; set; } = new List<Recordatorio>();
}
