using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("archivo_digital")]
[Index("IdEjemplarUsuario", Name = "idx_archivo_digital_id_ejemplar_usuario")]
[Index("IdSuscripcionLectura", Name = "idx_archivo_digital_id_suscripcion_lectura")]
[Index("IdEjemplarUsuario", Name = "uq_archivo_digital_id_ejemplar_usuario", IsUnique = true)]
public partial class ArchivoDigital
{
    [Key]
    [Column("id_archivo_digital")]
    public long IdArchivoDigital { get; set; }

    [Column("id_ejemplar_usuario")]
    public long IdEjemplarUsuario { get; set; }

    [Column("id_suscripcion_lectura")]
    public long? IdSuscripcionLectura { get; set; }

    [Column("formato_archivo")]
    [StringLength(30)]
    public string FormatoArchivo { get; set; } = null!;

    [Column("ruta_almacenamiento")]
    [StringLength(500)]
    public string RutaAlmacenamiento { get; set; } = null!;

    [Column("tamano_bytes")]
    public long TamanoBytes { get; set; }

    [Column("hash_sha256")]
    [StringLength(64)]
    public string HashSha256 { get; set; } = null!;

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
    [InverseProperty("ArchivoDigital")]
    public virtual EjemplarUsuario IdEjemplarUsuarioNavigation { get; set; } = null!;

    [ForeignKey("IdSuscripcionLectura")]
    [InverseProperty("ArchivoDigital")]
    public virtual SuscripcionLectura? IdSuscripcionLecturaNavigation { get; set; }
}
