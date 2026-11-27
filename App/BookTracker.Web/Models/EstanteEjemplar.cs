using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("estante_ejemplar")]
[Index("IdEjemplarUsuario", Name = "idx_estante_ejemplar_id_ejemplar_usuario")]
[Index("IdEstante", Name = "idx_estante_ejemplar_id_estante")]
[Index("IdEstante", "IdEjemplarUsuario", Name = "uq_estante_ejemplar_comp", IsUnique = true)]
public partial class EstanteEjemplar
{
    [Key]
    [Column("id_estante_ejemplar")]
    public long IdEstanteEjemplar { get; set; }

    [Column("id_estante")]
    public long IdEstante { get; set; }

    [Column("id_ejemplar_usuario")]
    public long IdEjemplarUsuario { get; set; }

    [Column("orden_estante")]
    public int OrdenEstante { get; set; }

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
    [InverseProperty("EstanteEjemplar")]
    public virtual EjemplarUsuario IdEjemplarUsuarioNavigation { get; set; } = null!;

    [ForeignKey("IdEstante")]
    [InverseProperty("EstanteEjemplar")]
    public virtual Estante IdEstanteNavigation { get; set; } = null!;
}
