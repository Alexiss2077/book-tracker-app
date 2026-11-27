using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("asistencia_reunion")]
[Index("IdMiembroClub", Name = "idx_asistencia_reunion_id_miembro_club")]
[Index("IdReunionClub", Name = "idx_asistencia_reunion_id_reunion_club")]
[Index("IdReunionClub", "IdMiembroClub", Name = "uq_asistencia_reunion_comp", IsUnique = true)]
public partial class AsistenciaReunion
{
    [Key]
    [Column("id_asistencia_reunion")]
    public long IdAsistenciaReunion { get; set; }

    [Column("id_reunion_club")]
    public long IdReunionClub { get; set; }

    [Column("id_miembro_club")]
    public long IdMiembroClub { get; set; }

    [Column("estado_asistencia")]
    [StringLength(50)]
    public string EstadoAsistencia { get; set; } = null!;

    [Column("fecha_confirmacion")]
    public DateTime FechaConfirmacion { get; set; }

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

    [ForeignKey("IdMiembroClub")]
    [InverseProperty("AsistenciaReunion")]
    public virtual MiembroClub IdMiembroClubNavigation { get; set; } = null!;

    [ForeignKey("IdReunionClub")]
    [InverseProperty("AsistenciaReunion")]
    public virtual ReunionClub IdReunionClubNavigation { get; set; } = null!;
}
