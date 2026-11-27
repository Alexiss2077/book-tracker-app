using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("coleccion")]
[Index("IdUsuario", Name = "idx_coleccion_id_usuario")]
[Index("IdUsuario", "NombreColeccion", Name = "uq_coleccion_comp", IsUnique = true)]
public partial class Coleccion
{
    [Key]
    [Column("id_coleccion")]
    public long IdColeccion { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_coleccion")]
    [StringLength(255)]
    public string NombreColeccion { get; set; } = null!;

    [Column("es_publica")]
    public bool EsPublica { get; set; }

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

    [InverseProperty("IdColeccionNavigation")]
    public virtual ICollection<ColeccionEjemplar> ColeccionEjemplar { get; set; } = new List<ColeccionEjemplar>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("ColeccionIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
