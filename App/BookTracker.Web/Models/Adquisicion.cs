using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("adquisicion")]
[Index("IdEjemplarUsuario", Name = "idx_adquisicion_id_ejemplar_usuario")]
[Index("IdFuenteAdquisicion", Name = "idx_adquisicion_id_fuente_adquisicion")]
public partial class Adquisicion
{
    [Key]
    [Column("id_adquisicion")]
    public long IdAdquisicion { get; set; }

    [Column("id_ejemplar_usuario")]
    public long IdEjemplarUsuario { get; set; }

    [Column("id_fuente_adquisicion")]
    public long IdFuenteAdquisicion { get; set; }

    [Column("tipo_adquisicion")]
    [StringLength(50)]
    public string TipoAdquisicion { get; set; } = null!;

    [Column("fecha_adquisicion")]
    public DateOnly FechaAdquisicion { get; set; }

    [Column("precio_pagado")]
    [Precision(10, 2)]
    public decimal? PrecioPagado { get; set; }

    [Column("moneda")]
    [StringLength(3)]
    public string Moneda { get; set; } = null!;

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

    [ForeignKey("IdEjemplarUsuario")]
    [InverseProperty("Adquisicion")]
    public virtual EjemplarUsuario IdEjemplarUsuarioNavigation { get; set; } = null!;

    [ForeignKey("IdFuenteAdquisicion")]
    [InverseProperty("Adquisicion")]
    public virtual FuenteAdquisicion IdFuenteAdquisicionNavigation { get; set; } = null!;
}
