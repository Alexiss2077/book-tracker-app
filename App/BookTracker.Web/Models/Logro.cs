using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("logro")]
[Index("CodigoLogro", Name = "uq_logro_codigo_logro", IsUnique = true)]
public partial class Logro
{
    [Key]
    [Column("id_logro")]
    public long IdLogro { get; set; }

    [Column("codigo_logro")]
    [StringLength(50)]
    public string CodigoLogro { get; set; } = null!;

    [Column("nombre_logro")]
    [StringLength(255)]
    public string NombreLogro { get; set; } = null!;

    [Column("criterio_obtencion")]
    [StringLength(255)]
    public string CriterioObtencion { get; set; } = null!;

    [Column("puntos_recompensa")]
    public int PuntosRecompensa { get; set; }

    [Column("icono_url")]
    [StringLength(100)]
    public string? IconoUrl { get; set; }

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

    [InverseProperty("IdLogroNavigation")]
    public virtual ICollection<LogroUsuario> LogroUsuario { get; set; } = new List<LogroUsuario>();

    [InverseProperty("IdLogroNavigation")]
    public virtual ICollection<MovimientoPuntos> MovimientoPuntos { get; set; } = new List<MovimientoPuntos>();
}
