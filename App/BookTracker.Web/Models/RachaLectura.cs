using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("racha_lectura")]
[Index("IdHabitoLectura", Name = "idx_racha_lectura_id_habito_lectura")]
public partial class RachaLectura
{
    [Key]
    [Column("id_racha_lectura")]
    public long IdRachaLectura { get; set; }

    [Column("id_habito_lectura")]
    public long IdHabitoLectura { get; set; }

    [Column("fecha_inicio_racha")]
    public DateOnly FechaInicioRacha { get; set; }

    [Column("fecha_fin_racha")]
    public DateOnly? FechaFinRacha { get; set; }

    [Column("dias_consecutivos")]
    public int DiasConsecutivos { get; set; }

    [Column("es_racha_actual")]
    public bool EsRachaActual { get; set; }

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

    [ForeignKey("IdHabitoLectura")]
    [InverseProperty("RachaLectura")]
    public virtual HabitoLectura IdHabitoLecturaNavigation { get; set; } = null!;
}
