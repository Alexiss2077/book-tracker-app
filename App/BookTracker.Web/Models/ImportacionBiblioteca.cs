using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("importacion_biblioteca")]
[Index("IdUsuario", Name = "idx_importacion_biblioteca_id_usuario")]
public partial class ImportacionBiblioteca
{
    [Key]
    [Column("id_importacion_biblioteca")]
    public long IdImportacionBiblioteca { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("origen_plataforma")]
    [StringLength(80)]
    public string OrigenPlataforma { get; set; } = null!;

    [Column("nombre_archivo")]
    [StringLength(255)]
    public string NombreArchivo { get; set; } = null!;

    [Column("total_filas")]
    public int TotalFilas { get; set; }

    [Column("filas_exitosas")]
    public int FilasExitosas { get; set; }

    [Column("estado_importacion")]
    [StringLength(50)]
    public string EstadoImportacion { get; set; } = null!;

    [Column("fecha_importacion")]
    public DateTime FechaImportacion { get; set; }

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

    [InverseProperty("IdImportacionBibliotecaNavigation")]
    public virtual ICollection<DetalleImportacion> DetalleImportacion { get; set; } = new List<DetalleImportacion>();

    [ForeignKey("IdUsuario")]
    [InverseProperty("ImportacionBibliotecaIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
