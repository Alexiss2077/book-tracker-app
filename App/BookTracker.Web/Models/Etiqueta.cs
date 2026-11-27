using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("etiqueta")]
[Index("IdUsuario", Name = "idx_etiqueta_id_usuario")]
[Index("IdUsuario", "NombreEtiqueta", Name = "uq_etiqueta_comp", IsUnique = true)]
public partial class Etiqueta
{
    [Key]
    [Column("id_etiqueta")]
    public long IdEtiqueta { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_etiqueta")]
    [StringLength(255)]
    public string NombreEtiqueta { get; set; } = null!;

    [Column("color_hex")]
    [StringLength(7)]
    public string ColorHex { get; set; } = null!;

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

    [InverseProperty("IdEtiquetaNavigation")]
    public virtual ICollection<EtiquetaEjemplar> EtiquetaEjemplar { get; set; } = new List<EtiquetaEjemplar>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("EtiquetaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdEtiquetaNavigation")]
    public virtual ICollection<NotaEtiqueta> NotaEtiqueta { get; set; } = new List<NotaEtiqueta>();
}
