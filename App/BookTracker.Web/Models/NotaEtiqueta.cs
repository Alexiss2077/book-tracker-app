using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("nota_etiqueta")]
[Index("IdEtiqueta", Name = "idx_nota_etiqueta_id_etiqueta")]
[Index("IdNota", Name = "idx_nota_etiqueta_id_nota")]
[Index("IdNota", "IdEtiqueta", Name = "uq_nota_etiqueta_comp", IsUnique = true)]
public partial class NotaEtiqueta
{
    [Key]
    [Column("id_nota_etiqueta")]
    public long IdNotaEtiqueta { get; set; }

    [Column("id_nota")]
    public long IdNota { get; set; }

    [Column("id_etiqueta")]
    public long IdEtiqueta { get; set; }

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

    [ForeignKey("IdEtiqueta")]
    [InverseProperty("NotaEtiqueta")]
    public virtual Etiqueta IdEtiquetaNavigation { get; set; } = null!;

    [ForeignKey("IdNota")]
    [InverseProperty("NotaEtiqueta")]
    public virtual Nota IdNotaNavigation { get; set; } = null!;
}
