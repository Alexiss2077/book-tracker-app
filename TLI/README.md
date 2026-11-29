# Fase 4: Taller de Legislación Informática (TLI)

> **Asignatura:** `IFR-1024` — Taller de Legislación Informática  
> **Docente Titular:** M.C. Carmina González Escobedo  
> **Proyecto:** *Book Tracker* — Plataforma Integral de Gestión de Lectura, Biblioteca Personal Física y Digital, Registro de Hábitos, Analítica Lectora y Comunidad Social  
> **Autores:**  
> • **Cesar Alexis De Luna Jiménez** (Estudiante A · Submódulos A1–A9 · 50 tablas · Control: `24050023`)  
> • **Gabriela Natalia De León Alvarez** (Estudiante B · Submódulos B1–B9 · 50 tablas · Control: `24050024`)  
> **Carrera:** Ingeniería Informática — V / VI Semestre · TecNM / Instituto Tecnológico Superior de Monclova

> **Actualización normativa (noviembre de 2026):** las secciones 6.1 y 6.2 citan la **Ley Federal de Protección de Datos Personales en Posesión de los Particulares publicada en el DOF el 20 de marzo de 2025**, que abrogó la de 2010, con su nueva numeración de artículos (principios Arts. 5–13, consentimiento Arts. 7–8, aviso Arts. 14–16, seguridad Arts. 18–20, ARCO Arts. 22–31, infracciones Arts. 58–59). La autoridad garante es la **Secretaría Anticorrupción y Buen Gobierno**, que asumió las funciones del INAI.

---

## 📌 Matriz de Cumplimiento contra Rúbrica Oficial TecNM (Criterios 4.1 a 4.4)

A continuación se presenta la correspondencia analítica entre los estándares exigidos por el **Instrumento de Evaluación Integral por Competencias del TecNM** para la asignatura de **Taller de Legislación Informática (IFR-1024)** en su nivel máximo de desempeño (**Excelente - 100%**) y los entregables desarrollados en esta carpeta:

| Criterio y Ponderación | Descriptor de Nivel Excelente (Rúbrica TecNM) | Entregable Oficial en el Repositorio | Estado de Cumplimiento |
| :--- | :--- | :--- | :---: |
| **4.1 Protección de Datos Personales y Fundamentación Constitucional**<br>`(25%)` | • Inventario exhaustivo de datos personales y sensibles recabados en la base de datos.<br>• Redacción impecable del Aviso de Privacidad Integral conforme a la LFPDPPP y análisis del Art. 16 Constitucional.<br>• Dictamen técnico-jurídico que valida la encriptación de contraseñas como cumplimiento obligatorio del Principio de Seguridad. | • 📄 [6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.md](./6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.md)<br>• 📄 [6.2_Justificacion_Tecnico_Legal_Criptografia.md](./6.2_Justificacion_Tecnico_Legal_Criptografia.md)<br>• Cruce con tablas `usuario`, `perfil_usuario`, `solicitud_arco`, `version_aviso_privacidad` y `consentimiento_privacidad`. | **100% Excelente**<br>*(Mapeo campo a campo con las 100 tablas y fundamentación en LFPDPPP y Art. 16)* |
| **4.2 Contratación Informática y Acuerdos de Nivel de Servicio**<br>`(25%)` | • Redacción formal de un Contrato de Desarrollo de Software a medida (partes, objeto, entregables, propiedad de BD, confidencialidad/NDA, SLAs, cesión de derechos patrimoniales y penalizaciones).<br>• Términos de Licencia / EULA para el usuario final (Contrato SaaS). | • 📄 [6.3_Contrato_Desarrollo_Software_y_SLA.md](./6.3_Contrato_Desarrollo_Software_y_SLA.md)<br>• 📄 [6.4_Terminos_Condiciones_y_EULA_SaaS.md](./6.4_Terminos_Condiciones_y_EULA_SaaS.md)<br>• SLA con métricas cuantificables (99.9% uptime, RTO $\le$ 2h, RPO $\le$ 15m) y penalizaciones escalonadas. | **100% Excelente**<br>*(Estructura contractual bilateral completa, cláusula NDA corporativa y EULA/SaaS para usuarios)* |
| **4.3 Propiedad Intelectual, Derechos de Autor y Licenciamiento de TI**<br>`(25%)` | • Expediente formal simulado de registro de obra de software ante el INDAUTOR (delimitando código fuente y base de datos).<br>• Estudio comparativo y dictamen jurídico del licenciamiento comercial de SQL Server frente a las licencias de código abierto del SGBD libre (PostgreSQL/GPL MariaDB). | • 📄 [6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.md](./6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.md)<br>• Formato oficial INDAUTOR RPDA-01 simulado, deslinde de Derechos Morales vs. Patrimoniales (Art. 101-110 LFDA) y estudio TCO / legal Multi-SGBD. | **100% Excelente**<br>*(Expediente administrativo completo y análisis riguroso de propiedad intelectual de código y BD)* |
| **4.4 Delitos Informáticos y Matriz de Mitigación Técnica**<br>`(25%)` | • Análisis exhaustivo de los tipos penales previstos en el Código Penal Federal (Arts. 211 bis 1 al bis 7) y normatividad estatal.<br>• Matriz de correlación directa entre los controles técnicos del proyecto (hashing, port security, bitácoras) y la prevención del delito. | • 📄 [6.6_Delitos_Informaticos_y_Matriz_Mitigacion.md](./6.6_Delitos_Informaticos_y_Matriz_Mitigacion.md)<br>• Tipificación federal y del Estado de Coahuila (Arts. 297 a 300) y Matriz de Mitigación Técnica cruzada con Redes (Capa 2), FBD y AMSI. | **100% Excelente**<br>*(Trazabilidad entre controles de seguridad técnica, tipos penales y evidencia forense digital)* |

