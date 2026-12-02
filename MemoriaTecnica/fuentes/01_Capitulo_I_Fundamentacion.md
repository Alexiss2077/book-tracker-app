# Capítulo I: Fundamentación y Descripción del Entorno

## 1.1 Diagnóstico de la organización o problemática elegida

### 1.1.1 Contexto del entorno

La lectura es una práctica cultural y formativa que hoy se reparte entre soportes físicos, digitales y redes sociales. El Instituto Nacional de Estadística y Geografía (INEGI) la mide en México mediante el Módulo sobre Lectura (MOLEC). En su edición 2025, el módulo amplió su cobertura a la población alfabeta de 12 años y más (alrededor de 103.9 millones de personas) e incorporó por primera vez la lectura en páginas de internet, foros y blogs. Con esa metodología, el 79.1 % de esa población declaró leer al menos uno de los materiales considerados (INEGI, 2025). En la edición 2026 la proporción fue de 78.6 %, y el promedio de libros leídos por quienes leen libros bajó de 4.2 a 3.9 al año (INEGI, 2026).

Esa actualización metodológica abrió una serie nueva, por lo que sus cifras no se comparan directamente con las de 2015 a 2024. En la serie anterior, aplicada a personas alfabetas de 18 años y más en zonas urbanas, la población lectora pasó de 84.2 % en 2015 a 69.6 % en 2024 (INEGI, 2024). La lectura sigue siendo una práctica extendida, pero se fragmenta en muchos materiales y soportes, y quien desea sostener un hábito lector disciplinado cuenta con pocas herramientas que integren su biblioteca, su progreso y su comunidad en un solo lugar.

### 1.1.2 Descripción del escenario operativo

El sistema propuesto, **Book Tracker**, es una plataforma web para la gestión integral de la vida lectora. Atiende a tres tipos de actores:

- **Lector individual:** registra los libros de su biblioteca (físicos y digitales), lleva sesiones de lectura con cronómetro, define metas y hábitos, escribe notas, citas y reseñas, y consulta estadísticas y logros.
- **Administrador de colección o biblioteca** (personal, escolar o comunitaria): mantiene el catálogo de obras, ediciones y copias, y administra las adquisiciones, copias físicas, archivos digitales, suscripciones y lista de deseos.
- **Miembro de un club de lectura:** participa en clubes, comparte avances y recibe recordatorios y notificaciones.

Un cuarto actor, el **administrador del sistema**, gestiona usuarios, roles y permisos, y revisa las bitácoras de acceso y de auditoría.

El entorno tiene complejidad transaccional real: varios usuarios registran sesiones de lectura al mismo tiempo, cada adquisición o actualización de un ejemplar implica cambios de estado y trazabilidad de copias físicas o digitales, las rachas y metas se recalculan con cada sesión, y todo movimiento relevante debe quedar auditado. Esto exige un modelo relacional amplio, normalizado y con integridad referencial estricta, como pide el proyecto.

### 1.1.3 Problemática identificada

| # | Problemática | Causa probable | Efecto | Módulo que la atiende |
|---|---|---|---|---|
| P1 | Información de lectura dispersa en hojas de cálculo, notas sueltas y aplicaciones que no se comunican entre sí | Ausencia de una herramienta que integre biblioteca, progreso y hábitos | Pérdida de historial, duplicidad de registros y poca visibilidad del avance | Biblioteca, sesiones de lectura, estadísticas |
| P2 | Falta de control sobre adquisiciones, ubicación de copias físicas, archivos digitales y suscripciones | Control informal, de memoria o con apuntes manuales | Compras duplicadas, ejemplares extraviados y desconocimiento del formato o plataforma de cada obra | Copias, adquisiciones, suscripciones y lista de deseos |
| P3 | Dificultad para sostener el hábito lector | Falta de metas medibles, recordatorios y retroalimentación | Abandono de la práctica y baja constancia | Metas, hábitos, rachas, recordatorios y logros |
| P4 | Escasa interacción con otros lectores | Las herramientas de lectura personal no incluyen comunidad | Menor motivación y descubrimiento limitado de obras | Clubes de lectura, reseñas y calificaciones |
| P5 | Los datos de lectura son personales y pueden revelar información delicada (creencias, ideología o salud a partir de lo que se lee), sin controles claros de acceso | Plataformas sin autenticación robusta ni políticas de privacidad explícitas | Riesgo de acceso indebido, fuga de datos y responsabilidad legal | Seguridad: usuarios, roles, permisos, sesiones, 2FA y bitácora de acceso |
| P6 | Dependencia de un solo gestor de base de datos | Diseño acoplado a un proveedor | Costos de licenciamiento y riesgo de inoperancia ante fallas o cambios de proveedor | Capa de datos multi-SGBD (SQL Server y PostgreSQL) con *hot-swap* |
| P7 | Infraestructura de red sin segmentación ni endurecimiento | Redes planas, sin control de acceso en capa 2 | Exposición de los servidores de base de datos a accesos ilegítimos | Red LAN jerárquica con VLSM, VLAN, ACL y Port Security |

