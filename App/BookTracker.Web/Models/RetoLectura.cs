using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("reto_lectura")]
[Index("IdUsuario", Name = "idx_reto_lectura_id_usuario")]
public partial class RetoLectura
{
    [Key]
    [Column("id_reto_lectura")]
    public long IdRetoLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_reto")]
    [StringLength(255)]
    public string NombreReto { get; set; } = null!;

    [Column("meta_libros")]
    public int MetaLibros { get; set; }

    [Column("fecha_inicio")]
    public DateOnly FechaInicio { get; set; }

    [Column("fecha_fin")]
    public DateOnly FechaFin { get; set; }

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
    [InverseProperty("RetoLecturaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdRetoLecturaNavigation")]
    public virtual ICollection<ParticipanteReto> ParticipanteReto { get; set; } = new List<ParticipanteReto>();
}
