using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("estadistica_mensual")]
[Index("IdNivelLector", Name = "idx_estadistica_mensual_id_nivel_lector")]
[Index("IdUsuario", Name = "idx_estadistica_mensual_id_usuario")]
[Index("IdUsuario", "Anio", "Mes", Name = "uq_estadistica_mensual_comp", IsUnique = true)]
public partial class EstadisticaMensual
{
    [Key]
    [Column("id_estadistica_mensual")]
    public long IdEstadisticaMensual { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_nivel_lector")]
    public long IdNivelLector { get; set; }

    [Column("anio")]
    public int Anio { get; set; }

    [Column("mes")]
    public int Mes { get; set; }

    [Column("total_minutos")]
    public int TotalMinutos { get; set; }

    [Column("total_paginas")]
    public int TotalPaginas { get; set; }

    [Column("libros_terminados")]
    public int LibrosTerminados { get; set; }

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

    [ForeignKey("IdNivelLector")]
    [InverseProperty("EstadisticaMensual")]
    public virtual NivelLector IdNivelLectorNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("EstadisticaMensualIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
