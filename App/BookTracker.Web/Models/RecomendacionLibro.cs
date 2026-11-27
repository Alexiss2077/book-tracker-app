using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("recomendacion_libro")]
[Index("IdLibro", Name = "idx_recomendacion_libro_id_libro")]
[Index("IdUsuarioEmisor", Name = "idx_recomendacion_libro_id_usuario_emisor")]
[Index("IdUsuarioReceptor", Name = "idx_recomendacion_libro_id_usuario_receptor")]
public partial class RecomendacionLibro
{
    [Key]
    [Column("id_recomendacion_libro")]
    public long IdRecomendacionLibro { get; set; }

    [Column("id_usuario_emisor")]
    public long IdUsuarioEmisor { get; set; }

    [Column("id_usuario_receptor")]
    public long IdUsuarioReceptor { get; set; }

    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("mensaje_recomendacion")]
    [StringLength(255)]
    public string? MensajeRecomendacion { get; set; }

    [Column("vista")]
    public bool Vista { get; set; }

    [Column("fecha_recomendacion")]
    public DateTime FechaRecomendacion { get; set; }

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

    [ForeignKey("IdLibro")]
    [InverseProperty("RecomendacionLibro")]
    public virtual Libro IdLibroNavigation { get; set; } = null!;

    [ForeignKey("IdUsuarioEmisor")]
    [InverseProperty("RecomendacionLibroIdUsuarioEmisorNavigation")]
    public virtual Usuario IdUsuarioEmisorNavigation { get; set; } = null!;

    [ForeignKey("IdUsuarioReceptor")]
    [InverseProperty("RecomendacionLibroIdUsuarioReceptorNavigation")]
    public virtual Usuario IdUsuarioReceptorNavigation { get; set; } = null!;
}
