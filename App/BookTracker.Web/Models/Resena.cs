using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("resena")]
[Index("IdCicloLectura", Name = "idx_resena_id_ciclo_lectura")]
public partial class Resena
{
    [Key]
    [Column("id_resena")]
    public long IdResena { get; set; }

    [Column("id_ciclo_lectura")]
    public long IdCicloLectura { get; set; }

    [Column("titulo_resena")]
    [StringLength(255)]
    public string TituloResena { get; set; } = null!;

    [Column("contenido_resena")]
    public string ContenidoResena { get; set; } = null!;

    [Column("contiene_spoilers")]
    public bool ContieneSpoilers { get; set; }

    [Column("visibilidad")]
    [StringLength(30)]
    public string Visibilidad { get; set; } = null!;

    [Column("fecha_publicacion")]
    public DateTime FechaPublicacion { get; set; }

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
    [InverseProperty("Resena")]
    public virtual CicloLectura IdCicloLecturaNavigation { get; set; } = null!;

    [InverseProperty("IdResenaNavigation")]
    public virtual ICollection<ResenaComentario> ResenaComentario { get; set; } = new List<ResenaComentario>();

    [InverseProperty("IdResenaNavigation")]
    public virtual ICollection<ResenaReaccion> ResenaReaccion { get; set; } = new List<ResenaReaccion>();
}
