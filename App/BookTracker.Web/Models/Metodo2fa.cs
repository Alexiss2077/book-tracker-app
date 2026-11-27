using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("metodo_2fa")]
[Index("IdUsuario", Name = "idx_metodo_2fa_id_usuario")]
public partial class Metodo2fa
{
    [Key]
    [Column("id_metodo_2fa")]
    public long IdMetodo2fa { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("tipo_metodo")]
    [StringLength(30)]
    public string TipoMetodo { get; set; } = null!;

    [Column("secreto_cifrado")]
    [StringLength(255)]
    public string SecretoCifrado { get; set; } = null!;

    [Column("confirmado")]
    public bool Confirmado { get; set; }

    [Column("fecha_activacion")]
    public DateTime? FechaActivacion { get; set; }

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

    [InverseProperty("IdMetodo2faNavigation")]
    public virtual ICollection<CodigoRespaldo2fa> CodigoRespaldo2fa { get; set; } = new List<CodigoRespaldo2fa>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("Metodo2faIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
