using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("miembro_club")]
[Index("IdClubLectura", Name = "idx_miembro_club_id_club_lectura")]
[Index("IdRolClub", Name = "idx_miembro_club_id_rol_club")]
[Index("IdUsuario", Name = "idx_miembro_club_id_usuario")]
[Index("IdClubLectura", "IdUsuario", Name = "uq_miembro_club_comp", IsUnique = true)]
public partial class MiembroClub
{
    [Key]
    [Column("id_miembro_club")]
    public long IdMiembroClub { get; set; }

    [Column("id_club_lectura")]
    public long IdClubLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_rol_club")]
    public long IdRolClub { get; set; }

    [Column("fecha_ingreso")]
    public DateTime FechaIngreso { get; set; }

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

    [InverseProperty("IdMiembroClubNavigation")]
    public virtual ICollection<AsistenciaReunion> AsistenciaReunion { get; set; } = new List<AsistenciaReunion>();

    [ForeignKey("IdClubLectura")]
    [InverseProperty("MiembroClub")]
    public virtual ClubLectura IdClubLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdRolClub")]
    [InverseProperty("MiembroClub")]
    public virtual RolClub IdRolClubNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("MiembroClubIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
