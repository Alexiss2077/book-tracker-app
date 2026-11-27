using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("estadistica_diaria")]
[Index("FechaEstadistica", Name = "idx_estadistica_diaria_fecha_estadistica")]
[Index("IdUsuario", Name = "idx_estadistica_diaria_id_usuario")]
[Index("IdUsuario", "FechaEstadistica", Name = "uq_estadistica_diaria_comp", IsUnique = true)]
public partial class EstadisticaDiaria
{
    [Key]
    [Column("id_estadistica_diaria")]
    public long IdEstadisticaDiaria { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("fecha_estadistica")]
    public DateOnly FechaEstadistica { get; set; }

    [Column("minutos_leidos")]
    public int MinutosLeidos { get; set; }

    [Column("paginas_leidas")]
    public int PaginasLeidas { get; set; }

    [Column("sesiones_completadas")]
    public int SesionesCompletadas { get; set; }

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
    [InverseProperty("EstadisticaDiariaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
