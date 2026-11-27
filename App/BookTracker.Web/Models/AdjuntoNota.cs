using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("adjunto_nota")]
[Index("IdNota", Name = "idx_adjunto_nota_id_nota")]
public partial class AdjuntoNota
{
    [Key]
    [Column("id_adjunto_nota")]
    public long IdAdjuntoNota { get; set; }

    [Column("id_nota")]
    public long IdNota { get; set; }

    [Column("nombre_archivo")]
    [StringLength(255)]
    public string NombreArchivo { get; set; } = null!;

    [Column("tipo_mime")]
    [StringLength(50)]
    public string TipoMime { get; set; } = null!;

    [Column("ruta_archivo")]
    [StringLength(500)]
    public string RutaArchivo { get; set; } = null!;

    [Column("tamano_bytes")]
    public long TamanoBytes { get; set; }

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

    [ForeignKey("IdNota")]
    [InverseProperty("AdjuntoNota")]
    public virtual Nota IdNotaNavigation { get; set; } = null!;
}
