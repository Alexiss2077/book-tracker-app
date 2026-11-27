using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("cita")]
[Index("IdCicloLectura", Name = "idx_cita_id_ciclo_lectura")]
public partial class Cita
{
    [Key]
    [Column("id_cita")]
    public long IdCita { get; set; }

    [Column("id_ciclo_lectura")]
    public long IdCicloLectura { get; set; }

    [Column("texto_cita")]
    public string TextoCita { get; set; } = null!;

    [Column("numero_pagina")]
    public int? NumeroPagina { get; set; }

    [Column("comentario_personal")]
    [StringLength(255)]
    public string? ComentarioPersonal { get; set; }

    [Column("es_favorita")]
    public bool EsFavorita { get; set; }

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

    [ForeignKey("IdCicloLectura")]
    [InverseProperty("Cita")]
    public virtual CicloLectura IdCicloLecturaNavigation { get; set; } = null!;
}
