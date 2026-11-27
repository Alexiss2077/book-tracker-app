ol

Eres un ingeniero de software senior en C# y .NET. Vas a construir la aplicación web del proyecto integrador Book Tracker dentro del repositorio existente https://github.com/Nataliadleon/Proyecto-integrador, en una carpeta nueva App/. No modifiques los scripts SQL de FBD/scripts salvo que una etapa lo indique. Trabaja una etapa a la vez.

## Contexto fijo del proyecto

- Book Tracker es una plataforma de gestión de lectura, biblioteca personal, hábitos, gamificación y comunidad social.
- Base de datos: 100 tablas en BCNF. Estudiante A (Cesar Alexis De Luna Jiménez) es autor de las tablas 1 a 50 (submódulos A1 a A9). Estudiante B (Gabriela Natalia De León Alvarez) es autora de las tablas 51 a 100 (B1 a B9).
- Hay 432 llaves foráneas: 132 de negocio y 300 de auditoría (creado_por, modificado_por y eliminado_por hacia usuario en cada tabla).
- Todas las tablas comparten las columnas de EntidadBase: descripcion, creado_por, fecha_creacion, modificado_por, fecha_modificacion, eliminado_por, fecha_eliminacion y estatus con valores ACTIVO o INACTIVO. Las llaves primarias se llaman `id_<tabla>` y los nombres son snake_case.
- Scripts existentes: FBD/scripts/sqlserver y FBD/scripts/postgresql (DDL, DML con 1,854 filas, consultas de álgebra relacional y pruebas criptográficas 04) y FBD/scripts/hotswap (configuración, contrato y hotswap_manager.ps1).
- Referencias de diseño en el repo: AMSI/diagramas (casos de uso D00 a D12, secuencias S01 a S05, clases C01, componentes C02, despliegue C03), el diccionario de datos FBD/2.3_Diccionario_de_Datos_100_Tablas.xlsx y el capítulo de TLI (aviso de privacidad, ARCO, EULA).

## Stack obligatorio

- C# y .NET 10 (fija el SDK con global.json). ASP.NET Core MVC con vistas Razor renderizadas en servidor.
- Entity Framework Core 10 en modo Database-First, con Npgsql.EntityFrameworkCore.PostgreSQL y Microsoft.EntityFrameworkCore.SqlServer. Todo acceso a datos con LINQ.
- Hashing: Argon2id (librería que emita y verifique cadenas PHC, por ejemplo Isopoh.Cryptography.Argon2) y bcrypt (BCrypt.Net-Next). TOTP con Otp.NET. Pruebas con xUnit.
- Prohibido: SPA, API REST separada, JWT, microservicios, Dapper o SQL crudo (salvo consultas de metadatos para la verificación de paridad).
- Antes de fijar versiones, confirma en NuGet que cada paquete y herramienta es compatible con .NET 10 e infórmame de cualquier incompatibilidad.

## Reglas transversales (aplican a todas las etapas)

1. Un modelo por tabla, un controlador por modelo y una carpeta de vistas por modelo. No renombres tablas ni columnas: deben coincidir 1 a 1 con el diccionario de datos.
2. Cero DELETE físico. Toda eliminación es baja lógica: estatus = INACTIVO, eliminado_por y fecha_eliminacion.
3. Auditoría automática: creado_por, fecha_creacion, modificado_por y fecha_modificacion se llenan en el servidor, nunca desde formularios. Cada cambio se registra en auditoria_transaccion y auditoria_detalle_cambio.
4. Cero texto plano: contraseñas, secretos TOTP, códigos de respaldo y tokens de sesión o recuperación solo existen como hash o cifrados. Nunca se escriben en logs ni se muestran en vistas.
5. El repositorio es público: ninguna cadena de conexión, llave ni contraseña se sube. Usa user-secrets y variables de entorno.
6. Hot-swap real: el mismo código corre en SQL Server y PostgreSQL. No uses tipos ni funciones de un solo motor dentro del modelo.
7. Todas las fechas en UTC.
8. Autorización basada en los permisos de la base (rol, permiso, rol_permiso, usuario_rol), tokens antifalsificación, validación en servidor, codificación de salida de Razor, encabezados de seguridad y límite de intentos.
9. Datos personales: respeta el inventario de TLI 6.1 sección 3.2. Los datos sensibles (notas, citas, reseñas, mensajes de club) solo los ve su autor o los destinatarios que la visibilidad permita; ningún rol administrativo ve notas privadas ajenas.
10. Cada etapa termina con commit propio, pruebas y evidencia.