---

## 🗂️ Estructura del Directorio TLI

```text
TLI/
├── 📘 README.md                                                  # Índice general y matriz de evaluación oficial TLI
├── 📑 TLI_Consolidado_Todos_Los_Entregables.pdf                   # DOCUMENTO UNIFICADO CONSOLIDADO (57 págs · Portada + 6.1 a 6.6)
├── 📑 Capitulo_VI_Gestion_Normativa_Juridica_y_Contractual_TLI.pdf # Memoria técnica consolidada con portada institucional
├── 📄 6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.pdf # PDF individual con diagramas (MD en .md)
├── 📄 6.2_Justificacion_Tecnico_Legal_Criptografia.pdf            # PDF individual con diagramas (MD en .md)
├── 📄 6.3_Contrato_Desarrollo_Software_y_SLA.pdf                  # PDF individual con diagramas (MD en .md)
├── 📄 6.4_Terminos_Condiciones_y_EULA_SaaS.pdf                    # PDF individual con diagramas (MD en .md)
├── 📄 6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.pdf            # PDF individual con diagramas (MD en .md)
├── 📄 6.6_Delitos_Informaticos_y_Matriz_Mitigacion.pdf            # PDF individual con diagramas (MD en .md)
└── 🗂️ diagramas/
    ├── 📁 mmd/                                                   # Código fuente Mermaid original (.mmd · 14 diagramas)
    │   ├── TLI00_Trazabilidad_Multidisciplinaria.mmd
    │   ├── TLI01_Principios_Rectores_LFPDPPP.mmd
    │   ├── TLI02_Distribucion_Datos_Por_Categoria_Legal.mmd
    │   ├── TLI03_Secuencia_Procedimiento_Derechos_ARCO.mmd
    │   ├── TLI04_Comparativa_Algoritmos_Criptograficos.mmd
    │   ├── TLI05_Secuencia_Autenticacion_Criptografica_4Capas.mmd
    │   ├── TLI06_Matriz_Severidad_Incidentes_SLA.mmd
    │   ├── TLI07_Regimen_Licenciamiento_EULA_SaaS.mmd
    │   ├── TLI08_Secuencia_Portabilidad_y_Baja_Logica.mmd
    │   ├── TLI09_Derechos_Morales_vs_Patrimoniales_LFDA.mmd
    │   ├── TLI10_Comparativa_Estrategica_Licenciamiento_SGBD.mmd
    │   ├── TLI11_Tipificacion_Delitos_CPF_y_Coahuila.mmd
    │   ├── TLI12_Matriz_Mitigacion_Tecnica_Multidisciplinaria.mmd
    │   └── TLI13_Secuencia_Cadena_Custodia_Evidencia_Digital.mmd
    └── 📁 png/                                                   # 14 diagramas renderizados en alta resolución (.png)
        ├── TLI00_Trazabilidad_Multidisciplinaria.png
        ├── TLI01_Principios_Rectores_LFPDPPP.png
        ├── TLI02_Distribucion_Datos_Por_Categoria_Legal.png
        ├── TLI03_Secuencia_Procedimiento_Derechos_ARCO.png
        ├── TLI04_Comparativa_Algoritmos_Criptograficos.png
        ├── TLI05_Secuencia_Autenticacion_Criptografica_4Capas.png
        ├── TLI06_Matriz_Severidad_Incidentes_SLA.png
        ├── TLI07_Regimen_Licenciamiento_EULA_SaaS.png
        ├── TLI08_Secuencia_Portabilidad_y_Baja_Logica.png
        ├── TLI09_Derechos_Morales_vs_Patrimoniales_LFDA.png
        ├── TLI10_Comparativa_Estrategica_Licenciamiento_SGBD.png
        ├── TLI11_Tipificacion_Delitos_CPF_y_Coahuila.png
        ├── TLI12_Matriz_Mitigacion_Tecnica_Multidisciplinaria.png
        └── TLI13_Secuencia_Cadena_Custodia_Evidencia_Digital.png
```

