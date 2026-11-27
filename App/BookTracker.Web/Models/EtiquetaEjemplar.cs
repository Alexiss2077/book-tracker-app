using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("etiqueta_ejemplar")]
[Index("IdEjemplarUsuario", Name = "idx_etiqueta_ejemplar_id_ejemplar_usuario")]
[Index("IdEtiqueta", Name = "idx_etiqueta_ejemplar_id_etiqueta")]
[Index("IdEtiqueta", "IdEjemplarUsuario", Name = "uq_etiqueta_ejemplar_comp", IsUnique = true)]
public partial class EtiquetaEjemplar
{
    [Key]
    [Column("id_etiqueta_ejemplar")]
    public long IdEtiquetaEjemplar { get; set; }

    [Column("id_etiqueta")]
    public long IdEtiqueta { get; set; }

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

    [ForeignKey("IdEjemplarUsuario")]
    [InverseProperty("EtiquetaEjemplar")]
    public virtual EjemplarUsuario IdEjemplarUsuarioNavigation { get; set; } = null!;

    [ForeignKey("IdEtiqueta")]
    [InverseProperty("EtiquetaEjemplar")]
    public virtual Etiqueta IdEtiquetaNavigation { get; set; } = null!;
}
