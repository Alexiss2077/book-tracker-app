import os

os.makedirs('TLI/diagramas/mmd', exist_ok=True)
os.makedirs('TLI/diagramas/png', exist_ok=True)

diagrams = {
    "TLI00_Trazabilidad_Multidisciplinaria.mmd": """flowchart LR
    subgraph TLI ["Taller de Legislacion Informatica (IFR-1024)"]
        AP["Aviso de Privacidad (LFPDPPP y Art. 16)"]
        CRIP["Dictamen Juridico Criptografia"]
        CONT["Contrato Software, NDA y SLA"]
        IND["Registro INDAUTOR y Licencias"]
        DEL["Delitos Informaticos (CPF 211 bis)"]
    end

    subgraph FBD ["Fundamentos de Base de Datos (AEF-1031)"]
        T100["Esquema 100 Tablas (BCNF)"]
        SEC_TAB["Tablas Privacidad y ARCO (A5)<br/>solicitud_arco, consentimiento"]
        HASH["Hashing Argon2id / bcrypt<br/>credencial_usuario"]
        AUD["Bitacoras y Baja Logica<br/>bitacora_acceso, auditoria_transaccion"]
    end

    subgraph AMSI ["Analisis y Modelado (IFE-1005)"]
        CU_LOGIN["CU-A-01: Autenticacion 2FA"]
        DIAG_SEC["Diagrama Secuencia Criptografica"]
        RBAC["Control de Acceso RBAC<br/>rol, permiso, usuario_rol"]
    end

    subgraph RC ["Redes de Computadoras (IFD-1020)"]
        PORTSEC["Port Security en Capa 2<br/>Sticky MAC, Violation Shutdown"]
        VLSM["Segmentacion VLSM / VLANs"]
        MOTD["Banner Legal MOTD en Switches"]
    end

    AP --> SEC_TAB
    CRIP --> HASH
    CRIP --> DIAG_SEC
    CONT --> T100
    IND --> T100
    DEL --> PORTSEC
    DEL --> AUD
    DEL --> RBAC
    DEL --> MOTD""",

    "TLI01_Principios_Rectores_LFPDPPP.mmd": """flowchart TD
    P1["1. Licitud<br/>Apego a leyes mexicanas y tratados"] --> P2["2. Consentimiento<br/>Aceptacion informada y auditable (A5)"]
    P2 --> P3["3. Informacion<br/>Aviso de Privacidad Integral transparente"]
    P3 --> P4["4. Calidad<br/>Datos exactos, completos y actualizados"]
    P4 --> P5["5. Finalidad<br/>Limites estrictos a los fines consentidos"]
    P5 --> P6["6. Lealtad<br/>Sin enganhos ni medios fraudulentos"]
    P6 --> P7["7. Proporcionalidad<br/>Minimizacion estricta de datos requeridos"]
    P7 --> P8["8. Responsabilidad<br/>Rendicion de cuentas y auditoria continua"]""",

    "TLI02_Distribucion_Datos_Por_Categoria_Legal.mmd": """flowchart TD
    ROOT["Inventario de Datos en 100 Tablas<br/>Book Tracker Platform"] --> C1["A. Datos de Identificacion<br/>nombre, apellidos, username, nacimiento"]
    ROOT --> C2["B. Datos de Contacto<br/>correo, telefono, IP publica de origen"]
    ROOT --> C3["C. Datos Telemetricos y Dispositivo<br/>OS, User-Agent, huella_dispositivo"]
    ROOT --> C4["D. Datos Patrimoniales y Financieros<br/>precio_pagado, moneda, suscripciones"]
    ROOT --> C5["E. Datos Criptograficos y Seguridad<br/>hash_contrasena, TOTP, codigos_respaldo"]
    ROOT --> C6["F. DATOS PERSONALES SENSIBLES<br/>notas intimas, citas, resenas ideologicas, clubes"]

    C1 --- R1["Riesgo Medio/Alto"]
    C2 --- R2["Riesgo Medio"]
    C3 --- R3["Riesgo Bajo/Medio"]
    C4 --- R4["Riesgo Alto"]
    C5 --- R5["Riesgo Critico"]
    C6 --- R6["Riesgo Critico - Art. 3 Fracc. VI LFPDPPP"]""",

    "TLI03_Secuencia_Procedimiento_Derechos_ARCO.mmd": """sequenceDiagram
    autonumber
    actor Titular as Titular de los Datos
    participant Web as Interfaz Web (AMSI)
    participant Ctrl as PrivacyController
    participant BD as Repositorio Base de Datos (100 Tablas)
    participant Ofic as Oficial de Privacidad

    Titular->>Web: Selecciona "Nueva Solicitud ARCO" (Acceso, Rectificacion, Cancelacion, Oposicion)
    Web->>Ctrl: POST /api/arco/solicitud {id_tipo, detalle, identificacion_hash}
    Ctrl->>BD: INSERT INTO solicitud_arco (id_usuario, id_tipo, folio, estado_solicitud)
    BD-->>Ctrl: Folio unico generado (ej. ARCO-2026-0042)
    Ctrl-->>Web: Confirmacion con acuse formal y sello de tiempo
    Web-->>Titular: Despliega acuse y plazo legal (20 dias habiles)
    
    rect rgb(240, 248, 255)
        Note over Ctrl,BD: Ejecucion Tecnica segun Tipo de Derecho ARCO
        alt Derecho de ACCESO
            Ctrl->>BD: SELECT consolidado sobre las 100 tablas del titular
            BD-->>Ctrl: Conjunto de datos del titular
            Ctrl->>BD: INSERT INTO exportacion_datos (ruta_archivo_descarga, estado)
            Ctrl-->>Titular: Enlace de descarga seguro en JSON / CSV
        else Derecho de RECTIFICACION
            Ofic->>Ctrl: Valida documentacion probatoria
            Ctrl->>BD: UPDATE perfil_usuario SET nombre = ..., modificado_por = ...
            BD->>BD: Dispara INSERT en auditoria_transaccion y auditoria_detalle_cambio
        else Derecho de CANCELACION
            Ctrl->>BD: UPDATE usuario SET estatus = 'INACTIVO', eliminado_por = ...
            BD->>BD: Anonimizacion de campos publicos y retencion bloqueada
        else Derecho de OPOSICION
            Ctrl->>BD: UPDATE preferencia_usuario SET valor = 'FALSE' (Fines secundarios)
        end
    end
    
    Ofic->>BD: UPDATE solicitud_arco SET estado_solicitud = 'RESUELTA', fecha_resolucion = NOW()
    Ctrl-->>Titular: Notificacion legal de conclusion favorable del tramite""",

    "TLI04_Comparativa_Algoritmos_Criptograficos.mmd": """flowchart TD
    subgraph OBS ["ALGORITMOS PROHIBIDOS / INSEGUROS"]
        MD5["MD5 (RFC 1321)<br/>Colisiones demostradas (Wang, 2004)"]
        SHA1["SHA-1 (RFC 3174)<br/>Ataques SHAttered (2017)"]
        SHA2["SHA-256 Plano sin Sal<br/>Vulnerable a Tablas Arcoiris y GPU"]
    end

    subgraph ACRED ["ALGORITMOS ACREDITADOS EN BOOK TRACKER"]
        ARG["Argon2id (RFC 9106)<br/>Work Factor de Memoria y Tiempo"]
        BCRYPT["bcrypt (Eksblowfish)<br/>Costo 2^12 (4,096 rondas)"]
        TOTP["HMAC-SHA256 / AES-256-GCM<br/>2FA y Cifrado de Secretos"]
    end

    OBS -.->|"Prohibido por LFPDPPP / OWASP"| RECHAZADO["RECHAZO LEGAL Y TECNICO<br/>Negligencia Inexcusable (Art. 63 LFPDPPP)"]
    ACRED -->|"Conforme a Rubrica TecNM y Art. 19"| APROBADO["CERTIFICACION DE SEGURIDAD<br/>Principio de Seguridad Tutelado"]""",

    "TLI05_Secuencia_Autenticacion_Criptografica_4Capas.mmd": """sequenceDiagram
    autonumber
    actor U as Usuario (Cliente Web)
    participant UI as Capa de Presentacion (Frontend)
    participant SC as SecurityController (AMSI)
    participant CS as CryptoService (Argon2id / bcrypt)
    participant DB as Repositorio Base de Datos (FBD)
    participant BIT as Bitacora y Bloqueo

    U->>UI: Ingresa correo y contrasena en texto plano (HTTPS TLS 1.3)
    UI->>SC: POST /api/auth/login {correo, password_plano}
    SC->>DB: SELECT id_usuario, hash_contrasena, algoritmo_hash, costo_hash FROM credencial_usuario WHERE id_usuario = ...
    alt Usuario no existe o inactivo
        SC->>BIT: INSERT INTO bitacora_acceso (resultado='FALLO', motivo='USUARIO_INEXISTENTE')
        SC-->>UI: 401 Unauthorized ("Credenciales incorrectas")
    else Usuario existe
        DB-->>SC: Retorna hash_contrasena ($argon2id$v=19$m=65536,t=3,p=4$...)
        SC->>CS: verifyPassword(password_plano, hash_almacenado)
        Note over CS: Ejecuta verificacion temporal y de memoria<br/>Cero exposicion de texto claro
        alt Verificacion Criptografica EXITOSA
            CS-->>SC: true (Contrasena valida)
            SC->>DB: INSERT INTO sesion_usuario (id_dispositivo, hash_token, fecha_expiracion)
            SC->>BIT: INSERT INTO bitacora_acceso (resultado='EXITO', ip_origen, sesion_id)
            SC-->>UI: 200 OK + Bearer JWT Token
        else Verificacion Criptografica FALLIDA
            CS-->>SC: false (Hash no coincide)
            SC->>BIT: INSERT INTO bitacora_acceso (resultado='FALLO', motivo='CONTRASENA_ERRONEA')
            SC->>BIT: UPDATE bloqueo_cuenta SET intentos_fallidos = intentos_fallidos + 1
            SC-->>UI: 401 Unauthorized ("Credenciales incorrectas")
        end
    end""",

    "TLI06_Matriz_Severidad_Incidentes_SLA.mmd": """flowchart TD
    INC[Recepcion del Incidente Tecnico] --> CLASIF{Evaluacion de Severidad}
    CLASIF -->|Afecta operacion global total| P1[P1: Critico<br/>Respuesta <= 30 min<br/>Solucion <= 2 horas<br/>Penalizacion: 2,500 MXN / hr retraso]
    CLASIF -->|Falla modulo central principal| P2[P2: Alto<br/>Respuesta <= 1 hora<br/>Solucion <= 6 horas<br/>Credito mensual del 10%]
    CLASIF -->|Degradacion parcial rendimiento| P3[P3: Medio<br/>Respuesta <= 4 horas<br/>Solucion <= 24 horas<br/>Credito mensual del 5%]
    CLASIF -->|Consulta o ajuste cosmetico| P4[P4: Bajo<br/>Respuesta <= 8 horas<br/>Solucion <= 72 horas<br/>Sin penalizacion economica]""",

    "TLI07_Regimen_Licenciamiento_EULA_SaaS.mmd": """flowchart TD
    LIC[Licencia de Usuario Final EULA SaaS] --> D1[Personal e Intransferible]
    LIC --> D2[No Exclusiva y Revocable]
    LIC --> D3[Acceso en la Nube / Modelo SaaS]
    LIC --> D4[Restricciones Estrictas de Uso]

    D4 --> R1[Prohibida Ingenieria Inversa y Desensamblado]
    D4 --> R2[Prohibidas Inyecciones SQL y Ataques DoS]
    D4 --> R3[Prohibido Scraping y Extraccion Masiva]
    D4 --> R4[Prohibida Reventa o Sublicenciamiento de Cuentas]""",

    "TLI08_Secuencia_Portabilidad_y_Baja_Logica.mmd": """sequenceDiagram
    autonumber
    actor U as Usuario Titular
    participant Web as Portal SaaS Book Tracker
    participant Svc as Servicio de Portabilidad
    participant BD as Modelo 100 Tablas

    U->>Web: Solicita "Descarga de Mis Datos Personales"
    Web->>Svc: Dispara tarea asincronica de compilacion
    Svc->>BD: Extrae biblioteca, notas, sesiones, metas e historial
    BD-->>Svc: Retorna dataset estructurado
    Svc->>BD: INSERT INTO exportacion_datos (ruta_archivo_descarga, tamano_bytes, estado='COMPLETADO')
    Svc-->>Web: Genera enlace seguro con token temporal (TLS 1.3)
    Web-->>U: Descarga de archivo comprimido portable (.zip con CSV/JSON)
    U->>Web: Confirma "Cierre Definitivo y Cancelacion de Cuenta"
    Web->>BD: UPDATE usuario SET estatus = 'INACTIVO', fecha_eliminacion = CURRENT_TIMESTAMP
    BD->>BD: Bloqueo de consultas publicas y conservacion para auditoria legal""",

    "TLI09_Derechos_Morales_vs_Patrimoniales_LFDA.mmd": """flowchart TD
    AUT["DERECHO DE AUTOR EN BOOK TRACKER<br/>(Cesar Alexis De Luna & Gabriela Natalia De Leon)"]
    
    AUT --> DM["DERECHOS MORALES (Art. 18-21 LFDA)<br/>Inalienables, Imprescriptibles, Irrenunciables"]
    AUT --> DP["DERECHOS PATRIMONIALES (Art. 24-29 LFDA)<br/>Transmisibles, Temporales y Explotables"]
    
    DM --> DM1["Paternidad: Reconocimiento publico de autoria 50/50"]
    DM --> DM2["Integridad: Oponerse a deformacion o mutilacion del codigo"]
    DM --> DM3["Divulgacion: Facultad de publicar la obra o mantenerla inedita"]
    DM --> DM4["Retracto: Retirar la obra del comercio por cambio de conviccion"]
    
    DP --> DP1["Reproduccion: Copia y compilacion del codigo y esquemas"]
    DP --> DP2["Distribucion: Venta, arrendamiento o licencia del software"]
    DP --> DP3["Comunicacion Publica: Explotacion SaaS via Internet"]
    DP --> DP4["Transformacion: Adaptaciones, versiones y parches futuros"]""",

    "TLI10_Comparativa_Estrategica_Licenciamiento_SGBD.mmd": """flowchart LR
    subgraph MS ["MICROSOFT SQL SERVER 2022"]
        MS1["Modelo Propietario Comercial<br/>EULA Microsoft"]
        MS2["Licenciamiento Per Core / Server+CAL"]
        MS3["Costo Alto (14,250 USD / 4 cores)"]
        MS4["Auditorias Punitivas BSA / SAM"]
        MS5["Prohibicion de Modificacion"]
    end

    subgraph PG ["POSTGRESQL 16 (MOTOR ADOPTADO)"]
        PG1["Modelo Codigo Abierto (FOSS)<br/>PostgreSQL License (Estilo MIT/BSD)"]
        PG2["Cero Costo de Licencia (0.00 MXN)"]
        PG3["Sin Limites de Cores, RAM o VMs"]
        PG4["Libertad Total de Modificacion y SaaS"]
        PG5["Inmunidad Legal frente a Auditorias"]
    end

    MS -.->|"Vendor Lock-in y Riesgo de Costos"| VS{COMPARATIVA ESTRATEGICA}
    PG -->|"Eficiencia Economica y Ahorro del 90%"| VS
    VS --> DICTAMEN["DICTAMEN CORPORATIVO:<br/>PostgreSQL Produccion General<br/>+ Hot-Swap SQL Server para Clientes Enterprise"]""",

    "TLI11_Tipificacion_Delitos_CPF_y_Coahuila.mmd": """flowchart TD
    subgraph CPF ["CODIGO PENAL FEDERAL (TITULO NOVENO)"]
        A210["Arts. 210-211 CPF<br/>Revelacion de Secretos y Comunicaciones"]
        A211b1["Art. 211 bis 1 CPF<br/>Acceso Ilicito a Sistemas Protegidos"]
        A211b2["Art. 211 bis 2 CPF<br/>Modificacion o Destruccion Dolosa"]
        A211b3["Art. 211 bis 3 CPF<br/>Intrusion en Sistemas Publicos / TecNM"]
        A211b7["Art. 211 bis 7 CPF<br/>Empleo de Malware y Herramientas Ilentas"]
    end

    subgraph CPC ["CODIGO PENAL DE COAHUILA DE ZARAGOZA"]
        AC297["Art. 297 CPC<br/>Intrusion en Equipos y Sistemas de Computo"]
        AC298["Art. 298 CPC<br/>Alteracion o Inutilizacion de Registros"]
        AC300["Art. 300 CPC<br/>Sustraccion Ilicita de Bases de Datos"]
    end

    CPF <-->|"Concurrencia de Fueros Penal Federal y Comun"| CPC""",

    "TLI12_Matriz_Mitigacion_Tecnica_Multidisciplinaria.mmd": """flowchart LR
    DEL["AMENAZA Y TIPO PENAL<br/>(CPF 211 bis / CPC 297)"]
    
    subgraph RC_SEC ["CAPA DE RED (RC)"]
        RC1["Port Security Capa 2<br/>Sticky MAC & Violation Shutdown"]
        RC2["Banner MOTD de Advertencia Legal"]
        RC3["VLANs y Aislamiento VLSM"]
    end

    subgraph FBD_SEC ["CAPA DE BASE DE DATOS (FBD)"]
        FBD1["Hashing Argon2id / bcrypt<br/>Cero Texto Claro"]
        FBD2["EntidadBase: Baja Logica Simbolica"]
        FBD3["Bitacoras Inmutables<br/>auditoria_transaccion"]
    end

    subgraph AMSI_SEC ["CAPA DE APLICACION (AMSI)"]
        AMSI1["Autenticacion 2FA (TOTP)"]
        AMSI2["Control de Acceso RBAC"]
        AMSI3["Tokens JWT con Timeout"]
    end

    DEL --> RC_SEC
    DEL --> FBD_SEC
    DEL --> AMSI_SEC""",

    "TLI13_Secuencia_Cadena_Custodia_Evidencia_Digital.mmd": """sequenceDiagram
    autonumber
    actor Atacante as Sujeto Activo (Intruso)
    participant Switch as Switch Capa 2 (Port Security)
    participant SGBD as Base de Datos (100 Tablas)
    participant Perito as Perito en Informatica Forense
    participant MP as Agente del Ministerio Publico (FGR/FGE)

    Atacante->>Switch: Conecta interfaz con MAC no autorizada en SITE
    Switch->>Switch: Dispara violacion: SHUTDOWN del puerto
    Switch->>Switch: Registra Syslog con MAC, puerto y timestamp
    
    Atacante->>SGBD: Intenta inyeccion SQL o fuerza bruta de login
    SGBD->>SGBD: INSERT INTO bitacora_acceso (resultado='BLOQUEADO', ip_origen, motivo)
    SGBD->>SGBD: Bloquea cuenta en tabla bloqueo_cuenta
    
    Perito->>Switch: Extraccion controlada de logs de auditoria
    Perito->>SGBD: Exportacion forense de bitacora_acceso y auditoria_transaccion
    Perito->>Perito: Genera Hash SHA-256 del archivo de volcado
    Perito->>MP: Entrega Registro de Cadena de Custodia (Art. 227-228 CNPP)
    MP->>MP: Incorpora indicios a la Carpeta de Investigacion Ministerial"""
}

for fname, content in diagrams.items():
    fpath = os.path.join('TLI/diagramas/mmd', fname)
    with open(fpath, 'w', encoding='utf-8') as f:
        f.write(content)
    print(f"Created: {fpath}")

print("ALL MERMAID MMD FILES CREATED SUCCESSFULLY!")
