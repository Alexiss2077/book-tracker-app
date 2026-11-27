using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("participante_reto")]
[Index("IdRetoLectura", Name = "idx_participante_reto_id_reto_lectura")]
[Index("IdUsuario", Name = "idx_participante_reto_id_usuario")]
[Index("IdRetoLectura", "IdUsuario", Name = "uq_participante_reto_comp", IsUnique = true)]
public partial class ParticipanteReto
{
    [Key]
    [Column("id_participante_reto")]
    public long IdParticipanteReto { get; set; }

    [Column("id_reto_lectura")]
    public long IdRetoLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("avance_libros")]
    public int AvanceLibros { get; set; }

    [Column("completado")]
    public bool Completado { get; set; }

    [Column("fecha_inscripcion")]
    public DateTime FechaInscripcion { get; set; }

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

    [ForeignKey("IdRetoLectura")]
    [InverseProperty("ParticipanteReto")]
    public virtual RetoLectura IdRetoLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("ParticipanteRetoIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
