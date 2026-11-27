using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("estado_lectura")]
[Index("CodigoEstado", Name = "uq_estado_lectura_codigo_estado", IsUnique = true)]
public partial class EstadoLectura
{
    [Key]
    [Column("id_estado_lectura")]
    public long IdEstadoLectura { get; set; }

    [Column("codigo_estado")]
    [StringLength(50)]
    public string CodigoEstado { get; set; } = null!;

    [Column("nombre_estado")]
    [StringLength(255)]
    public string NombreEstado { get; set; } = null!;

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

    [InverseProperty("IdEstadoLecturaNavigation")]
    public virtual ICollection<EjemplarUsuario> EjemplarUsuario { get; set; } = new List<EjemplarUsuario>();
}
