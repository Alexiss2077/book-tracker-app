using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("pausa_sesion_lectura")]
[Index("IdSesionLectura", Name = "idx_pausa_sesion_lectura_id_sesion_lectura")]
public partial class PausaSesionLectura
{
    [Key]
    [Column("id_pausa_sesion_lectura")]
    public long IdPausaSesionLectura { get; set; }

    [Column("id_sesion_lectura")]
    public long IdSesionLectura { get; set; }

    [Column("hora_inicio_pausa")]
    public DateTime HoraInicioPausa { get; set; }

    [Column("hora_fin_pausa")]
    public DateTime? HoraFinPausa { get; set; }

    [Column("segundos_pausa")]
    public int? SegundosPausa { get; set; }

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

    [ForeignKey("IdSesionLectura")]
    [InverseProperty("PausaSesionLectura")]
    public virtual SesionLectura IdSesionLecturaNavigation { get; set; } = null!;
}