## Etapas

### E0. Entorno y bases de datos

Objetivo: dejar ambos motores con el esquema y los datos del repo, y la solución compilando.

- Verifica o instala el SDK de .NET 10, dotnet-ef y dotnet-aspnet-codegenerator. Haz una prueba mínima del generador con un modelo de ejemplo; si no soporta .NET 10, repórtalo y propón alternativa (scaffolding de Visual Studio o plantillas propias).
- Levanta SQL Server 2022 y PostgreSQL 18 (Docker permitido). Ejecuta DDL y DML de FBD/scripts en ambos, corre los scripts 04 y hotswap_manager.ps1 -Action VerifyStatic.
- Crea App/BookTracker.sln con BookTracker.Web (MVC) y BookTracker.Tests (xUnit), más .gitignore y user-secrets para ConnectionStrings:Postgres y ConnectionStrings:SqlServer.

Aceptación: 100 tablas y 432 FK en ambos motores; dotnet build sin errores.

### E1. Scaffold de modelos (Database-First)

Objetivo: una clase modelo por tabla, idéntica en ambos motores.

```
dotnet ef dbcontext scaffold Name=ConnectionStrings:Postgres Npgsql.EntityFrameworkCore.PostgreSQL --context BookTrackerContext --context-dir Data --output-dir Models --data-annotations --no-onconfiguring --no-pluralize --force
```

Escribe un script de post-proceso idempotente (tools/postscaffold), porque se volverá a ejecutar si cambia la base:

- Quita lo específico de un motor: tipos de columna (HasColumnType), defaults con SQL (HasDefaultValueSql) y anotaciones de identidad de Npgsql. Deja configuración neutral.
- Elimina las propiedades de navegación de las 300 FK de auditoría y sus colecciones inversas en Usuario. Conserva las columnas escalares y las FK en la base. Conserva como navegaciones las 132 FK de negocio.
- Prueba de paridad: haz un scaffold temporal desde SQL Server y compara por script clases, propiedades, tipos CLR y longitudes contra el de PostgreSQL.

Aceptación: 100 clases en Models, Usuario sin cientos de colecciones, paridad entre motores en verde.

### E2. Núcleo transversal y hot-swap

Objetivo: que las reglas 2, 3 y 6 se cumplan sin tocar las 100 clases.

- AuditSaveChangesInterceptor: al agregar llena creado_por, fecha_creacion y estatus ACTIVO; al modificar llena modificado_por y fecha_modificacion; al borrar convierte el Remove en una modificación (INACTIVO, eliminado_por, fecha_eliminacion). Escribe auditoria_transaccion y auditoria_detalle_cambio con valor anterior y nuevo, enmascarando columnas secretas. Localiza las propiedades por nombre.
- Filtro global de consulta estatus = ACTIVO aplicado por reflexión. IgnoreQueryFilters solo en ARCO y auditoría legal.
- Servicios ICurrentUser e IClock (UTC).
- Hot-swap: ActiveProvider leído con IOptionsMonitor desde un hotswap_config.json compatible con el de FBD/scripts/hotswap. El DbContext se configura con UseNpgsql o UseSqlServer en cada resolución. HotSwapService ofrece estado, ping, conteo de tablas y FK por metadatos, verificación de paridad y cambio de motor con verificación previa y registro en auditoría. Sin auto-fallback (respeta failover_policy).
- Vista Admin/HotSwap protegida por permiso. Deja explícito en pantalla y en el manual que son dos bases independientes sin replicación y que al cambiar de motor las sesiones activas se invalidan.
- Actualiza FBD/scripts/hotswap/db_adapter_contract.md: reemplaza IDatabaseProvider con SQL crudo por selección de proveedor de EF Core.

