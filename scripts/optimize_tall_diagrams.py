import os
import base64
import requests
from PIL import Image

# Optimized diagram sources for balanced document layout (aspect ratio ~1.3 to 1.8)
optimized = {
    "TLI00_Trazabilidad_Multidisciplinaria.mmd": """flowchart TD
    subgraph TLI ["TALLER DE LEGISLACIÓN INFORMÁTICA (IFR-1024)"]
        AP["Aviso de Privacidad (LFPDPPP & Art. 16)"]
        CRIP["Dictamen Jurídico Criptografía Obligatoria"]
        CONT["Contrato Software, NDA & SLA"]
        IND["Registro INDAUTOR & Licencias Multi-SGBD"]
        DEL["Delitos Informáticos (CPF 211 bis)"]
    end

    subgraph FBD ["FUNDAMENTOS DE BASE DE DATOS (AEF-1031)"]
        T100["Esquema Relacional 100 Tablas (BCNF)"]
        SEC_TAB["Tablas Privacidad y ARCO (A5)"]
        HASH["Hashing Argon2id / bcrypt en credencial_usuario"]
        AUD["Bitácoras y Auditoría (bitacora_acceso, auditoria_transaccion)"]
    end

    subgraph AMSI ["ANÁLISIS Y MODELADO (IFE-1005)"]
        CU_LOGIN["CU-A-01: Autenticación 2FA"]
        DIAG_SEC["Diagrama Secuencia Criptográfica"]
        RBAC["Control de Acceso RBAC (rol, permiso, usuario_rol)"]
    end

    subgraph RC ["REDES DE COMPUTADORAS (IFD-1020)"]
        PORTSEC["Port Security Capa 2 (Sticky MAC, Shutdown)"]
        VLSM["Segmentación VLSM / VLANs Servidores y SITE"]
        MOTD["Banner Legal MOTD de Advertencia Penal"]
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

    "TLI01_Principios_Rectores_LFPDPPP.mmd": """flowchart LR
    subgraph BLOQUE1 ["Garantías de Entrada"]
        P1["1. Licitud<br/>Apego a leyes mexicanas y tratados"] --> P2["2. Consentimiento<br/>Aceptación informada y auditable (A5)"]
        P2 --> P3["3. Información<br/>Aviso de Privacidad Integral"]
        P3 --> P4["4. Calidad<br/>Datos exactos, completos y vigentes"]
    end

    subgraph BLOQUE2 ["Garantías de Tratamiento y Custodia"]
        P5["5. Finalidad<br/>Límites estrictos a los fines pactados"] --> P6["6. Lealtad<br/>Expectativa razonable de privacidad"]
        P6 --> P7["7. Proporcionalidad<br/>Minimización estricta de datos"]
        P7 --> P8["8. Responsabilidad<br/>Rendición de cuentas y auditoría continua"]
    end

    BLOQUE1 ==> BLOQUE2""",

    "TLI10_Comparativa_Estrategica_Licenciamiento_SGBD.mmd": """flowchart TD
    subgraph MS ["MICROSOFT SQL SERVER 2022 (COMERCIAL PROPIETARIO)"]
        direction LR
        MS1["Licenciamiento Per Core obligatorio<br/>Regla de Multiplexación restrictiva"] --- MS2["Costo Elevado (~$14,250 USD / 4 cores)<br/>+ 25% anual Software Assurance"] --- MS3["Riesgo de Auditorías Punitivas BSA<br/>Prohibición de redistribución"]
    end

    subgraph PG ["POSTGRESQL 16 (SOFTWARE LIBRE FOSS ADOPTADO)"]
        direction LR
        PG1["PostgreSQL License permisiva<br/>Cero costo de licencias ($0.00 MXN)"] --- PG2["Aprovechamiento total de hardware<br/>Sin límites de cores, RAM o VMs"] --- PG3["Libertad plena para SaaS comercial<br/>Inmunidad ante auditorías externas"]
    end

    MS -.->|"Vendor Lock-in y Sobrecosto"| DICTAMEN["DICTAMEN ESTRATÉGICO BOOK TRACKER:<br/>Producción General en PostgreSQL 16 (Ahorro del 90% TCO)<br/>+ Compatibilidad Hot-Swap para Clientes Enterprise con Microsoft Agreement"]
    PG ==>|"Máxima Eficiencia y Seguridad Legal"| DICTAMEN""",

    "TLI12_Matriz_Mitigacion_Tecnica_Multidisciplinaria.mmd": """flowchart TD
    AMENAZA["AMENAZAS Y TIPOS PENALES INFORMÁTICOS<br/>(Código Penal Federal Arts. 210, 211, 211 bis 1-7 · Código Penal Coahuila Arts. 297-300)"]

    subgraph CAPAS ["SALVAGUARDAS Y CONTROLES TÉCNICOS MULTIDISCIPLINARIOS"]
        subgraph RC_SEC ["CAPA DE RED (RC)"]
            RC1["Port Security en Capa 2 (Sticky MAC, Shutdown)"]
            RC2["Banner MOTD de Advertencia Penal (Configura Dolo Art. 9 CPF)"]
            RC3["Segmentación Jerárquica VLSM (Aislamiento de VLAN Servidores)"]
        end

        subgraph FBD_SEC ["CAPA DE BASE DE DATOS (FBD)"]
            FBD1["Hashing Irreversible Argon2id / bcrypt (Cero Texto Claro)"]
            FBD2["Baja Lógica Simbólica EntidadBase (Imposibilita Destrucción Física)"]
            FBD3["Bitácoras Inmutables (bitacora_acceso, auditoria_transaccion)"]
        end

        subgraph AMSI_SEC ["CAPA DE APLICACIÓN (AMSI)"]
            AMSI1["Autenticación de Dos Factores (2FA TOTP con Cifrado AES-256)"]
            AMSI2["Control de Acceso Basado en Roles (RBAC en 100 Tablas)"]
            AMSI3["Tokens JWT con Firma Criptográfica y Timeout Corto"]
        end
    end

    AMENAZA ==> RC_SEC
    AMENAZA ==> FBD_SEC
    AMENAZA ==> AMSI_SEC"""
}

for fname, content in optimized.items():
    mmd_p = os.path.join('TLI/diagramas/mmd', fname)
    with open(mmd_p, 'w', encoding='utf-8') as f:
        f.write(content)
        
    png_p = os.path.join('TLI/diagramas/png', fname.replace('.mmd', '.png'))
    b64 = base64.urlsafe_b64encode(content.encode('utf-8')).decode('ascii')
    url = f"https://mermaid.ink/img/{b64}?bgColor=white"
    resp = requests.get(url, timeout=15)
    if resp.status_code == 200:
        with open(png_p, 'wb') as pf:
            pf.write(resp.content)
        img = Image.open(png_p)
        print(f"Re-rendered: {fname} -> {img.size[0]}x{img.size[1]}px")
    else:
        print(f"Error {resp.status_code} on {fname}")
