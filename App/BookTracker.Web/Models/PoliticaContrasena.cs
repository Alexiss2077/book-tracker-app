using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("politica_contrasena")]
[Index("IdRol", Name = "idx_politica_contrasena_id_rol")]
[Index("IdRol", Name = "uq_politica_contrasena_id_rol", IsUnique = true)]
public partial class PoliticaContrasena
{
    [Key]
    [Column("id_politica_contrasena")]
    public long IdPoliticaContrasena { get; set; }

    [Column("id_rol")]
    public long IdRol { get; set; }

    [Column("longitud_minima")]
    public int LongitudMinima { get; set; }

    [Column("requiere_mayuscula")]
    public bool RequiereMayuscula { get; set; }

    [Column("requiere_numero")]
    public bool RequiereNumero { get; set; }

    [Column("requiere_simbolo")]
    public bool RequiereSimbolo { get; set; }

    [Column("dias_vigencia")]
    public int DiasVigencia { get; set; }

    [Column("max_intentos_fallidos")]
    public int MaxIntentosFallidos { get; set; }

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

    [ForeignKey("IdRol")]
    [InverseProperty("PoliticaContrasena")]
    public virtual Rol IdRolNavigation { get; set; } = null!;
}
