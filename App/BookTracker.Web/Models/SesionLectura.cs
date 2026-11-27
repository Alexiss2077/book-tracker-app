using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Models;

[Table("sesion_lectura")]
[Index("FechaInicio", Name = "idx_sesion_lectura_fecha_inicio")]
[Index("IdCicloLectura", Name = "idx_sesion_lectura_id_ciclo_lectura")]
[Index("IdDispositivoUsuario", Name = "idx_sesion_lectura_id_dispositivo_usuario")]
[Index("IdLugarLectura", Name = "idx_sesion_lectura_id_lugar_lectura")]
public partial class SesionLectura
{
    [Key]
    [Column("id_sesion_lectura")]
    public long IdSesionLectura { get; set; }

    [Column("id_ciclo_lectura")]
    public long IdCicloLectura { get; set; }

    [Column("id_lugar_lectura")]
    public long? IdLugarLectura { get; set; }

    [Column("id_dispositivo_usuario")]
    public long? IdDispositivoUsuario { get; set; }

    [Column("fecha_inicio")]
    public DateTime FechaInicio { get; set; }

    [Column("fecha_fin")]
    public DateTime? FechaFin { get; set; }

    [Column("pagina_inicio")]
    public int PaginaInicio { get; set; }

    [Column("pagina_fin")]
    public int PaginaFin { get; set; }

    [Column("minutos_netos")]
    public int MinutosNetos { get; set; }

    [Column("paginas_por_minuto")]
    [Precision(6, 2)]
    public decimal PaginasPorMinuto { get; set; }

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

    [ForeignKey("IdCicloLectura")]
    [InverseProperty("SesionLectura")]
    public virtual CicloLectura IdCicloLecturaNavigation { get; set; } = null!;

    [ForeignKey("IdDispositivoUsuario")]
    [InverseProperty("SesionLectura")]
    public virtual DispositivoUsuario? IdDispositivoUsuarioNavigation { get; set; }

    [ForeignKey("IdLugarLectura")]
    [InverseProperty("SesionLectura")]
    public virtual LugarLectura? IdLugarLecturaNavigation { get; set; }

    [InverseProperty("IdSesionLecturaNavigation")]
    public virtual ICollection<PausaSesionLectura> PausaSesionLectura { get; set; } = new List<PausaSesionLectura>();

    [InverseProperty("IdSesionLecturaNavigation")]
    public virtual ICollection<ProgresoLectura> ProgresoLectura { get; set; } = new List<ProgresoLectura>();

    [InverseProperty("IdSesionLecturaNavigation")]
    public virtual ICollection<RegistroHabito> RegistroHabito { get; set; } = new List<RegistroHabito>();
}
