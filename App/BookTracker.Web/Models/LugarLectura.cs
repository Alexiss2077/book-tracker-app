using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("lugar_lectura")]
[Index("IdUsuario", Name = "idx_lugar_lectura_id_usuario")]
[Index("IdUsuario", "NombreLugar", Name = "uq_lugar_lectura_comp", IsUnique = true)]
public partial class LugarLectura
{
    [Key]
    [Column("id_lugar_lectura")]
    public long IdLugarLectura { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("nombre_lugar")]
    [StringLength(255)]
    public string NombreLugar { get; set; } = null!;

    [Column("tipo_ambiente")]
    [StringLength(50)]
    public string TipoAmbiente { get; set; } = null!;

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

    [ForeignKey("IdUsuario")]
    [InverseProperty("LugarLecturaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;

    [InverseProperty("IdLugarLecturaNavigation")]
    public virtual ICollection<SesionLectura> SesionLectura { get; set; } = new List<SesionLectura>();
}
