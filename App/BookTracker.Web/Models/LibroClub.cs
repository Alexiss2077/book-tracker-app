using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("libro_club")]
[Index("IdClubLectura", Name = "idx_libro_club_id_club_lectura")]
[Index("IdLibro", Name = "idx_libro_club_id_libro")]
public partial class LibroClub
{
    [Key]
    [Column("id_libro_club")]
    public long IdLibroClub { get; set; }

    [Column("id_club_lectura")]
    public long IdClubLectura { get; set; }

    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("fecha_inicio_lectura")]
    public DateOnly FechaInicioLectura { get; set; }

    [Column("fecha_fin_lectura")]
    public DateOnly? FechaFinLectura { get; set; }

    [Column("estado_lectura_club")]
    [StringLength(50)]
    public string EstadoLecturaClub { get; set; } = null!;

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
    [InverseProperty("LibroClub")]
    public virtual ClubLectura IdClubLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdLibro")]
    [InverseProperty("LibroClub")]
    public virtual Libro IdLibroNavigation { get; set; } = null!;

    [InverseProperty("IdLibroClubNavigation")]
    public virtual ICollection<ReunionClub> ReunionClub { get; set; } = new List<ReunionClub>();
}