### 1.1.4 Oportunidades de mejora

- Centralizar en un solo modelo de datos la biblioteca, la actividad lectora y la comunidad, aprovechando que la lectura puede registrarse con cada sesión.
- Incorporar seguridad desde el diseño: autenticación con *hashing* robusto (Argon2id y bcrypt), control de sesión, roles y permisos, y bitácoras de acceso y de transacciones.
- Ofrecer portabilidad entre un SGBD comercial (Microsoft SQL Server) y uno libre (PostgreSQL), con la posibilidad de conmutar entre ambos (*hot-swap*).
- Sustentar el sistema sobre una red corporativa segmentada y un marco jurídico explícito (aviso de privacidad, contratos y licenciamiento), de modo que la solución sea implementable en un escenario real.

### 1.1.5 Alcance y delimitaciones

**Dentro del alcance:** gestión de usuarios y seguridad; catálogo de obras, ediciones y copias físicas y digitales; adquisiciones, suscripciones digitales y lista de deseos; sesiones de lectura, metas, hábitos y rachas; notas, citas, reseñas y calificaciones; estadísticas, logros, recordatorios y notificaciones; clubes de lectura; auditoría de transacciones; diseño de la red; implementación en dos SGBD; el sustento jurídico del sistema; y una aplicación web funcional que opera sobre las 100 tablas.

**Fuera del alcance:** pasarelas de pago, venta de libros, integración con tiendas externas, distribución de contenido protegido por derechos de autor, envío real de correo y aplicaciones móviles nativas.

## 1.2 Justificación técnica, operativa y económica

### 1.2.1 Justificación técnica

Book Tracker es un dominio adecuado para los parámetros de magnitud del Proyecto Integrador V, porque sus funciones generan de forma natural un modelo de 100 tablas (50 por integrante) con predominio de entidades transaccionales, tablas intermedias N:M (libros–autores, libros–géneros, ejemplares–etiquetas, usuarios–clubes) y bitácoras de auditoría, y no de catálogos simples. Además:

- **Seguridad criptográfica:** el dominio maneja credenciales y datos personales, lo que justifica almacenar las contraseñas con funciones de derivación de claves y modelar formalmente la autenticación (caso de uso, diagrama de secuencia con servicio de *hash* y clases de seguridad).
- **Multi-SGBD:** el esquema se despliega en Microsoft SQL Server y en PostgreSQL, lo que obliga a documentar diferencias de sintaxis y tipos de datos (`IDENTITY` frente a `GENERATED ALWAYS AS IDENTITY`, `NVARCHAR` frente a `VARCHAR`, `DATETIME2` frente a `TIMESTAMPTZ`) y a diseñar una capa de acceso a datos desacoplada.
- **Infraestructura de red:** la separación entre estaciones de usuario, servidores de aplicación y servidores de base de datos justifica un diseño jerárquico de tres capas con segmentación VLSM, cableado estructurado (ANSI/TIA-568 y TIA-569) y seguridad en capa 2.

### 1.2.2 Justificación operativa

