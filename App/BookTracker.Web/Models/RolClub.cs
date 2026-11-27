using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("rol_club")]
[Index("CodigoRolClub", Name = "uq_rol_club_codigo_rol_club", IsUnique = true)]
public partial class RolClub
{
    [Key]
    [Column("id_rol_club")]
    public long IdRolClub { get; set; }

    [Column("codigo_rol_club")]
    [StringLength(50)]
    public string CodigoRolClub { get; set; } = null!;

    [Column("nombre_rol_club")]
    [StringLength(255)]
    public string NombreRolClub { get; set; } = null!;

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

    [InverseProperty("IdRolClubNavigation")]
    public virtual ICollection<MiembroClub> MiembroClub { get; set; } = new List<MiembroClub>();
}
