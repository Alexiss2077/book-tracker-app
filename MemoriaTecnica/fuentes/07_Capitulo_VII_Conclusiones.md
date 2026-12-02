# Capítulo VII: Conclusiones del Proyecto y Trabajo a Futuro

## 7.1 Cumplimiento de los objetivos

| Objetivo | Resultado | Evidencia |
|---|---|---|
| Requisitos y modelado UML (AMSI) | 85 RF y 30 RNF codificados por autor; casos de uso, secuencias, clases, componentes, despliegue y prototipos | Capítulo II |
| 100 tablas en BCNF sin tablas huérfanas (FBD) | 100 tablas, 50 por integrante, 15 % de catálogos, 1,339 campos documentados | Capítulo III |
| Implementación en dos SGBD (FBD) | SQL Server 2022 y PostgreSQL 18 con estructura y datos idénticos; cambio de motor en vivo | Capítulo V y Anexo A |
| LAN jerárquica con VLSM y seguridad en capa 2 (RC) | 11 subredes, 90.6 % de aprovechamiento; simulación con 15 pruebas superadas | Capítulo IV y Anexo B |
| Sustento jurídico (TLI) | Aviso de privacidad, dictamen criptográfico, contratos, EULA, INDAUTOR y matriz penal | Capítulo VI |
| Solución funcional | Aplicación web con 62 pruebas superadas en ambos motores | Capítulo V y Anexo C |

## 7.2 Conclusiones

1. **La integración entre materias fue real, no solo documental.** Cada decisión de una asignatura condicionó a las demás. El requisito de no guardar contraseñas en texto claro (AMSI) se convirtió en columnas y restricciones `CHECK` (FBD), en un algoritmo y parámetros concretos (Argon2id con 64 MiB y 3 pasadas) en la aplicación, en una obligación jurídica fundada en el principio de seguridad (TLI) y en una red donde solo el servidor de aplicaciones puede abrir los puertos 1433 y 5432 (RC).

2. **La normalización hasta BCNF pagó su costo.** Separar copias físicas, archivos digitales y adquisiciones, o ciclos, sesiones y pausas de lectura, multiplicó las tablas, pero hizo posible el cálculo de progreso, rachas y estadísticas sin datos contradictorios. El mismo diseño permitió escribir las 10 consultas de álgebra relacional y llevarlas sin cambios de lógica a LINQ.

3. **La portabilidad entre motores depende de disciplina, no de herramientas.** La paridad exacta entre SQL Server y PostgreSQL se logró con reglas sencillas aplicadas en las 100 tablas: los mismos nombres, tipos equivalentes, fechas en UTC, ninguna función propia de un motor en el modelo, baja lógica en lugar de borrado y `NO ACTION` en todas las llaves foráneas. Con eso, el cambio de motor se redujo a una línea de configuración.

4. **La seguridad se diseñó por capas.** Un intruso tendría que superar Port Security y la segmentación por VLAN en la red, las listas de control de acceso hacia la granja de bases de datos, la autenticación con Argon2id y segundo factor, el control de acceso por permisos y la bitácora de auditoría que registra cada cambio. Cada capa está relacionada en la matriz de la sección 6.6 con el delito que ayuda a prevenir o a probar.

5. **Medir evitó suposiciones.** Las pruebas automatizadas detectaron problemas que una revisión visual no habría encontrado, como el tiempo de inicio de sesión bajo carga o la búsqueda en un catálogo de 100,000 libros, y obligaron a corregirlos hasta cumplir los requisitos no funcionales en ambos motores.

## 7.3 Limitaciones

- **Bases sin replicación.** Los dos motores son independientes: lo que se registra en uno no aparece en el otro. El cambio de motor demuestra la portabilidad, pero no es un mecanismo de alta disponibilidad.
- **Red simulada.** La red se validó en Packet Tracer con los mismos modelos que tiene el laboratorio de la escuela (routers 2911 y switches 2960), pero no se montó físicamente. Cada bloque depende de un solo router y de un troncal de 1 Gb/s (*router-on-a-stick*), que son puntos únicos de falla y el límite de capacidad entre VLAN.
- **Mediciones en un solo equipo.** Los tiempos de respuesta se midieron en el equipo de desarrollo, no en un servidor de producción con usuarios concurrentes reales.
- **Servicios simulados.** El envío de correo y las notificaciones se simulan; no hay pagos ni integración con tiendas.

## 7.4 Trabajo a futuro

1. **Seguimiento normativo.** El Capítulo VI ya cita la Ley Federal de Protección de Datos Personales en Posesión de los Particulares del 20 de marzo de 2025 y a la Secretaría Anticorrupción y Buen Gobierno como autoridad garante. Falta expedirse el reglamento de esa ley; cuando se publique, deberán revisarse las referencias técnicas que hoy se toman del reglamento de 2011, y el texto del aviso guardado en la tabla `version_aviso_privacidad` debe publicarse como una nueva versión.
2. **Alta disponibilidad de datos:** replicación lógica o un esquema de respaldo y restauración entre motores, para que el cambio de motor no pierda la información capturada.
3. **Alta disponibilidad de red:** duplicar los switches de distribución con HSRP, agregar un firewall dedicado entre la DMZ e Internet y un controlador inalámbrico.
4. **Despliegue productivo:** publicar la aplicación detrás de Nginx con TLS 1.3 en la DMZ diseñada, con certificados válidos y monitoreo centralizado en el servidor de Syslog.
5. **Pruebas de carga:** medir con usuarios concurrentes (por ejemplo, 100 sesiones de lectura simultáneas) y una auditoría externa de seguridad (pruebas de penetración).
6. **Funciones adicionales:** aplicación móvil, envío real de recordatorios por correo y notificaciones push, e importación desde más formatos.
