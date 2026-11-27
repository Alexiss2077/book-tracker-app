using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("mensaje_club")]
[Index("IdClubLectura", Name = "idx_mensaje_club_id_club_lectura")]
[Index("IdUsuario", Name = "idx_mensaje_club_id_usuario")]
public partial class MensajeClub
{
    [Key]
    [Column("id_mensaje_club")]
    public long IdMensajeClub { get; set; }

    [Column("id_club_lectura")]
    public long IdClubLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("contenido_mensaje")]
    public string ContenidoMensaje { get; set; } = null!;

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

    [ForeignKey("IdClubLectura")]
    [InverseProperty("MensajeClub")]
    public virtual ClubLectura IdClubLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("MensajeClubIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
