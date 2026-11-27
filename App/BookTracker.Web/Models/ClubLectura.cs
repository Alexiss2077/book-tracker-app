using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("club_lectura")]
[Index("IdUsuario", Name = "idx_club_lectura_id_usuario")]
[Index("NombreClub", Name = "uq_club_lectura_nombre_club", IsUnique = true)]
public partial class ClubLectura
{
    [Key]
    [Column("id_club_lectura")]
    public long IdClubLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_club")]
    [StringLength(255)]
    public string NombreClub { get; set; } = null!;

    [Column("privacidad")]
    [StringLength(30)]
    public string Privacidad { get; set; } = null!;

    [Column("limite_miembros")]
    public int LimiteMiembros { get; set; }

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
    [InverseProperty("ClubLecturaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdClubLecturaNavigation")]
    public virtual ICollection<LibroClub> LibroClub { get; set; } = new List<LibroClub>();

    [InverseProperty("IdClubLecturaNavigation")]
    public virtual ICollection<MensajeClub> MensajeClub { get; set; } = new List<MensajeClub>();

    [InverseProperty("IdClubLecturaNavigation")]
    public virtual ICollection<MiembroClub> MiembroClub { get; set; } = new List<MiembroClub>();

    [InverseProperty("IdClubLecturaNavigation")]
    public virtual ICollection<ReunionClub> ReunionClub { get; set; } = new List<ReunionClub>();
}
