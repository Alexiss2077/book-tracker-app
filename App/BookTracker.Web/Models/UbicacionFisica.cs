using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("ubicacion_fisica")]
[Index("IdUsuario", Name = "idx_ubicacion_fisica_id_usuario")]
[Index("IdUsuario", "NombreUbicacion", Name = "uq_ubicacion_fisica_comp", IsUnique = true)]
public partial class UbicacionFisica
{
    [Key]
    [Column("id_ubicacion_fisica")]
    public long IdUbicacionFisica { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_ubicacion")]
    [StringLength(255)]
    public string NombreUbicacion { get; set; } = null!;

    [Column("referencia_espacio")]
    [StringLength(255)]
    public string? ReferenciaEspacio { get; set; }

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

    [InverseProperty("IdUbicacionFisicaNavigation")]
    public virtual ICollection<CopiaFisica> CopiaFisica { get; set; } = new List<CopiaFisica>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("UbicacionFisicaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