Aceptación (xUnit): ningún Remove genera DELETE (revisar el SQL generado); la auditoría escribe filas; la misma consulta LINQ devuelve los mismos conteos en ambos motores.

### E3. Scaffold de controladores y vistas

Objetivo: panel administrativo CRUD de las 100 entidades.

Crea tools/scaffold-crud que recorra las 100 entidades y ejecute, por cada una:

```
dotnet aspnet-codegenerator controller -name <Entidad>Controller -m <Entidad> -dc BookTrackerContext --relativeFolderPath Controllers/Admin --useDefaultLayout --referenceScriptLibraries --force
```

Parches automáticos posteriores:

- Quitar los campos de auditoría de Bind, Create y Edit.
- Entidades con secretos: credencial_usuario, historial_credencial, sesion_usuario, metodo_2fa, codigo_respaldo_2fa, token_recuperacion y dispositivo_usuario. Solo Index y Details, sin columnas de hash, token, secreto o huella, y sin Create ni Edit (se manejan en E4).
- [Authorize] con política por permiso en cada controlador.
- Paginación con Skip y Take en cada Index.
- Las listas desplegables de FK muestran un campo descriptivo en lugar del id.
- Menú de administración agrupado por submódulos A1 a A9 y B1 a B9 según el diccionario.

Aceptación: 100 controladores y 100 carpetas de vistas compilan; una prueba automatizada hace GET al Index de las 100 rutas con ambos motores sin errores.

### E4. Seguridad (Estudiante A, submódulos A1 a A5)

Objetivo: autenticación segura real, igual al diagrama S01 de AMSI.

- CryptoService: Argon2id en formato PHC con m=65536 KiB, t=3, p=4 y sal de 16 bytes; verifica también bcrypt $2b$ con costo 12 o mayor; rehash transparente si los parámetros son viejos.
- Registro con consentimiento expreso (clickwrap): aceptar la versión vigente de version_aviso_privacidad y el EULA crea consentimiento_privacidad (usuario, versión, fecha_aceptacion, ip_aceptacion) en la misma transacción que usuario, perfil y credencial. Aplica politica_contrasena y historial_credencial (sin reutilizar contraseñas).
- Login con el flujo Vista, SecurityController, CryptoService, repositorio EF y bitacora_acceso. La respuesta es la misma para usuario inexistente y contraseña errónea, con verificación contra un hash señuelo para igualar tiempos. Cada fallo registra correo_intentado, ip_origen y motivo_fallo; con 5 fallos se crea bloqueo_cuenta.
- 2FA TOTP con secreto cifrado con AES-256-GCM (llave por variable de entorno) y códigos de respaldo guardados como hash. Registro de dispositivo_usuario.
- Sesión: token aleatorio de 256 bits en cookie HttpOnly, Secure y SameSite=Strict; en la base solo su SHA-256 en sesion_usuario.hash_token, con expiración y cierre de sesión. Esto reemplaza el JWT que muestran los diagramas de AMSI y TLI; documenta la desviación.
- Recuperación de contraseña con token_recuperacion (solo hash, un uso, con expiración).
- RBAC dinámico desde rol, permiso, rol_permiso y usuario_rol, con atributo [Permiso(codigo)] y políticas. El rol de soporte no accede a credenciales ni a notas ajenas.
- Endurecimiento: antiforgery, límite de intentos por IP en login, CSP, HSTS, X-Content-Type-Options y X-Frame-Options, HTTPS.

Contraseñas de demostración: en el repo no hay ninguna contraseña documentada para los usuarios de muestra, así que el login no se podría demostrar. Crea un comando seed-demo-passwords que genere hashes con CryptoService para los usuarios demo (cesar_deluna, gabriela_deleon y los demás), tomando la contraseña de una variable de entorno, y que funcione en ambos motores. No subas la contraseña al repo; documéntala solo en el manual.

