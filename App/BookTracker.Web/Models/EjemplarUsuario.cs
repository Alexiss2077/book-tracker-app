using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("ejemplar_usuario")]
[Index("IdEdicion", Name = "idx_ejemplar_usuario_id_edicion")]
[Index("IdEstadoLectura", Name = "idx_ejemplar_usuario_id_estado_lectura")]
[Index("IdUsuario", Name = "idx_ejemplar_usuario_id_usuario")]
public partial class EjemplarUsuario
{
    [Key]
    [Column("id_ejemplar_usuario")]
    public long IdEjemplarUsuario { get; set; }

    [Column("id_usuario")]
    public long IdUsuario { get; set; }

    [Column("id_edicion")]
    public long IdEdicion { get; set; }

    [Column("id_estado_lectura")]
    public long IdEstadoLectura { get; set; }

    [Column("es_favorito")]
    public bool EsFavorito { get; set; }

    [Column("fecha_alta_biblioteca")]
    public DateOnly FechaAltaBiblioteca { get; set; }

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

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual ICollection<Adquisicion> Adquisicion { get; set; } = new List<Adquisicion>();

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual ArchivoDigital? ArchivoDigital { get; set; }

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual ICollection<CicloLectura> CicloLectura { get; set; } = new List<CicloLectura>();

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual ICollection<ColeccionEjemplar> ColeccionEjemplar { get; set; } = new List<ColeccionEjemplar>();

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual CopiaFisica? CopiaFisica { get; set; }

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual ICollection<DetalleImportacion> DetalleImportacion { get; set; } = new List<DetalleImportacion>();

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual ICollection<EstanteEjemplar> EstanteEjemplar { get; set; } = new List<EstanteEjemplar>();

    [InverseProperty("IdEjemplarUsuarioNavigation")]
    public virtual ICollection<EtiquetaEjemplar> EtiquetaEjemplar { get; set; } = new List<EtiquetaEjemplar>();

    [ForeignKey("IdEdicion")]
    [InverseProperty("EjemplarUsuario")]
    public virtual Edicion IdEdicionNavigation { get; set; } = null!;

    [ForeignKey("IdEstadoLectura")]
    [InverseProperty("EjemplarUsuario")]
    public virtual EstadoLectura IdEstadoLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdUsuario")]
    [InverseProperty("EjemplarUsuarioIdUsuarioNavigation")]
    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
