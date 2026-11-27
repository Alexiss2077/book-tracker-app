using System;
using System.Collections.Generic;
using BookTracker.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace BookTracker.Web.Data;

public partial class BookTrackerContext : DbContext
{
    public BookTrackerContext(DbContextOptions<BookTrackerContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AdjuntoNota> AdjuntoNota { get; set; }

    public virtual DbSet<Adquisicion> Adquisicion { get; set; }

    public virtual DbSet<ArchivoDigital> ArchivoDigital { get; set; }

    public virtual DbSet<AsistenciaReunion> AsistenciaReunion { get; set; }

    public virtual DbSet<AuditoriaDetalleCambio> AuditoriaDetalleCambio { get; set; }

    public virtual DbSet<AuditoriaTransaccion> AuditoriaTransaccion { get; set; }

    public virtual DbSet<Autor> Autor { get; set; }

    public virtual DbSet<BitacoraAcceso> BitacoraAcceso { get; set; }

    public virtual DbSet<BloqueoCuenta> BloqueoCuenta { get; set; }

    public virtual DbSet<Calificacion> Calificacion { get; set; }

    public virtual DbSet<CalificacionCriterio> CalificacionCriterio { get; set; }

    public virtual DbSet<CanalNotificacion> CanalNotificacion { get; set; }

    public virtual DbSet<CicloLectura> CicloLectura { get; set; }

    public virtual DbSet<Cita> Cita { get; set; }

    public virtual DbSet<ClubLectura> ClubLectura { get; set; }

    public virtual DbSet<CodigoRespaldo2fa> CodigoRespaldo2fa { get; set; }

    public virtual DbSet<Coleccion> Coleccion { get; set; }

    public virtual DbSet<ColeccionEjemplar> ColeccionEjemplar { get; set; }

    public virtual DbSet<ConsentimientoPrivacidad> ConsentimientoPrivacidad { get; set; }

    public virtual DbSet<CopiaFisica> CopiaFisica { get; set; }

    public virtual DbSet<CredencialUsuario> CredencialUsuario { get; set; }

    public virtual DbSet<CriterioCalificacion> CriterioCalificacion { get; set; }

    public virtual DbSet<DetalleImportacion> DetalleImportacion { get; set; }

    public virtual DbSet<DispositivoUsuario> DispositivoUsuario { get; set; }

    public virtual DbSet<Edicion> Edicion { get; set; }

    public virtual DbSet<Editorial> Editorial { get; set; }

    public virtual DbSet<EjemplarUsuario> EjemplarUsuario { get; set; }

    public virtual DbSet<EstadisticaDiaria> EstadisticaDiaria { get; set; }

    public virtual DbSet<EstadisticaMensual> EstadisticaMensual { get; set; }

    public virtual DbSet<EstadoLectura> EstadoLectura { get; set; }

    public virtual DbSet<Estante> Estante { get; set; }

    public virtual DbSet<EstanteEjemplar> EstanteEjemplar { get; set; }

    public virtual DbSet<Etiqueta> Etiqueta { get; set; }

    public virtual DbSet<EtiquetaEjemplar> EtiquetaEjemplar { get; set; }

    public virtual DbSet<ExportacionDatos> ExportacionDatos { get; set; }

    public virtual DbSet<FormatoLibro> FormatoLibro { get; set; }

    public virtual DbSet<FuenteAdquisicion> FuenteAdquisicion { get; set; }

    public virtual DbSet<Genero> Genero { get; set; }

    public virtual DbSet<HabitoLectura> HabitoLectura { get; set; }

    public virtual DbSet<HabitoProgramacion> HabitoProgramacion { get; set; }

    public virtual DbSet<HistorialCredencial> HistorialCredencial { get; set; }

    public virtual DbSet<Idioma> Idioma { get; set; }

    public virtual DbSet<ImportacionBiblioteca> ImportacionBiblioteca { get; set; }

    public virtual DbSet<Libro> Libro { get; set; }

    public virtual DbSet<LibroAutor> LibroAutor { get; set; }

    public virtual DbSet<LibroClub> LibroClub { get; set; }

    public virtual DbSet<LibroGenero> LibroGenero { get; set; }

    public virtual DbSet<LibroSerie> LibroSerie { get; set; }

    public virtual DbSet<Logro> Logro { get; set; }

    public virtual DbSet<LogroUsuario> LogroUsuario { get; set; }

    public virtual DbSet<LugarLectura> LugarLectura { get; set; }

    public virtual DbSet<MensajeClub> MensajeClub { get; set; }

    public virtual DbSet<MetaLectura> MetaLectura { get; set; }

    public virtual DbSet<Metodo2fa> Metodo2fa { get; set; }

    public virtual DbSet<MiembroClub> MiembroClub { get; set; }

    public virtual DbSet<MovimientoPuntos> MovimientoPuntos { get; set; }

    public virtual DbSet<NivelLector> NivelLector { get; set; }

    public virtual DbSet<Nota> Nota { get; set; }

    public virtual DbSet<NotaEtiqueta> NotaEtiqueta { get; set; }

    public virtual DbSet<Notificacion> Notificacion { get; set; }

    public virtual DbSet<ParticipanteReto> ParticipanteReto { get; set; }

    public virtual DbSet<PausaSesionLectura> PausaSesionLectura { get; set; }

    public virtual DbSet<PerfilUsuario> PerfilUsuario { get; set; }

    public virtual DbSet<Permiso> Permiso { get; set; }

    public virtual DbSet<PoliticaContrasena> PoliticaContrasena { get; set; }

    public virtual DbSet<PreferenciaNotificacion> PreferenciaNotificacion { get; set; }

    public virtual DbSet<PreferenciaUsuario> PreferenciaUsuario { get; set; }

    public virtual DbSet<ProgresoLectura> ProgresoLectura { get; set; }

    public virtual DbSet<ProgresoMeta> ProgresoMeta { get; set; }

    public virtual DbSet<RachaLectura> RachaLectura { get; set; }

    public virtual DbSet<RecomendacionLibro> RecomendacionLibro { get; set; }

    public virtual DbSet<Recordatorio> Recordatorio { get; set; }

    public virtual DbSet<RegistroHabito> RegistroHabito { get; set; }

    public virtual DbSet<ReporteGenerado> ReporteGenerado { get; set; }

    public virtual DbSet<Resena> Resena { get; set; }

    public virtual DbSet<ResenaComentario> ResenaComentario { get; set; }

    public virtual DbSet<ResenaReaccion> ResenaReaccion { get; set; }

    public virtual DbSet<RetoLectura> RetoLectura { get; set; }

    public virtual DbSet<ReunionClub> ReunionClub { get; set; }

    public virtual DbSet<Rol> Rol { get; set; }

    public virtual DbSet<RolClub> RolClub { get; set; }

    public virtual DbSet<RolPermiso> RolPermiso { get; set; }

    public virtual DbSet<SeguimientoUsuario> SeguimientoUsuario { get; set; }

    public virtual DbSet<SerieLibro> SerieLibro { get; set; }

    public virtual DbSet<SesionLectura> SesionLectura { get; set; }

    public virtual DbSet<SesionUsuario> SesionUsuario { get; set; }

    public virtual DbSet<SincronizacionDispositivo> SincronizacionDispositivo { get; set; }

    public virtual DbSet<SolicitudArco> SolicitudArco { get; set; }

    public virtual DbSet<SuscripcionLectura> SuscripcionLectura { get; set; }

    public virtual DbSet<TipoColaborador> TipoColaborador { get; set; }

    public virtual DbSet<TipoEventoNotificacion> TipoEventoNotificacion { get; set; }

    public virtual DbSet<TipoMeta> TipoMeta { get; set; }

    public virtual DbSet<TipoNota> TipoNota { get; set; }

    public virtual DbSet<TipoSolicitudArco> TipoSolicitudArco { get; set; }

    public virtual DbSet<TokenRecuperacion> TokenRecuperacion { get; set; }

    public virtual DbSet<UbicacionFisica> UbicacionFisica { get; set; }

    public virtual DbSet<Usuario> Usuario { get; set; }

    public virtual DbSet<UsuarioRol> UsuarioRol { get; set; }

    public virtual DbSet<VersionAvisoPrivacidad> VersionAvisoPrivacidad { get; set; }

    public virtual DbSet<WishlistItem> WishlistItem { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {

        modelBuilder.Entity<AdjuntoNota>(entity =>
        {
            entity.HasKey(e => e.IdAdjuntoNota).HasName("pk_adjunto_nota");

            entity.HasOne(d => d.IdNotaNavigation).WithMany(p => p.AdjuntoNota)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_adjunto_nota_id_nota");
        });

        modelBuilder.Entity<Adquisicion>(entity =>
        {
            entity.HasKey(e => e.IdAdquisicion).HasName("pk_adquisicion");

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithMany(p => p.Adquisicion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_adquisicion_id_ejemplar_usuario");

            entity.HasOne(d => d.IdFuenteAdquisicionNavigation).WithMany(p => p.Adquisicion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_adquisicion_id_fuente_adquisicion");
        });

        modelBuilder.Entity<ArchivoDigital>(entity =>
        {
            entity.HasKey(e => e.IdArchivoDigital).HasName("pk_archivo_digital");

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithOne(p => p.ArchivoDigital)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_archivo_digital_id_ejemplar_usuario");

            entity.HasOne(d => d.IdSuscripcionLecturaNavigation).WithMany(p => p.ArchivoDigital).HasConstraintName("fk_archivo_digital_id_suscripcion_lectura");
        });

        modelBuilder.Entity<AsistenciaReunion>(entity =>
        {
            entity.HasKey(e => e.IdAsistenciaReunion).HasName("pk_asistencia_reunion");

            entity.HasOne(d => d.IdMiembroClubNavigation).WithMany(p => p.AsistenciaReunion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_asistencia_reunion_id_miembro_club");

            entity.HasOne(d => d.IdReunionClubNavigation).WithMany(p => p.AsistenciaReunion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_asistencia_reunion_id_reunion_club");
        });

        modelBuilder.Entity<AuditoriaDetalleCambio>(entity =>
        {
            entity.HasKey(e => e.IdAuditoriaDetalleCambio).HasName("pk_auditoria_detalle_cambio");

            entity.HasOne(d => d.IdAuditoriaTransaccionNavigation).WithMany(p => p.AuditoriaDetalleCambio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_auditoria_detalle_cambio_id_auditoria_transaccion");
        });

        modelBuilder.Entity<AuditoriaTransaccion>(entity =>
        {
            entity.HasKey(e => e.IdAuditoriaTransaccion).HasName("pk_auditoria_transaccion");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.AuditoriaTransaccionIdUsuarioNavigation).HasConstraintName("fk_auditoria_transaccion_id_usuario");
        });

        modelBuilder.Entity<Autor>(entity =>
        {
            entity.HasKey(e => e.IdAutor).HasName("pk_autor");
        });

        modelBuilder.Entity<BitacoraAcceso>(entity =>
        {
            entity.HasKey(e => e.IdBitacoraAcceso).HasName("pk_bitacora_acceso");

            entity.HasOne(d => d.IdSesionUsuarioNavigation).WithMany(p => p.BitacoraAcceso).HasConstraintName("fk_bitacora_acceso_id_sesion_usuario");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.BitacoraAccesoIdUsuarioNavigation).HasConstraintName("fk_bitacora_acceso_id_usuario");
        });

        modelBuilder.Entity<BloqueoCuenta>(entity =>
        {
            entity.HasKey(e => e.IdBloqueoCuenta).HasName("pk_bloqueo_cuenta");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.BloqueoCuentaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_bloqueo_cuenta_id_usuario");
        });

        modelBuilder.Entity<Calificacion>(entity =>
        {
            entity.HasKey(e => e.IdCalificacion).HasName("pk_calificacion");

            entity.HasOne(d => d.IdCicloLecturaNavigation).WithOne(p => p.Calificacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_calificacion_id_ciclo_lectura");
        });

        modelBuilder.Entity<CalificacionCriterio>(entity =>
        {
            entity.HasKey(e => e.IdCalificacionCriterio).HasName("pk_calificacion_criterio");

            entity.HasOne(d => d.IdCalificacionNavigation).WithMany(p => p.CalificacionCriterio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_calificacion_criterio_id_calificacion");

            entity.HasOne(d => d.IdCriterioCalificacionNavigation).WithMany(p => p.CalificacionCriterio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_calificacion_criterio_id_criterio_calificacion");
        });

        modelBuilder.Entity<CanalNotificacion>(entity =>
        {
            entity.HasKey(e => e.IdCanalNotificacion).HasName("pk_canal_notificacion");
        });

        modelBuilder.Entity<CicloLectura>(entity =>
        {
            entity.HasKey(e => e.IdCicloLectura).HasName("pk_ciclo_lectura");

            entity.Property(e => e.NumeroLectura).HasDefaultValue(1);

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithMany(p => p.CicloLectura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_ciclo_lectura_id_ejemplar_usuario");
        });

        modelBuilder.Entity<Cita>(entity =>
        {
            entity.HasKey(e => e.IdCita).HasName("pk_cita");

            entity.HasOne(d => d.IdCicloLecturaNavigation).WithMany(p => p.Cita)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_cita_id_ciclo_lectura");
        });

        modelBuilder.Entity<ClubLectura>(entity =>
        {
            entity.HasKey(e => e.IdClubLectura).HasName("pk_club_lectura");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ClubLecturaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_club_lectura_id_usuario");
        });

        modelBuilder.Entity<CodigoRespaldo2fa>(entity =>
        {
            entity.HasKey(e => e.IdCodigoRespaldo2fa).HasName("pk_codigo_respaldo_2fa");

            entity.HasOne(d => d.IdMetodo2faNavigation).WithMany(p => p.CodigoRespaldo2fa)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_codigo_respaldo_2fa_id_metodo_2fa");
        });

        modelBuilder.Entity<Coleccion>(entity =>
        {
            entity.HasKey(e => e.IdColeccion).HasName("pk_coleccion");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ColeccionIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_coleccion_id_usuario");
        });

        modelBuilder.Entity<ColeccionEjemplar>(entity =>
        {
            entity.HasKey(e => e.IdColeccionEjemplar).HasName("pk_coleccion_ejemplar");

            entity.HasOne(d => d.IdColeccionNavigation).WithMany(p => p.ColeccionEjemplar)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_coleccion_ejemplar_id_coleccion");

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithMany(p => p.ColeccionEjemplar)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_coleccion_ejemplar_id_ejemplar_usuario");
        });

        modelBuilder.Entity<ConsentimientoPrivacidad>(entity =>
        {
            entity.HasKey(e => e.IdConsentimientoPrivacidad).HasName("pk_consentimiento_privacidad");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ConsentimientoPrivacidadIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_consentimiento_privacidad_id_usuario");

            entity.HasOne(d => d.IdVersionAvisoPrivacidadNavigation).WithMany(p => p.ConsentimientoPrivacidad)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_consentimiento_privacidad_id_version_aviso_privacidad");
        });

        modelBuilder.Entity<CopiaFisica>(entity =>
        {
            entity.HasKey(e => e.IdCopiaFisica).HasName("pk_copia_fisica");

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithOne(p => p.CopiaFisica)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_copia_fisica_id_ejemplar_usuario");

            entity.HasOne(d => d.IdUbicacionFisicaNavigation).WithMany(p => p.CopiaFisica).HasConstraintName("fk_copia_fisica_id_ubicacion_fisica");
        });

        modelBuilder.Entity<CredencialUsuario>(entity =>
        {
            entity.HasKey(e => e.IdCredencialUsuario).HasName("pk_credencial_usuario");

            entity.Property(e => e.CostoHash).HasDefaultValue(12);

            entity.HasOne(d => d.IdUsuarioNavigation).WithOne(p => p.CredencialUsuarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_credencial_usuario_id_usuario");
        });

        modelBuilder.Entity<CriterioCalificacion>(entity =>
        {
            entity.HasKey(e => e.IdCriterioCalificacion).HasName("pk_criterio_calificacion");
        });

        modelBuilder.Entity<DetalleImportacion>(entity =>
        {
            entity.HasKey(e => e.IdDetalleImportacion).HasName("pk_detalle_importacion");

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithMany(p => p.DetalleImportacion).HasConstraintName("fk_detalle_importacion_id_ejemplar_usuario");

            entity.HasOne(d => d.IdImportacionBibliotecaNavigation).WithMany(p => p.DetalleImportacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_detalle_importacion_id_importacion_biblioteca");
        });

        modelBuilder.Entity<DispositivoUsuario>(entity =>
        {
            entity.HasKey(e => e.IdDispositivoUsuario).HasName("pk_dispositivo_usuario");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.DispositivoUsuarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_dispositivo_usuario_id_usuario");
        });

        modelBuilder.Entity<Edicion>(entity =>
        {
            entity.HasKey(e => e.IdEdicion).HasName("pk_edicion");

            entity.HasOne(d => d.IdEditorialNavigation).WithMany(p => p.Edicion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_edicion_id_editorial");

            entity.HasOne(d => d.IdFormatoLibroNavigation).WithMany(p => p.Edicion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_edicion_id_formato_libro");

            entity.HasOne(d => d.IdIdiomaNavigation).WithMany(p => p.Edicion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_edicion_id_idioma");

            entity.HasOne(d => d.IdLibroNavigation).WithMany(p => p.Edicion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_edicion_id_libro");
        });

        modelBuilder.Entity<Editorial>(entity =>
        {
            entity.HasKey(e => e.IdEditorial).HasName("pk_editorial");
        });

        modelBuilder.Entity<EjemplarUsuario>(entity =>
        {
            entity.HasKey(e => e.IdEjemplarUsuario).HasName("pk_ejemplar_usuario");

            entity.HasOne(d => d.IdEdicionNavigation).WithMany(p => p.EjemplarUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_ejemplar_usuario_id_edicion");

            entity.HasOne(d => d.IdEstadoLecturaNavigation).WithMany(p => p.EjemplarUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_ejemplar_usuario_id_estado_lectura");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.EjemplarUsuarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_ejemplar_usuario_id_usuario");
        });

        modelBuilder.Entity<EstadisticaDiaria>(entity =>
        {
            entity.HasKey(e => e.IdEstadisticaDiaria).HasName("pk_estadistica_diaria");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.EstadisticaDiariaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_estadistica_diaria_id_usuario");
        });

        modelBuilder.Entity<EstadisticaMensual>(entity =>
        {
            entity.HasKey(e => e.IdEstadisticaMensual).HasName("pk_estadistica_mensual");

            entity.HasOne(d => d.IdNivelLectorNavigation).WithMany(p => p.EstadisticaMensual)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_estadistica_mensual_id_nivel_lector");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.EstadisticaMensualIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_estadistica_mensual_id_usuario");
        });

        modelBuilder.Entity<EstadoLectura>(entity =>
        {
            entity.HasKey(e => e.IdEstadoLectura).HasName("pk_estado_lectura");
        });

        modelBuilder.Entity<Estante>(entity =>
        {
            entity.HasKey(e => e.IdEstante).HasName("pk_estante");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.EstanteIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_estante_id_usuario");
        });

        modelBuilder.Entity<EstanteEjemplar>(entity =>
        {
            entity.HasKey(e => e.IdEstanteEjemplar).HasName("pk_estante_ejemplar");

            entity.Property(e => e.OrdenEstante).HasDefaultValue(1);

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithMany(p => p.EstanteEjemplar)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_estante_ejemplar_id_ejemplar_usuario");

            entity.HasOne(d => d.IdEstanteNavigation).WithMany(p => p.EstanteEjemplar)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_estante_ejemplar_id_estante");
        });

        modelBuilder.Entity<Etiqueta>(entity =>
        {
            entity.HasKey(e => e.IdEtiqueta).HasName("pk_etiqueta");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.EtiquetaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_etiqueta_id_usuario");
        });

        modelBuilder.Entity<EtiquetaEjemplar>(entity =>
        {
            entity.HasKey(e => e.IdEtiquetaEjemplar).HasName("pk_etiqueta_ejemplar");

            entity.HasOne(d => d.IdEjemplarUsuarioNavigation).WithMany(p => p.EtiquetaEjemplar)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_etiqueta_ejemplar_id_ejemplar_usuario");

            entity.HasOne(d => d.IdEtiquetaNavigation).WithMany(p => p.EtiquetaEjemplar)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_etiqueta_ejemplar_id_etiqueta");
        });

        modelBuilder.Entity<ExportacionDatos>(entity =>
        {
            entity.HasKey(e => e.IdExportacionDatos).HasName("pk_exportacion_datos");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ExportacionDatosIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_exportacion_datos_id_usuario");
        });

        modelBuilder.Entity<FormatoLibro>(entity =>
        {
            entity.HasKey(e => e.IdFormatoLibro).HasName("pk_formato_libro");
        });

        modelBuilder.Entity<FuenteAdquisicion>(entity =>
        {
            entity.HasKey(e => e.IdFuenteAdquisicion).HasName("pk_fuente_adquisicion");
        });

        modelBuilder.Entity<Genero>(entity =>
        {
            entity.HasKey(e => e.IdGenero).HasName("pk_genero");

            entity.HasOne(d => d.IdGeneroPadreNavigation).WithMany(p => p.InverseIdGeneroPadreNavigation).HasConstraintName("fk_genero_id_genero_padre");
        });

        modelBuilder.Entity<HabitoLectura>(entity =>
        {
            entity.HasKey(e => e.IdHabitoLectura).HasName("pk_habito_lectura");

            entity.Property(e => e.ActivoHabito).HasDefaultValue(true);

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.HabitoLecturaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_habito_lectura_id_usuario");
        });

        modelBuilder.Entity<HabitoProgramacion>(entity =>
        {
            entity.HasKey(e => e.IdHabitoProgramacion).HasName("pk_habito_programacion");

            entity.HasOne(d => d.IdHabitoLecturaNavigation).WithMany(p => p.HabitoProgramacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_habito_programacion_id_habito_lectura");
        });

        modelBuilder.Entity<HistorialCredencial>(entity =>
        {
            entity.HasKey(e => e.IdHistorialCredencial).HasName("pk_historial_credencial");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.HistorialCredencialIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_historial_credencial_id_usuario");
        });

        modelBuilder.Entity<Idioma>(entity =>
        {
            entity.HasKey(e => e.IdIdioma).HasName("pk_idioma");
        });

        modelBuilder.Entity<ImportacionBiblioteca>(entity =>
        {
            entity.HasKey(e => e.IdImportacionBiblioteca).HasName("pk_importacion_biblioteca");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ImportacionBibliotecaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_importacion_biblioteca_id_usuario");
        });

        modelBuilder.Entity<Libro>(entity =>
        {
            entity.HasKey(e => e.IdLibro).HasName("pk_libro");
        });

        modelBuilder.Entity<LibroAutor>(entity =>
        {
            entity.HasKey(e => e.IdLibroAutor).HasName("pk_libro_autor");

            entity.Property(e => e.OrdenCredito).HasDefaultValue(1);

            entity.HasOne(d => d.IdAutorNavigation).WithMany(p => p.LibroAutor)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_autor_id_autor");

            entity.HasOne(d => d.IdLibroNavigation).WithMany(p => p.LibroAutor)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_autor_id_libro");

            entity.HasOne(d => d.IdTipoColaboradorNavigation).WithMany(p => p.LibroAutor)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_autor_id_tipo_colaborador");
        });

        modelBuilder.Entity<LibroClub>(entity =>
        {
            entity.HasKey(e => e.IdLibroClub).HasName("pk_libro_club");

            entity.HasOne(d => d.IdClubLecturaNavigation).WithMany(p => p.LibroClub)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_club_id_club_lectura");

            entity.HasOne(d => d.IdLibroNavigation).WithMany(p => p.LibroClub)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_club_id_libro");
        });

        modelBuilder.Entity<LibroGenero>(entity =>
        {
            entity.HasKey(e => e.IdLibroGenero).HasName("pk_libro_genero");

            entity.HasOne(d => d.IdGeneroNavigation).WithMany(p => p.LibroGenero)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_genero_id_genero");

            entity.HasOne(d => d.IdLibroNavigation).WithMany(p => p.LibroGenero)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_genero_id_libro");
        });

        modelBuilder.Entity<LibroSerie>(entity =>
        {
            entity.HasKey(e => e.IdLibroSerie).HasName("pk_libro_serie");

            entity.HasOne(d => d.IdLibroNavigation).WithMany(p => p.LibroSerie)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_serie_id_libro");

            entity.HasOne(d => d.IdSerieLibroNavigation).WithMany(p => p.LibroSerie)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_libro_serie_id_serie_libro");
        });

        modelBuilder.Entity<Logro>(entity =>
        {
            entity.HasKey(e => e.IdLogro).HasName("pk_logro");
        });

        modelBuilder.Entity<LogroUsuario>(entity =>
        {
            entity.HasKey(e => e.IdLogroUsuario).HasName("pk_logro_usuario");

            entity.HasOne(d => d.IdLogroNavigation).WithMany(p => p.LogroUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_logro_usuario_id_logro");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.LogroUsuarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_logro_usuario_id_usuario");
        });

        modelBuilder.Entity<LugarLectura>(entity =>
        {
            entity.HasKey(e => e.IdLugarLectura).HasName("pk_lugar_lectura");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.LugarLecturaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_lugar_lectura_id_usuario");
        });

        modelBuilder.Entity<MensajeClub>(entity =>
        {
            entity.HasKey(e => e.IdMensajeClub).HasName("pk_mensaje_club");

            entity.HasOne(d => d.IdClubLecturaNavigation).WithMany(p => p.MensajeClub)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_mensaje_club_id_club_lectura");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.MensajeClubIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_mensaje_club_id_usuario");
        });

        modelBuilder.Entity<MetaLectura>(entity =>
        {
            entity.HasKey(e => e.IdMetaLectura).HasName("pk_meta_lectura");

            entity.HasOne(d => d.IdTipoMetaNavigation).WithMany(p => p.MetaLectura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_meta_lectura_id_tipo_meta");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.MetaLecturaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_meta_lectura_id_usuario");
        });

        modelBuilder.Entity<Metodo2fa>(entity =>
        {
            entity.HasKey(e => e.IdMetodo2fa).HasName("pk_metodo_2fa");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.Metodo2faIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_metodo_2fa_id_usuario");
        });

        modelBuilder.Entity<MiembroClub>(entity =>
        {
            entity.HasKey(e => e.IdMiembroClub).HasName("pk_miembro_club");

            entity.HasOne(d => d.IdClubLecturaNavigation).WithMany(p => p.MiembroClub)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_miembro_club_id_club_lectura");

            entity.HasOne(d => d.IdRolClubNavigation).WithMany(p => p.MiembroClub)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_miembro_club_id_rol_club");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.MiembroClubIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_miembro_club_id_usuario");
        });

        modelBuilder.Entity<MovimientoPuntos>(entity =>
        {
            entity.HasKey(e => e.IdMovimientoPuntos).HasName("pk_movimiento_puntos");

            entity.HasOne(d => d.IdLogroNavigation).WithMany(p => p.MovimientoPuntos).HasConstraintName("fk_movimiento_puntos_id_logro");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.MovimientoPuntosIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_movimiento_puntos_id_usuario");
        });

        modelBuilder.Entity<NivelLector>(entity =>
        {
            entity.HasKey(e => e.IdNivelLector).HasName("pk_nivel_lector");
        });

        modelBuilder.Entity<Nota>(entity =>
        {
            entity.HasKey(e => e.IdNota).HasName("pk_nota");

            entity.Property(e => e.EsPrivada).HasDefaultValue(true);

            entity.HasOne(d => d.IdCicloLecturaNavigation).WithMany(p => p.Nota)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_nota_id_ciclo_lectura");

            entity.HasOne(d => d.IdTipoNotaNavigation).WithMany(p => p.Nota)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_nota_id_tipo_nota");
        });

        modelBuilder.Entity<NotaEtiqueta>(entity =>
        {
            entity.HasKey(e => e.IdNotaEtiqueta).HasName("pk_nota_etiqueta");

            entity.HasOne(d => d.IdEtiquetaNavigation).WithMany(p => p.NotaEtiqueta)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_nota_etiqueta_id_etiqueta");

            entity.HasOne(d => d.IdNotaNavigation).WithMany(p => p.NotaEtiqueta)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_nota_etiqueta_id_nota");
        });

        modelBuilder.Entity<Notificacion>(entity =>
        {
            entity.HasKey(e => e.IdNotificacion).HasName("pk_notificacion");

            entity.HasOne(d => d.IdCanalNotificacionNavigation).WithMany(p => p.Notificacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_notificacion_id_canal_notificacion");

            entity.HasOne(d => d.IdTipoEventoNotificacionNavigation).WithMany(p => p.Notificacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_notificacion_id_tipo_evento_notificacion");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.NotificacionIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_notificacion_id_usuario");
        });

        modelBuilder.Entity<ParticipanteReto>(entity =>
        {
            entity.HasKey(e => e.IdParticipanteReto).HasName("pk_participante_reto");

            entity.HasOne(d => d.IdRetoLecturaNavigation).WithMany(p => p.ParticipanteReto)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_participante_reto_id_reto_lectura");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ParticipanteRetoIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_participante_reto_id_usuario");
        });

        modelBuilder.Entity<PausaSesionLectura>(entity =>
        {
            entity.HasKey(e => e.IdPausaSesionLectura).HasName("pk_pausa_sesion_lectura");

            entity.HasOne(d => d.IdSesionLecturaNavigation).WithMany(p => p.PausaSesionLectura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_pausa_sesion_lectura_id_sesion_lectura");
        });

        modelBuilder.Entity<PerfilUsuario>(entity =>
        {
            entity.HasKey(e => e.IdPerfilUsuario).HasName("pk_perfil_usuario");

            entity.HasOne(d => d.IdUsuarioNavigation).WithOne(p => p.PerfilUsuarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_perfil_usuario_id_usuario");
        });

        modelBuilder.Entity<Permiso>(entity =>
        {
            entity.HasKey(e => e.IdPermiso).HasName("pk_permiso");
        });

        modelBuilder.Entity<PoliticaContrasena>(entity =>
        {
            entity.HasKey(e => e.IdPoliticaContrasena).HasName("pk_politica_contrasena");

            entity.Property(e => e.DiasVigencia).HasDefaultValue(90);
            entity.Property(e => e.LongitudMinima).HasDefaultValue(12);
            entity.Property(e => e.MaxIntentosFallidos).HasDefaultValue(5);
            entity.Property(e => e.RequiereMayuscula).HasDefaultValue(true);
            entity.Property(e => e.RequiereNumero).HasDefaultValue(true);
            entity.Property(e => e.RequiereSimbolo).HasDefaultValue(true);

            entity.HasOne(d => d.IdRolNavigation).WithOne(p => p.PoliticaContrasena)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_politica_contrasena_id_rol");
        });

        modelBuilder.Entity<PreferenciaNotificacion>(entity =>
        {
            entity.HasKey(e => e.IdPreferenciaNotificacion).HasName("pk_preferencia_notificacion");

            entity.Property(e => e.Habilitado).HasDefaultValue(true);

            entity.HasOne(d => d.IdCanalNotificacionNavigation).WithMany(p => p.PreferenciaNotificacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_preferencia_notificacion_id_canal_notificacion");

            entity.HasOne(d => d.IdTipoEventoNotificacionNavigation).WithMany(p => p.PreferenciaNotificacion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_preferencia_notificacion_id_tipo_evento_notificacion");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.PreferenciaNotificacionIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_preferencia_notificacion_id_usuario");
        });

        modelBuilder.Entity<PreferenciaUsuario>(entity =>
        {
            entity.HasKey(e => e.IdPreferenciaUsuario).HasName("pk_preferencia_usuario");

            entity.HasOne(d => d.IdIdiomaNavigation).WithMany(p => p.PreferenciaUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_preferencia_usuario_id_idioma");

            entity.HasOne(d => d.IdUsuarioNavigation).WithOne(p => p.PreferenciaUsuarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_preferencia_usuario_id_usuario");
        });

        modelBuilder.Entity<ProgresoLectura>(entity =>
        {
            entity.HasKey(e => e.IdProgresoLectura).HasName("pk_progreso_lectura");

            entity.HasOne(d => d.IdCicloLecturaNavigation).WithMany(p => p.ProgresoLectura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_progreso_lectura_id_ciclo_lectura");

            entity.HasOne(d => d.IdSesionLecturaNavigation).WithMany(p => p.ProgresoLectura).HasConstraintName("fk_progreso_lectura_id_sesion_lectura");
        });

        modelBuilder.Entity<ProgresoMeta>(entity =>
        {
            entity.HasKey(e => e.IdProgresoMeta).HasName("pk_progreso_meta");

            entity.HasOne(d => d.IdMetaLecturaNavigation).WithMany(p => p.ProgresoMeta)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_progreso_meta_id_meta_lectura");
        });

        modelBuilder.Entity<RachaLectura>(entity =>
        {
            entity.HasKey(e => e.IdRachaLectura).HasName("pk_racha_lectura");

            entity.HasOne(d => d.IdHabitoLecturaNavigation).WithMany(p => p.RachaLectura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_racha_lectura_id_habito_lectura");
        });

        modelBuilder.Entity<RecomendacionLibro>(entity =>
        {
            entity.HasKey(e => e.IdRecomendacionLibro).HasName("pk_recomendacion_libro");

            entity.HasOne(d => d.IdLibroNavigation).WithMany(p => p.RecomendacionLibro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_recomendacion_libro_id_libro");

            entity.HasOne(d => d.IdUsuarioEmisorNavigation).WithMany(p => p.RecomendacionLibroIdUsuarioEmisorNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_recomendacion_libro_id_usuario_emisor");

            entity.HasOne(d => d.IdUsuarioReceptorNavigation).WithMany(p => p.RecomendacionLibroIdUsuarioReceptorNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_recomendacion_libro_id_usuario_receptor");
        });

        modelBuilder.Entity<Recordatorio>(entity =>
        {
            entity.HasKey(e => e.IdRecordatorio).HasName("pk_recordatorio");

            entity.Property(e => e.ActivoRecordatorio).HasDefaultValue(true);

            entity.HasOne(d => d.IdCanalNotificacionNavigation).WithMany(p => p.Recordatorio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_recordatorio_id_canal_notificacion");

            entity.HasOne(d => d.IdHabitoLecturaNavigation).WithMany(p => p.Recordatorio).HasConstraintName("fk_recordatorio_id_habito_lectura");

            entity.HasOne(d => d.IdMetaLecturaNavigation).WithMany(p => p.Recordatorio).HasConstraintName("fk_recordatorio_id_meta_lectura");
        });

        modelBuilder.Entity<RegistroHabito>(entity =>
        {
            entity.HasKey(e => e.IdRegistroHabito).HasName("pk_registro_habito");

            entity.HasOne(d => d.IdHabitoLecturaNavigation).WithMany(p => p.RegistroHabito)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_registro_habito_id_habito_lectura");

            entity.HasOne(d => d.IdSesionLecturaNavigation).WithMany(p => p.RegistroHabito).HasConstraintName("fk_registro_habito_id_sesion_lectura");
        });

        modelBuilder.Entity<ReporteGenerado>(entity =>
        {
            entity.HasKey(e => e.IdReporteGenerado).HasName("pk_reporte_generado");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ReporteGeneradoIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_reporte_generado_id_usuario");
        });

        modelBuilder.Entity<Resena>(entity =>
        {
            entity.HasKey(e => e.IdResena).HasName("pk_resena");

            entity.HasOne(d => d.IdCicloLecturaNavigation).WithMany(p => p.Resena)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_resena_id_ciclo_lectura");
        });

        modelBuilder.Entity<ResenaComentario>(entity =>
        {
            entity.HasKey(e => e.IdResenaComentario).HasName("pk_resena_comentario");

            entity.HasOne(d => d.IdResenaNavigation).WithMany(p => p.ResenaComentario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_resena_comentario_id_resena");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ResenaComentarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_resena_comentario_id_usuario");
        });

        modelBuilder.Entity<ResenaReaccion>(entity =>
        {
            entity.HasKey(e => e.IdResenaReaccion).HasName("pk_resena_reaccion");

            entity.HasOne(d => d.IdResenaNavigation).WithMany(p => p.ResenaReaccion)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_resena_reaccion_id_resena");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.ResenaReaccionIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_resena_reaccion_id_usuario");
        });

        modelBuilder.Entity<RetoLectura>(entity =>
        {
            entity.HasKey(e => e.IdRetoLectura).HasName("pk_reto_lectura");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.RetoLecturaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_reto_lectura_id_usuario");
        });

        modelBuilder.Entity<ReunionClub>(entity =>
        {
            entity.HasKey(e => e.IdReunionClub).HasName("pk_reunion_club");

            entity.HasOne(d => d.IdClubLecturaNavigation).WithMany(p => p.ReunionClub)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_reunion_club_id_club_lectura");

            entity.HasOne(d => d.IdLibroClubNavigation).WithMany(p => p.ReunionClub).HasConstraintName("fk_reunion_club_id_libro_club");
        });

        modelBuilder.Entity<Rol>(entity =>
        {
            entity.HasKey(e => e.IdRol).HasName("pk_rol");
        });

        modelBuilder.Entity<RolClub>(entity =>
        {
            entity.HasKey(e => e.IdRolClub).HasName("pk_rol_club");
        });

        modelBuilder.Entity<RolPermiso>(entity =>
        {
            entity.HasKey(e => e.IdRolPermiso).HasName("pk_rol_permiso");

            entity.HasOne(d => d.IdPermisoNavigation).WithMany(p => p.RolPermiso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_rol_permiso_id_permiso");

            entity.HasOne(d => d.IdRolNavigation).WithMany(p => p.RolPermiso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_rol_permiso_id_rol");
        });

        modelBuilder.Entity<SeguimientoUsuario>(entity =>
        {
            entity.HasKey(e => e.IdSeguimientoUsuario).HasName("pk_seguimiento_usuario");

            entity.HasOne(d => d.IdUsuarioSeguidoNavigation).WithMany(p => p.SeguimientoUsuarioIdUsuarioSeguidoNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_seguimiento_usuario_id_usuario_seguido");

            entity.HasOne(d => d.IdUsuarioSeguidorNavigation).WithMany(p => p.SeguimientoUsuarioIdUsuarioSeguidorNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_seguimiento_usuario_id_usuario_seguidor");
        });

        modelBuilder.Entity<SerieLibro>(entity =>
        {
            entity.HasKey(e => e.IdSerieLibro).HasName("pk_serie_libro");
        });

        modelBuilder.Entity<SesionLectura>(entity =>
        {
            entity.HasKey(e => e.IdSesionLectura).HasName("pk_sesion_lectura");

            entity.HasOne(d => d.IdCicloLecturaNavigation).WithMany(p => p.SesionLectura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sesion_lectura_id_ciclo_lectura");

            entity.HasOne(d => d.IdDispositivoUsuarioNavigation).WithMany(p => p.SesionLectura).HasConstraintName("fk_sesion_lectura_id_dispositivo_usuario");

            entity.HasOne(d => d.IdLugarLecturaNavigation).WithMany(p => p.SesionLectura).HasConstraintName("fk_sesion_lectura_id_lugar_lectura");
        });

        modelBuilder.Entity<SesionUsuario>(entity =>
        {
            entity.HasKey(e => e.IdSesionUsuario).HasName("pk_sesion_usuario");

            entity.HasOne(d => d.IdDispositivoUsuarioNavigation).WithMany(p => p.SesionUsuario)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sesion_usuario_id_dispositivo_usuario");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.SesionUsuarioIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sesion_usuario_id_usuario");
        });

        modelBuilder.Entity<SincronizacionDispositivo>(entity =>
        {
            entity.HasKey(e => e.IdSincronizacionDispositivo).HasName("pk_sincronizacion_dispositivo");

            entity.HasOne(d => d.IdDispositivoUsuarioNavigation).WithMany(p => p.SincronizacionDispositivo)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_sincronizacion_dispositivo_id_dispositivo_usuario");
        });

        modelBuilder.Entity<SolicitudArco>(entity =>
        {
            entity.HasKey(e => e.IdSolicitudArco).HasName("pk_solicitud_arco");

            entity.HasOne(d => d.IdTipoSolicitudArcoNavigation).WithMany(p => p.SolicitudArco)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_solicitud_arco_id_tipo_solicitud_arco");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.SolicitudArcoIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_solicitud_arco_id_usuario");
        });

        modelBuilder.Entity<SuscripcionLectura>(entity =>
        {
            entity.HasKey(e => e.IdSuscripcionLectura).HasName("pk_suscripcion_lectura");

            entity.HasOne(d => d.IdFuenteAdquisicionNavigation).WithMany(p => p.SuscripcionLectura)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_suscripcion_lectura_id_fuente_adquisicion");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.SuscripcionLecturaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_suscripcion_lectura_id_usuario");
        });

        modelBuilder.Entity<TipoColaborador>(entity =>
        {
            entity.HasKey(e => e.IdTipoColaborador).HasName("pk_tipo_colaborador");
        });

        modelBuilder.Entity<TipoEventoNotificacion>(entity =>
        {
            entity.HasKey(e => e.IdTipoEventoNotificacion).HasName("pk_tipo_evento_notificacion");
        });

        modelBuilder.Entity<TipoMeta>(entity =>
        {
            entity.HasKey(e => e.IdTipoMeta).HasName("pk_tipo_meta");
        });

        modelBuilder.Entity<TipoNota>(entity =>
        {
            entity.HasKey(e => e.IdTipoNota).HasName("pk_tipo_nota");
        });

        modelBuilder.Entity<TipoSolicitudArco>(entity =>
        {
            entity.HasKey(e => e.IdTipoSolicitudArco).HasName("pk_tipo_solicitud_arco");

            entity.Property(e => e.PlazoDiasHabiles).HasDefaultValue(20);
        });

        modelBuilder.Entity<TokenRecuperacion>(entity =>
        {
            entity.HasKey(e => e.IdTokenRecuperacion).HasName("pk_token_recuperacion");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.TokenRecuperacionIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_token_recuperacion_id_usuario");
        });

        modelBuilder.Entity<UbicacionFisica>(entity =>
        {
            entity.HasKey(e => e.IdUbicacionFisica).HasName("pk_ubicacion_fisica");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.UbicacionFisicaIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_ubicacion_fisica_id_usuario");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario).HasName("pk_usuario");
        });

        modelBuilder.Entity<UsuarioRol>(entity =>
        {
            entity.HasKey(e => e.IdUsuarioRol).HasName("pk_usuario_rol");

            entity.HasOne(d => d.IdRolNavigation).WithMany(p => p.UsuarioRol)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_usuario_rol_id_rol");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.UsuarioRolIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_usuario_rol_id_usuario");
        });

        modelBuilder.Entity<VersionAvisoPrivacidad>(entity =>
        {
            entity.HasKey(e => e.IdVersionAvisoPrivacidad).HasName("pk_version_aviso_privacidad");

            entity.Property(e => e.EsVigente).HasDefaultValue(true);
        });

        modelBuilder.Entity<WishlistItem>(entity =>
        {
            entity.HasKey(e => e.IdWishlistItem).HasName("pk_wishlist_item");

            entity.Property(e => e.Prioridad).HasDefaultValue(3);

            entity.HasOne(d => d.IdLibroNavigation).WithMany(p => p.WishlistItem)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_wishlist_item_id_libro");

            entity.HasOne(d => d.IdUsuarioNavigation).WithMany(p => p.WishlistItemIdUsuarioNavigation)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_wishlist_item_id_usuario");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
