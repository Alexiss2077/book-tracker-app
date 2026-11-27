using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("nota")]
[Index("IdCicloLectura", Name = "idx_nota_id_ciclo_lectura")]
[Index("IdTipoNota", Name = "idx_nota_id_tipo_nota")]
public partial class Nota
{
    [Key]
    [Column("id_nota")]
    public long IdNota { get; set; }

    [Column("id_ciclo_lectura")]
    public long IdCicloLectura { get; set; }

    [Column("id_tipo_nota")]
    public long IdTipoNota { get; set; }

    [Column("titulo_nota")]
    [StringLength(255)]
    public string TituloNota { get; set; } = null!;

    [Column("contenido")]
    public string Contenido { get; set; } = null!;

    [Column("numero_pagina")]
    public int? NumeroPagina { get; set; }

    [Column("capitulo")]
    [StringLength(80)]
    public string? Capitulo { get; set; }

    [Column("es_privada")]
    public bool EsPrivada { get; set; }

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

    [InverseProperty("IdNotaNavigation")]
    public virtual ICollection<AdjuntoNota> AdjuntoNota { get; set; } = new List<AdjuntoNota>();

    [ForeignKey("IdCicloLectura")]
    [InverseProperty("Nota")]
    public virtual CicloLectura IdCicloLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdTipoNota")]
    [InverseProperty("Nota")]
    public virtual TipoNota IdTipoNotaNavigation { get; set; } = null!;

    [InverseProperty("IdNotaNavigation")]
    public virtual ICollection<NotaEtiqueta> NotaEtiqueta { get; set; } = new List<NotaEtiqueta>();
}
