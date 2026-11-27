using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("wishlist_item")]
[Index("IdLibro", Name = "idx_wishlist_item_id_libro")]
[Index("IdUsuario", Name = "idx_wishlist_item_id_usuario")]
[Index("IdUsuario", "IdLibro", Name = "uq_wishlist_item_comp", IsUnique = true)]
public partial class WishlistItem
{
    [Key]
    [Column("id_wishlist_item")]
    public long IdWishlistItem { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_libro")]
    public long IdLibro { get; set; }

    [Column("prioridad")]
    public int Prioridad { get; set; }

    [Column("nota_deseo")]
    [StringLength(255)]
    public string? NotaDeseo { get; set; }

    [Column("fecha_agregado")]
    public DateOnly FechaAgregado { get; set; }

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

    [ForeignKey("IdLibro")]
    [InverseProperty("WishlistItem")]
    public virtual Libro IdLibroNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("WishlistItemIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
