namespace BookTracker.Web.Services;

public sealed record AdminEntityNavItem(
    int TableNumber,
    string TableName,
    string ControllerName,
    string DisplayName,
    string PermissionCode,
    bool IsReadOnly);

public sealed record AdminSubmoduleGroup(
    string Code,
    string Title,
    string Owner,
    IReadOnlyList<AdminEntityNavItem> Entities);

/// <summary>
/// Catálogo oficial de las 100 entidades agrupadas por submódulos A1–A9 (Estudiante A) y B1–B9 (Estudiante B).
/// </summary>
public static class AdminCatalogRegistry
{
    public static bool IsAdminEntityController(string? controllerName) =>
        !string.IsNullOrWhiteSpace(controllerName) && EntityControllerSet.Value.Contains(controllerName);

    public static readonly string[] AllPermissionCodes =
    [
        "SEC_GESTION_USUARIOS",
        "SEC_GESTION_SESIONES",
        "SEC_DESBLOQUEO_CUENTA",
        "ARCO_RESOLVER",
        "ARCO_VER_CONSENTIMIENTOS",
        "CAT_CREAR_LIBRO",
        "CAT_EDITAR_LIBRO",
        "CAT_GESTION_AUTORES",
        "BIB_GESTION_PROPIA",
        "BIB_IMPORTAR_CSV",
        "BIB_GESTION_COPIAS",
        "LEC_REGISTRAR_SESION",
        "LEC_GESTION_NOTAS",
        "COM_PUBLICAR_RESENA",
        "COM_COMENTAR_RESENA",
        "HAB_GESTION_METAS",
        "GAM_VER_LOGROS",
        "CLU_CREAR_CLUB",
        "CLU_MODERAR_FORO",
        "AUD_CONSULTAR_BITACORA"
    ];

