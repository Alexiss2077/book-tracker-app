using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("detalle_importacion")]
[Index("IdEjemplarUsuario", Name = "idx_detalle_importacion_id_ejemplar_usuario")]
[Index("IdImportacionBiblioteca", Name = "idx_detalle_importacion_id_importacion_biblioteca")]
[Index("IdImportacionBiblioteca", "NumeroFila", Name = "uq_detalle_importacion_comp", IsUnique = true)]
public partial class DetalleImportacion
{
    [Key]
    [Column("id_detalle_importacion")]
    public long IdDetalleImportacion { get; set; }

    [Column("id_importacion_biblioteca")]
    public long IdImportacionBiblioteca { get; set; }

    [Column("id_ejemplar_usuario")]
    public long? IdEjemplarUsuario { get; set; }

    [Column("numero_fila")]
    public int NumeroFila { get; set; }

    [Column("resultado_fila")]
    [StringLength(30)]
    public string ResultadoFila { get; set; } = null!;

    [Column("mensaje_error")]
    [StringLength(255)]
    public string? MensajeError { get; set; }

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
    [InverseProperty("DetalleImportacion")]
    public virtual EjemplarUsuario? IdEjemplarUsuarioNavigation { get; set; }

    [ForeignKey("IdImportacionBiblioteca")]
    [InverseProperty("DetalleImportacion")]
    public virtual ImportacionBiblioteca IdImportacionBibliotecaNavigation { get; set; } = null!;
}
