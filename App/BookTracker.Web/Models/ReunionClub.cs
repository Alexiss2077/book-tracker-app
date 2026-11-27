using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("reunion_club")]
[Index("IdClubLectura", Name = "idx_reunion_club_id_club_lectura")]
[Index("IdLibroClub", Name = "idx_reunion_club_id_libro_club")]
public partial class ReunionClub
{
    [Key]
    [Column("id_reunion_club")]
    public long IdReunionClub { get; set; }

    [Column("id_club_lectura")]
    public long IdClubLectura { get; set; }

    [Column("id_libro_club")]
    public long? IdLibroClub { get; set; }

    [Column("titulo_reunion")]
    [StringLength(255)]
    public string TituloReunion { get; set; } = null!;

    [Column("fecha_reunion")]
    public DateTime FechaReunion { get; set; }

    [Column("modalidad")]
    [StringLength(30)]
    public string Modalidad { get; set; } = null!;

    [Column("enlace_o_lugar")]
    [StringLength(500)]
    public string? EnlaceOLugar { get; set; }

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

    [InverseProperty("IdReunionClubNavigation")]
    public virtual ICollection<AsistenciaReunion> AsistenciaReunion { get; set; } = new List<AsistenciaReunion>();

    [ForeignKey("IdClubLectura")]
    [InverseProperty("ReunionClub")]
    public virtual ClubLectura IdClubLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdLibroClub")]
    [InverseProperty("ReunionClub")]
    public virtual LibroClub? IdLibroClubNavigation { get; set; }
}