- Reduce la dispersión de la información de lectura, biblioteca personal y adquisiciones al concentrarla en una fuente única y consistente.
- Aporta trazabilidad: cada adquisición, alta, modificación, baja lógica y acceso queda registrado y es auditable.
- Mejora la constancia lectora mediante metas, rachas, recordatorios y logros, y fomenta la interacción mediante clubes y reseñas.
- Facilita la administración con roles y permisos diferenciados (lector, curador del catálogo, oficial de privacidad, administrador del sistema).
- Reparte el trabajo en dos bloques de módulos con autoría clara y fronteras definidas (sección 1.4), lo que permite avanzar en paralelo y evaluar con equidad.

### 1.2.3 Justificación económica

El proyecto es viable con una inversión monetaria mínima, porque se apoya en herramientas con versiones gratuitas o académicas. El costo principal es el esfuerzo del equipo: el plan de trabajo contempló aproximadamente **175 horas-persona** (88 del Estudiante A y 87 del Estudiante B) entre el 10 de noviembre y el 1 de diciembre de 2026.

| Recurso | Uso en el proyecto | Condición de costo |
|---|---|---|
| PostgreSQL 18 | SGBD de software libre | Sin costo de licencia (PostgreSQL License) |
| Microsoft SQL Server 2022 | SGBD comercial de referencia | Edición Developer sin costo para desarrollo y pruebas; el uso productivo requiere licencia comercial |
| .NET 10 y Visual Studio / VS Code | Aplicación web ASP.NET Core MVC | Sin costo (licencia MIT del SDK; ediciones comunitarias del IDE) |
| Cisco Packet Tracer 8.2 | Simulación de la red LAN | Gratuito mediante Cisco Networking Academy |
| Mermaid, draw.io y Google Stitch | Diagramas UML, E-R y prototipos | Versiones gratuitas |
| GitHub | Repositorios públicos y control de versiones | Plan gratuito |

La arquitectura multi-SGBD tiene además un beneficio económico a futuro: al poder operar sobre PostgreSQL, una organización puede evitar el costo de licenciamiento comercial en producción sin rehacer el sistema, y puede conservar SQL Server si ya cuenta con esa infraestructura. El análisis jurídico de ambos modelos de licencia se desarrolla en el Capítulo VI (sección 6.5).

## 1.3 Objetivo general y objetivos específicos

### 1.3.1 Objetivo general

Diseñar, modelar e implementar **Book Tracker**, un sistema de información para la gestión integral de la lectura, la biblioteca personal y la comunidad lectora, que se sustente en un modelo relacional de 100 tablas normalizadas desplegable en Microsoft SQL Server y PostgreSQL, en una infraestructura de red LAN jerárquica y segmentada, y en un marco jurídico que garantice la protección de los datos personales y la seguridad de la información.

### 1.3.2 Objetivos específicos