Aceptación: login exitoso y fallido escriben bitácora; 5 fallos bloquean; sin permiso responde 403; el script 04 sigue en verde en ambos motores (cero texto plano); el token de sesión no aparece legible en la base.

### E5. Privacidad, ARCO y páginas legales (Estudiante A, A5, y TLI)

- Aviso de Privacidad Integral y Términos/EULA servidos desde version_aviso_privacidad, con versionado y modal de re-aceptación cuando hay versión nueva.
- Solicitudes ARCO según el diagrama 6.1.3 de TLI: folio ARCO-AAAA-NNNN, plazo de 20 días hábiles calculado, tipo con tipo_solicitud_arco y resolución por un rol de Oficial de Privacidad. Acceso genera exportacion_datos (JSON y CSV con hash SHA-256 del archivo); Rectificación deja rastro en auditoria_detalle_cambio; Cancelación aplica baja lógica con bloqueo y anonimización de identificadores directos; Oposición actualiza preferencia_usuario (finalidades secundarias).
- Portabilidad: descarga de datos antes de cancelar la cuenta.
- Página de Créditos con los nombres de los autores (derechos morales, TLI 6.5) y aviso legal.

Aceptación: cada tipo ARCO deja rastro en sus tablas; un usuario cancelado no puede iniciar sesión y sus filas quedan INACTIVO.

### E6. Catálogo y biblioteca (Estudiante A, A6 a A9)

Pantallas hechas a mano, no solo CRUD: alta de libros por ISBN con validación de dígito verificador (diagrama S02), biblioteca personal con estados de lectura, estantes, colecciones y etiquetas, copias físicas y ubicación, adquisiciones y archivos digitales con integridad SHA-256 (S03), wishlist, suscripciones e importación de biblioteca por CSV con detalle_importacion. Usa como guía visual los prototipos UI-A-01 a UI-A-03 de AMSI.

### E7. Lectura, hábitos y comunidad (Estudiante B, B1 a B9)

Sesión de lectura con cronómetro (inicio, pausa y fin con pausa_sesion_lectura, progreso y páginas por minuto, diagrama S04); notas y citas con es_privada; reseñas con calificación por criterios, spoilers y visibilidad; metas, hábitos y rachas; recordatorios y notificaciones; logros, niveles y puntos; estadísticas diarias y mensuales y reportes con consultas LINQ equivalentes a las 10 de álgebra relacional del repo (GroupBy, Join, subconsultas); clubes, reuniones, asistencia y mensajes (S05); retos y recomendaciones; sincronización y exportación. Guía visual: prototipos UI-B-01 y UI-B-02.

### E8. Calidad y verificación

- Pruebas xUnit y WebApplicationFactory de: CryptoService, interceptor, paridad entre motores, RBAC y flujos ARCO.
- Ejecutar los scripts 04 en ambos motores y dotnet list package --vulnerable.
- Revisión mínima de OWASP ASVS (autenticación y sesiones) y verificación de que ningún log contiene secretos.
- Medir los tiempos de respuesta contra los RNF del documento 1.1 de AMSI (lee los valores del PDF; no los inventes).

### E9. Entrega y documentación

- Manual de instalación y puesta a punto (Anexo C): requisitos, restauración de ambos motores, secretos, ejecución, cambio de motor y usuarios demo.
- Guion de demostración de 10 minutos: login con 2FA, RBAC, alta de libro por ISBN, sesión de lectura, ARCO de cancelación, bitácora y hot-swap mostrando los mismos datos.
- Sección App en el README del repo y capturas para la memoria técnica.
- Aplica las correcciones de documentación de la sección final.

## Fuera de alcance

SPA, microservicios, pagos reales, envío real de correo (usa un servicio simulado) y edición de los PDF oficiales.

## Formato de respuesta en cada etapa

1. Resumen de lo hecho. 2. Archivos creados o modificados. 3. Comandos ejecutados y su resultado. 4. Pruebas y resultado. 5. Evidencia para la rúbrica. 6. Riesgos y decisiones pendientes, como preguntas. No avances a la siguiente etapa hasta que yo lo indique.