Paralelamente, en la carpeta `wordTLI/` se encuentran compilados los documentos en formato Microsoft Word (`.docx`) con **todos los diagramas PNG incrustados formalmente** y listos para edición o impresión institucional:

```text
wordTLI/
├── 📄 6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.docx (con Figuras 6.1.1, 6.1.2, 6.1.3)
├── 📄 6.2_Justificacion_Tecnico_Legal_Criptografia.docx             (con Figuras 6.2.1, 6.2.2)
├── 📄 6.3_Contrato_Desarrollo_Software_y_SLA.docx                   (con Figura 6.3.1)
├── 📄 6.4_Terminos_Condiciones_y_EULA_SaaS.docx                     (con Figuras 6.4.1, 6.4.2)
├── 📄 6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.docx             (con Figuras 6.5.1, 6.5.2)
├── 📄 6.6_Delitos_Informaticos_y_Matriz_Mitigacion.docx             (con Figuras 6.6.1, 6.6.2, 6.6.3)
└── 📑 Capitulo_VI_Gestion_Normativa_Juridica_y_Contractual_TLI.docx  # Documento consolidado con portada y 14 diagramas
```

---

## 🌐 Trazabilidad Multidisciplinaria del Proyecto

La fundamentación jurídica de este capítulo se encuentra conectada técnica y operativamente con las demás materias del proyecto integrador:

```mermaid
flowchart LR
    subgraph TLI ["Taller de Legislación Informática (IFR-1024)"]
        AP["Aviso de Privacidad (LFPDPPP & Art. 16)"]
        CRIP["Dictamen Jurídico Criptografía"]
        CONT["Contrato Software, NDA & SLA"]
        IND["Registro INDAUTOR & Licencias"]
        DEL["Delitos Informáticos (CPF 211 bis)"]
    end

    subgraph FBD ["Fundamentos de Base de Datos (AEF-1031)"]
        T100["Esquema 100 Tablas (BCNF)"]
        SEC_TAB["Tablas Privacidad y ARCO (A5)<br/>solicitud_arco, consentimiento"]
        HASH["Hashing Argon2id / bcrypt<br/>credencial_usuario"]
        AUD["Bitácoras y Baja Lógica<br/>bitacora_acceso, auditoria_transaccion"]
    end

    subgraph AMSI ["Análisis y Modelado (IFE-1005)"]
        CU_LOGIN["CU-A-01: Autenticación 2FA"]
        DIAG_SEC["Diagrama Secuencia Criptográfica"]
        RBAC["Control de Acceso RBAC<br/>rol, permiso, usuario_rol"]
    end

    subgraph RC ["Redes de Computadoras (IFD-1020)"]
        PORTSEC["Port Security en Capa 2<br/>Sticky MAC, Violation Shutdown"]
        VLSM["Segmentación VLSM / VLANs"]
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
    DEL --> MOTD
```

---

## 👥 Resumen del Deslinde de Responsabilidades en el Marco Jurídico (50/50)

Conforme a la metodología institucional del TecNM:

* **Cesar Alexis De Luna Jiménez (Estudiante A · 50% de autoría del sistema):**
  * Responsable de la auditoría jurídica sobre el tratamiento de datos personales de los submódulos A1 a A9 (Cuentas, credenciales, sesiones de usuario, factores 2FA, dispositivos autorizados, solicitudes ARCO, avisos de privacidad y catálogo bibliográfico).
  * Coautor de la memoria técnica de registro de software ante INDAUTOR para el componente de backend de seguridad y catálogo.
  * Formulación de las salvaguardas técnicas y penales relativas a los tipos penales de acceso ilícito (Arts. 211 bis 1 y bis 3 CPF) y controles en switches de Capa 2 (Port Security).

* **Gabriela Natalia De León Alvarez (Estudiante B · 50% de autoría del sistema):**
  * Responsable de la auditoría jurídica sobre el tratamiento de datos personales sensibles de los submódulos B1 a B9 (Hábitos de lectura, reflexiones íntimas, notas personales privadas, reseñas ideológico-filosóficas, mensajes de clubes y métricas biométrico-temporales).
  * Coautora del contrato de desarrollo de software a medida, acuerdos de nivel de servicio (SLA) y términos de licenciamiento para el usuario final (EULA/SaaS).
  * Formulación de la matriz de mitigación contra alteración y destrucción de datos (Arts. 211 bis 2 y bis 7 CPF) y diseño de la cadena de custodia probatoria para bitácoras transaccionales.
