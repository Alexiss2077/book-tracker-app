using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("fuente_adquisicion")]
[Index("NombreFuente", Name = "uq_fuente_adquisicion_nombre_fuente", IsUnique = true)]
public partial class FuenteAdquisicion
{
    [Key]
    [Column("id_fuente_adquisicion")]
    public long IdFuenteAdquisicion { get; set; }

    [Column("nombre_fuente")]
    [StringLength(255)]
    public string NombreFuente { get; set; } = null!;

    [Column("tipo_fuente")]
    [StringLength(50)]
    public string TipoFuente { get; set; } = null!;

    [Column("url_sitio")]
    [StringLength(500)]
    public string? UrlSitio { get; set; }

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

    [InverseProperty("IdFuenteAdquisicionNavigation")]
    public virtual ICollection<Adquisicion> Adquisicion { get; set; } = new List<Adquisicion>();

    [InverseProperty("IdFuenteAdquisicionNavigation")]
    public virtual ICollection<SuscripcionLectura> SuscripcionLectura { get; set; } = new List<SuscripcionLectura>();
}
