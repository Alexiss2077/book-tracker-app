using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("codigo_respaldo_2fa")]
[Index("IdMetodo2fa", Name = "idx_codigo_respaldo_2fa_id_metodo_2fa")]
[Index("IdMetodo2fa", "HashCodigo", Name = "uq_codigo_respaldo_2fa_comp", IsUnique = true)]
public partial class CodigoRespaldo2fa
{
    [Key]
    [Column("id_codigo_respaldo_2fa")]
    public long IdCodigoRespaldo2fa { get; set; }

    [Column("id_metodo_2fa")]
    public long IdMetodo2fa { get; set; }

    [Column("hash_codigo")]
    [StringLength(255)]
    public string HashCodigo { get; set; } = null!;

    [Column("usado")]
    public bool Usado { get; set; }

    [Column("fecha_uso")]
    public DateTime? FechaUso { get; set; }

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

    [ForeignKey("IdMetodo2fa")]
    [InverseProperty("CodigoRespaldo2fa")]
    public virtual Metodo2fa IdMetodo2faNavigation { get; set; } = null!;
}