    /// <summary>
    /// Matriz RBAC oficial aprobada (separación de funciones TLI + actores D00 AMSI).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> RolePermissionMatrix =
        new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["ADMIN_SISTEMA"] = AllPermissionCodes,
            ["OFICIAL_PRIVACIDAD"] =
            [
                "ARCO_RESOLVER",
                "ARCO_VER_CONSENTIMIENTOS",
                "AUD_CONSULTAR_BITACORA"
            ],
            ["MODERADOR_CLUB"] =
            [
                "BIB_GESTION_PROPIA",
                "BIB_IMPORTAR_CSV",
                "BIB_GESTION_COPIAS",
                "LEC_REGISTRAR_SESION",
                "LEC_GESTION_NOTAS",
                "COM_PUBLICAR_RESENA",
                "COM_COMENTAR_RESENA",
                "HAB_GESTION_METAS",
                "GAM_VER_LOGROS",
                "CLU_CREAR_CLUB",
                "CLU_MODERAR_FORO"
            ],
            ["CURADOR_CATALOGO"] =
            [
                "CAT_CREAR_LIBRO",
                "CAT_EDITAR_LIBRO",
                "CAT_GESTION_AUTORES",
                "BIB_GESTION_PROPIA",
                "BIB_IMPORTAR_CSV",
                "BIB_GESTION_COPIAS",
                "LEC_REGISTRAR_SESION",
                "LEC_GESTION_NOTAS",
                "COM_PUBLICAR_RESENA",
                "COM_COMENTAR_RESENA",
                "HAB_GESTION_METAS",
                "GAM_VER_LOGROS",
                "CLU_CREAR_CLUB"
            ],
            ["LECTOR_PREMIUM"] =
            [
                "CAT_CREAR_LIBRO",
                "BIB_GESTION_PROPIA",
                "BIB_IMPORTAR_CSV",
                "BIB_GESTION_COPIAS",
                "LEC_REGISTRAR_SESION",
                "LEC_GESTION_NOTAS",
                "COM_PUBLICAR_RESENA",
                "COM_COMENTAR_RESENA",
                "HAB_GESTION_METAS",
                "GAM_VER_LOGROS",
                "CLU_CREAR_CLUB"
            ],
            ["LECTOR_ESTANDAR"] =
            [
                "BIB_GESTION_PROPIA",
                "BIB_GESTION_COPIAS",
                "LEC_REGISTRAR_SESION",
                "LEC_GESTION_NOTAS",
                "COM_PUBLICAR_RESENA",
                "COM_COMENTAR_RESENA",
                "HAB_GESTION_METAS",
                "GAM_VER_LOGROS",
                "CLU_CREAR_CLUB"
            ]
        };

    public static IReadOnlyList<AdminSubmoduleGroup> Submodules { get; } =
    [
        new("A1", "Cuentas y credenciales", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(1, "usuario", "Usuario", "Usuarios", "SEC_GESTION_USUARIOS", false),
            new(2, "perfil_usuario", "PerfilUsuario", "Perfiles de usuario", "SEC_GESTION_USUARIOS", false),
            new(3, "credencial_usuario", "CredencialUsuario", "Credenciales (solo lectura)", "SEC_GESTION_USUARIOS", true),
            new(4, "historial_credencial", "HistorialCredencial", "Historial credenciales (solo lectura)", "SEC_GESTION_USUARIOS", true),
            new(5, "politica_contrasena", "PoliticaContrasena", "Políticas de contraseña", "SEC_GESTION_USUARIOS", false)
        ]),
        new("A2", "Roles y permisos (RBAC)", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(6, "rol", "Rol", "Roles", "SEC_GESTION_USUARIOS", false),
            new(7, "permiso", "Permiso", "Permisos", "SEC_GESTION_USUARIOS", false),
            new(8, "rol_permiso", "RolPermiso", "Roles ↔ Permisos", "SEC_GESTION_USUARIOS", false),
            new(9, "usuario_rol", "UsuarioRol", "Usuarios ↔ Roles", "SEC_GESTION_USUARIOS", false)
        ]),
        new("A3", "Sesiones y auditoría de acceso", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(10, "sesion_usuario", "SesionUsuario", "Sesiones (solo lectura)", "SEC_GESTION_SESIONES", true),
            new(11, "bitacora_acceso", "BitacoraAcceso", "Bitácora de acceso", "SEC_GESTION_SESIONES", false),
            new(12, "bloqueo_cuenta", "BloqueoCuenta", "Bloqueos de cuenta", "SEC_DESBLOQUEO_CUENTA", false),
            new(13, "token_recuperacion", "TokenRecuperacion", "Tokens recuperación (solo lectura)", "SEC_GESTION_SESIONES", true)
        ]),
        new("A4", "Segundo factor (2FA) y dispositivos", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(14, "metodo_2fa", "Metodo2fa", "Métodos 2FA (solo lectura)", "SEC_GESTION_SESIONES", true),
            new(15, "codigo_respaldo_2fa", "CodigoRespaldo2fa", "Códigos respaldo 2FA (solo lectura)", "SEC_GESTION_SESIONES", true),
            new(16, "dispositivo_usuario", "DispositivoUsuario", "Dispositivos (solo lectura)", "SEC_GESTION_SESIONES", true)
        ]),
        new("A5", "Privacidad y derechos ARCO", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(17, "idioma", "Idioma", "Idiomas", "ARCO_RESOLVER", false),
            new(18, "preferencia_usuario", "PreferenciaUsuario", "Preferencias de usuario", "ARCO_RESOLVER", false),
            new(19, "version_aviso_privacidad", "VersionAvisoPrivacidad", "Versiones de aviso de privacidad", "ARCO_RESOLVER", false),
            new(20, "consentimiento_privacidad", "ConsentimientoPrivacidad", "Consentimientos", "ARCO_RESOLVER", false),
            new(21, "tipo_solicitud_arco", "TipoSolicitudArco", "Tipos de solicitud ARCO", "ARCO_RESOLVER", false),
            new(22, "solicitud_arco", "SolicitudArco", "Solicitudes ARCO", "ARCO_RESOLVER", false)
        ]),
        new("A6", "Catálogo bibliográfico", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(23, "autor", "Autor", "Autores", "CAT_CREAR_LIBRO", false),
            new(24, "editorial", "Editorial", "Editoriales", "CAT_CREAR_LIBRO", false),
            new(25, "libro", "Libro", "Libros", "CAT_CREAR_LIBRO", false),
            new(26, "tipo_colaborador", "TipoColaborador", "Tipos de colaborador", "CAT_CREAR_LIBRO", false),
            new(27, "libro_autor", "LibroAutor", "Libros ↔ Autores", "CAT_CREAR_LIBRO", false),
            new(28, "formato_libro", "FormatoLibro", "Formatos de libro", "CAT_CREAR_LIBRO", false),
            new(29, "edicion", "Edicion", "Ediciones", "CAT_CREAR_LIBRO", false),
            new(30, "genero", "Genero", "Géneros", "CAT_CREAR_LIBRO", false),
            new(31, "libro_genero", "LibroGenero", "Libros ↔ Géneros", "CAT_CREAR_LIBRO", false),
            new(32, "serie_libro", "SerieLibro", "Series de libros", "CAT_CREAR_LIBRO", false),
            new(33, "libro_serie", "LibroSerie", "Libros ↔ Series", "CAT_CREAR_LIBRO", false)
        ]),
        new("A7", "Biblioteca personal", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(34, "estado_lectura", "EstadoLectura", "Estados de lectura", "BIB_GESTION_PROPIA", false),
            new(35, "ejemplar_usuario", "EjemplarUsuario", "Ejemplares de usuario", "BIB_GESTION_PROPIA", false),
            new(36, "etiqueta", "Etiqueta", "Etiquetas", "BIB_GESTION_PROPIA", false),
            new(37, "etiqueta_ejemplar", "EtiquetaEjemplar", "Etiquetas ↔ Ejemplares", "BIB_GESTION_PROPIA", false),
            new(38, "estante", "Estante", "Estantes", "BIB_GESTION_PROPIA", false),
            new(39, "estante_ejemplar", "EstanteEjemplar", "Estantes ↔ Ejemplares", "BIB_GESTION_PROPIA", false),
            new(40, "coleccion", "Coleccion", "Colecciones", "BIB_GESTION_PROPIA", false),
            new(41, "coleccion_ejemplar", "ColeccionEjemplar", "Colecciones ↔ Ejemplares", "BIB_GESTION_PROPIA", false)
        ]),
        new("A8", "Copias físicas, digitales y adquisiciones", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(42, "ubicacion_fisica", "UbicacionFisica", "Ubicaciones físicas", "BIB_GESTION_COPIAS", false),
            new(43, "copia_fisica", "CopiaFisica", "Copias físicas", "BIB_GESTION_COPIAS", false),
            new(44, "fuente_adquisicion", "FuenteAdquisicion", "Fuentes de adquisición", "BIB_GESTION_COPIAS", false),
            new(45, "suscripcion_lectura", "SuscripcionLectura", "Suscripciones de lectura", "BIB_GESTION_COPIAS", false),
            new(46, "archivo_digital", "ArchivoDigital", "Archivos digitales", "BIB_GESTION_COPIAS", false),
            new(47, "wishlist_item", "WishlistItem", "Lista de deseos", "BIB_GESTION_COPIAS", false),
            new(48, "adquisicion", "Adquisicion", "Adquisiciones", "BIB_GESTION_COPIAS", false)
        ]),
        new("A9", "Importación de biblioteca", "Estudiante A (Cesar Alexis De Luna Jiménez)",
        [
            new(49, "importacion_biblioteca", "ImportacionBiblioteca", "Importaciones CSV", "BIB_IMPORTAR_CSV", false),
            new(50, "detalle_importacion", "DetalleImportacion", "Detalles de importación", "BIB_IMPORTAR_CSV", false)
        ]),
        new("B1", "Sesiones de lectura con cronómetro", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(51, "ciclo_lectura", "CicloLectura", "Ciclos de lectura", "LEC_REGISTRAR_SESION", false),
            new(52, "lugar_lectura", "LugarLectura", "Lugares de lectura", "LEC_REGISTRAR_SESION", false),
            new(53, "sesion_lectura", "SesionLectura", "Sesiones de lectura", "LEC_REGISTRAR_SESION", false),
            new(54, "pausa_sesion_lectura", "PausaSesionLectura", "Pausas de sesión", "LEC_REGISTRAR_SESION", false),
            new(55, "progreso_lectura", "ProgresoLectura", "Progreso de lectura", "LEC_REGISTRAR_SESION", false)
        ]),
        new("B2", "Notas y citas literarias", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(56, "tipo_nota", "TipoNota", "Tipos de nota", "LEC_GESTION_NOTAS", false),
            new(57, "nota", "Nota", "Notas", "LEC_GESTION_NOTAS", false),
            new(58, "cita", "Cita", "Citas", "LEC_GESTION_NOTAS", false),
            new(59, "nota_etiqueta", "NotaEtiqueta", "Notas ↔ Etiquetas", "LEC_GESTION_NOTAS", false),
            new(60, "adjunto_nota", "AdjuntoNota", "Adjuntos de notas", "LEC_GESTION_NOTAS", false)
        ]),
        new("B3", "Reseñas y calificaciones", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(61, "resena", "Resena", "Reseñas", "COM_PUBLICAR_RESENA", false),
            new(62, "calificacion", "Calificacion", "Calificaciones", "COM_PUBLICAR_RESENA", false),
            new(63, "criterio_calificacion", "CriterioCalificacion", "Criterios de calificación", "COM_PUBLICAR_RESENA", false),
            new(64, "calificacion_criterio", "CalificacionCriterio", "Calificación ↔ Criterio", "COM_PUBLICAR_RESENA", false),
            new(65, "resena_reaccion", "ResenaReaccion", "Reacciones a reseñas", "COM_PUBLICAR_RESENA", false),
            new(66, "resena_comentario", "ResenaComentario", "Comentarios de reseñas", "COM_PUBLICAR_RESENA", false)
        ]),
        new("B4", "Metas, hábitos y rachas", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(67, "tipo_meta", "TipoMeta", "Tipos de meta", "HAB_GESTION_METAS", false),
            new(68, "meta_lectura", "MetaLectura", "Metas de lectura", "HAB_GESTION_METAS", false),
            new(69, "progreso_meta", "ProgresoMeta", "Progreso de metas", "HAB_GESTION_METAS", false),
            new(70, "habito_lectura", "HabitoLectura", "Hábitos de lectura", "HAB_GESTION_METAS", false),
            new(71, "habito_programacion", "HabitoProgramacion", "Programación de hábitos", "HAB_GESTION_METAS", false),
            new(72, "registro_habito", "RegistroHabito", "Registros de hábito", "HAB_GESTION_METAS", false),
            new(73, "racha_lectura", "RachaLectura", "Rachas de lectura", "HAB_GESTION_METAS", false)
        ]),
        new("B5", "Recordatorios y notificaciones", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(74, "canal_notificacion", "CanalNotificacion", "Canales de notificación", "HAB_GESTION_METAS", false),
            new(75, "tipo_evento_notificacion", "TipoEventoNotificacion", "Tipos de evento", "HAB_GESTION_METAS", false),
            new(76, "recordatorio", "Recordatorio", "Recordatorios", "HAB_GESTION_METAS", false),
            new(77, "preferencia_notificacion", "PreferenciaNotificacion", "Preferencias notificación", "HAB_GESTION_METAS", false),
            new(78, "notificacion", "Notificacion", "Notificaciones", "HAB_GESTION_METAS", false)
        ]),
        new("B6", "Logros, niveles y puntos", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(79, "logro", "Logro", "Logros", "GAM_VER_LOGROS", false),
            new(80, "logro_usuario", "LogroUsuario", "Logros por usuario", "GAM_VER_LOGROS", false),
            new(81, "nivel_lector", "NivelLector", "Niveles de lector", "GAM_VER_LOGROS", false),
            new(82, "movimiento_puntos", "MovimientoPuntos", "Movimientos de puntos", "GAM_VER_LOGROS", false)
        ]),
        new("B7", "Estadísticas y reportes", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(83, "estadistica_diaria", "EstadisticaDiaria", "Estadísticas diarias", "AUD_CONSULTAR_BITACORA", false),
            new(84, "estadistica_mensual", "EstadisticaMensual", "Estadísticas mensuales", "AUD_CONSULTAR_BITACORA", false),
            new(85, "reporte_generado", "ReporteGenerado", "Reportes generados", "AUD_CONSULTAR_BITACORA", false)
        ]),
        new("B8", "Clubes de lectura y comunidad social", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(86, "club_lectura", "ClubLectura", "Clubes de lectura", "CLU_MODERAR_FORO", false),
            new(87, "rol_club", "RolClub", "Roles de club", "CLU_MODERAR_FORO", false),
            new(88, "miembro_club", "MiembroClub", "Miembros de club", "CLU_MODERAR_FORO", false),
            new(89, "libro_club", "LibroClub", "Libros del club", "CLU_MODERAR_FORO", false),
            new(90, "reunion_club", "ReunionClub", "Reuniones de club", "CLU_MODERAR_FORO", false),
            new(91, "asistencia_reunion", "AsistenciaReunion", "Asistencia a reuniones", "CLU_MODERAR_FORO", false),
            new(92, "mensaje_club", "MensajeClub", "Mensajes del club", "CLU_MODERAR_FORO", false),
            new(93, "seguimiento_usuario", "SeguimientoUsuario", "Seguimiento de usuarios", "CLU_MODERAR_FORO", false),
            new(94, "reto_lectura", "RetoLectura", "Retos de lectura", "CLU_MODERAR_FORO", false),
            new(95, "participante_reto", "ParticipanteReto", "Participantes en retos", "CLU_MODERAR_FORO", false),
            new(96, "recomendacion_libro", "RecomendacionLibro", "Recomendaciones de libros", "CLU_MODERAR_FORO", false)
        ]),
        new("B9", "Auditoría, sincronización y portabilidad", "Estudiante B (Gabriela Natalia De León Alvarez)",
        [
            new(97, "auditoria_transaccion", "AuditoriaTransaccion", "Auditoría de transacciones (solo lectura)", "AUD_CONSULTAR_BITACORA", true),
            new(98, "auditoria_detalle_cambio", "AuditoriaDetalleCambio", "Detalle de cambios (solo lectura)", "AUD_CONSULTAR_BITACORA", true),
            new(99, "sincronizacion_dispositivo", "SincronizacionDispositivo", "Sincronización dispositivos", "AUD_CONSULTAR_BITACORA", false),
            new(100, "exportacion_datos", "ExportacionDatos", "Exportaciones de datos", "AUD_CONSULTAR_BITACORA", false)
        ])
    ];

    public static AdminEntityNavItem? FindByController(string? controllerName) =>
        string.IsNullOrWhiteSpace(controllerName)
            ? null
            : EntityByController.Value.GetValueOrDefault(controllerName);

    private static readonly Lazy<Dictionary<string, AdminEntityNavItem>> EntityByController = new(() =>
        Submodules.SelectMany(s => s.Entities)
            .ToDictionary(e => e.ControllerName, StringComparer.OrdinalIgnoreCase));

    private static readonly Lazy<HashSet<string>> EntityControllerSet = new(() =>
        Submodules.SelectMany(s => s.Entities)
            .Select(e => e.ControllerName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase));
}