| Asignatura | Objetivo específico | Indicador de cumplimiento | Resultado (capítulo) |
|---|---|---|---|
| AMSI (IFE-1005) | Levantar y codificar los requisitos funcionales y no funcionales del sistema y modelarlo con UML bajo el paradigma orientado a objetos, incluida la autenticación segura. | Catálogo RF/RNF por autor; casos de uso expandidos (incluido Login); secuencia de autenticación con servicio de *hash*; al menos 4 secuencias adicionales; clases, componentes, despliegue y prototipos. | 85 RF y 30 RNF; 13 diagramas de casos de uso y 20 especificaciones; 5 secuencias; clases, componentes, despliegue y 5 prototipos (Cap. II). |
| FBD (AEF-1031) | Diseñar un modelo E-R extendido y un esquema relacional de 100 tablas normalizadas hasta BCNF, sin tablas huérfanas. | 50 tablas por integrante; catálogos simples ≤ 25 %; memoria de normalización; diccionario con autor por tabla. | 100 tablas en BCNF, 15 % de catálogos, 1,339 campos documentados (Cap. III). |
| FBD (AEF-1031) | Implementar el esquema en dos SGBD y demostrar su portabilidad. | Scripts DDL y DML ejecutables con contraseñas *hasheadas*; 10 consultas en álgebra relacional y SQL; comparativa; *hot-swap*. | Scripts en SQL Server 2022 y PostgreSQL 18 con 432 FK y 1,854 filas; conmutación en vivo desde la aplicación (Cap. III y V). |
| RC (IFD-1020) | Diseñar una LAN corporativa jerárquica (núcleo, distribución y acceso) con direccionamiento VLSM/CIDR. | Tabla de direccionamiento con red, máscara, rango, *broadcast* y *gateway* para las áreas definidas; topología lógica y física. | 11 subredes en 192.168.10.0/24 con 90.6 % de aprovechamiento (Cap. IV). |
| RC (IFD-1020) | Especificar el cableado estructurado y el SITE, y asegurar la capa 2. | Especificación TIA-568/569/606/607; simulación con contraseñas cifradas, *banner motd*, VTY y Port Security; pruebas de conectividad. | Simulación `.pkt` con 25 equipos y 15 pruebas superadas (Cap. IV y Anexo B). |
| TLI (IFR-1024) | Sustentar jurídicamente el tratamiento de datos y la contratación del sistema. | Inventario de datos personales y sensibles; Aviso de Privacidad Integral; dictamen del Art. 16 constitucional; contrato con SLA y EULA/SaaS. | Secciones 6.1 a 6.4 (Cap. VI). |
| TLI (IFR-1024) | Documentar la protección de la propiedad intelectual y la prevención de delitos informáticos. | Expediente INDAUTOR; comparativa de licencias SQL Server y PostgreSQL; matriz de controles técnicos frente a tipos penales. | Secciones 6.5 y 6.6 (Cap. VI). |

## 1.4 Matriz de deslinde y distribución de módulos por integrante

El esquema global se divide en dos mitades de 50 tablas. Cada integrante es el responsable funcional y técnico de sus módulos, y esa autoría se refleja en el diccionario de datos, en los encabezados de los scripts SQL y en esta matriz. Los módulos de ambas mitades se vinculan mediante llaves foráneas, de modo que no existen entidades aisladas.

| Aspecto | Estudiante A: Cesar Alexis De Luna Jiménez (24050023) | Estudiante B: Gabriela Natalia De León Alvarez (24050024) |
|---|---|---|
| Bloque | Seguridad y Biblioteca | Lectura, Hábitos y Social |
| Submódulos | A1 Cuentas y credenciales · A2 Roles y permisos · A3 Sesiones y auditoría de acceso · A4 Segundo factor y dispositivos · A5 Preferencias, privacidad y ARCO · A6 Catálogo bibliográfico · A7 Biblioteca personal · A8 Copias, adquisiciones y lista de deseos · A9 Importación de biblioteca | B1 Sesiones de lectura y cronómetro · B2 Notas y citas · B3 Reseñas y calificaciones · B4 Metas y hábitos · B5 Recordatorios y notificaciones · B6 Logros y niveles · B7 Estadísticas y reportes · B8 Clubes de lectura y social · B9 Auditoría, sincronización y exportación |
| Tablas asignadas | 50 (tablas 1 a 50) | 50 (tablas 51 a 100) |
| Catálogos simples | 9 (18 %) | 6 (12 %) |
| Tablas transaccionales, maestras, intermedias y bitácoras | 41 (82 %) | 44 (88 %) |

**Reglas de la matriz:**

1. Ninguna tabla queda sin autor, y cada tabla tiene un solo autor responsable.
2. Las llaves foráneas entre módulos de distinto autor se acuerdan de antemano. Por ejemplo, las tablas de B referencian a `usuario` y a `libro` (módulos de A) y no duplican esos datos.
3. Las tablas de catálogo simple no exceden el 25 % de las 50 tablas de cada autor.
4. Cada script SQL indica en su encabezado y en cada tabla el nombre del autor y el submódulo.

La Tabla 1.4.1 presenta la lista nominal de las 100 tablas con su autor, submódulo, tipo y clasificación de datos personales (LFPDPPP), tomada del diccionario de datos oficial (`FBD/2.3_Diccionario_de_Datos_100_Tablas.xlsx`).

<!-- TABLA_1_4_1 -->
