using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("copia_fisica")]
[Index("IdEjemplarUsuario", Name = "idx_copia_fisica_id_ejemplar_usuario")]
[Index("IdUbicacionFisica", Name = "idx_copia_fisica_id_ubicacion_fisica")]
[Index("IdEjemplarUsuario", Name = "uq_copia_fisica_id_ejemplar_usuario", IsUnique = true)]
public partial class CopiaFisica
{
    [Key]
    [Column("id_copia_fisica")]
    public long IdCopiaFisica { get; set; }

    [Column("id_ejemplar_usuario")]
    public long IdEjemplarUsuario { get; set; }

    [Column("id_ubicacion_fisica")]
    public long? IdUbicacionFisica { get; set; }

    [Column("estado_conservacion")]
    [StringLength(50)]
    public string EstadoConservacion { get; set; } = null!;

    [Column("esta_firmado")]
    public bool EstaFirmado { get; set; }

    [Column("codigo_inventario")]
    [StringLength(50)]
    public string? CodigoInventario { get; set; }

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
    [InverseProperty("CopiaFisica")]
    public virtual EjemplarUsuario IdEjemplarUsuarioNavigation { get; set; } = null!;

    [ForeignKey("IdUbicacionFisica")]
    [InverseProperty("CopiaFisica")]
    public virtual UbicacionFisica? IdUbicacionFisicaNavigation { get; set; }
}
