using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("coleccion_ejemplar")]
[Index("IdColeccion", Name = "idx_coleccion_ejemplar_id_coleccion")]
[Index("IdEjemplarUsuario", Name = "idx_coleccion_ejemplar_id_ejemplar_usuario")]
[Index("IdColeccion", "IdEjemplarUsuario", Name = "uq_coleccion_ejemplar_comp", IsUnique = true)]
public partial class ColeccionEjemplar
{
    [Key]
    [Column("id_coleccion_ejemplar")]
    public long IdColeccionEjemplar { get; set; }

    [Column("id_coleccion")]
    public long IdColeccion { get; set; }

    [Column("id_ejemplar_usuario")]
    public long IdEjemplarUsuario { get; set; }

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

    [ForeignKey("IdColeccion")]
    [InverseProperty("ColeccionEjemplar")]
    public virtual Coleccion IdColeccionNavigation { get; set; } = null!;

    [ForeignKey("IdEjemplarUsuario")]
    [InverseProperty("ColeccionEjemplar")]
    public virtual EjemplarUsuario IdEjemplarUsuarioNavigation { get; set; } = null!;
}
