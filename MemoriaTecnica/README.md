# Memoria Técnica Consolidada — *Book Tracker*

> **Proyecto Integrador V** · Tecnológico Nacional de México / Instituto Tecnológico Superior de Monclova  
> **Asignaturas:** AMSI (`IFE-1005`) · FBD (`AEF-1031`) · RC (`IFD-1020`) · TLI (`IFR-1024`)  
> **Autores:** Cesar Alexis De Luna Jiménez (`24050023`) · Gabriela Natalia De León Alvarez (`24050024`)

📑 **Documento oficial:** [Memoria_Tecnica_Book_Tracker.pdf](./Memoria_Tecnica_Book_Tracker.pdf) (262 páginas, con marcadores, índice general y numeración global).

## Estructura (sección 5 de la guía del proyecto)

| Parte | Contenido | Fuente |
|---|---|---|
| Portada | Logotipos, título, integrantes con número de control, los 4 docentes y fecha | `scripts/build_memoria.py` |
| Resumen ejecutivo / Abstract | Español e inglés | [fuentes/00_Resumen_Ejecutivo.md](./fuentes/00_Resumen_Ejecutivo.md) |
| Capítulo I | 1.1 Diagnóstico · 1.2 Justificación · 1.3 Objetivos · 1.4 Matriz de deslinde y Tabla 1.4.1 (100 tablas) | [fuentes/01_Capitulo_I_Fundamentacion.md](./fuentes/01_Capitulo_I_Fundamentacion.md) |
| Capítulo II (AMSI) | 2.1 a 2.7 | [AMSI/](../AMSI/) 1.1 a 1.4 |
| Capítulo III (FBD) | 3.1 a 3.5, figuras E-R y diccionario de las 100 tablas | [FBD/](../FBD/) 2.1 a 2.4 y el diccionario `.xlsx` |
| Capítulo IV (RC) | 4.1 a 4.5 | [RC/](../RC/) |
| Capítulo V (FBD) | 5.1 SQL Server · 5.2 PostgreSQL · 5.3 Dictamen comparativo y *hot-swap* · 5.4 Pruebas de credenciales | [fuentes/05_Capitulo_V_Implementacion_MultiSGBD.md](./fuentes/05_Capitulo_V_Implementacion_MultiSGBD.md) |
| Capítulo VI (TLI) | 6.1 a 6.6 | [TLI/](../TLI/) |
| Capítulo VII | Cumplimiento de objetivos, conclusiones, limitaciones y trabajo a futuro | [fuentes/07_Capitulo_VII_Conclusiones.md](./fuentes/07_Capitulo_VII_Conclusiones.md) |
| Capítulo VIII | Referencias en formato APA 7 | [fuentes/08_Capitulo_VIII_Referencias.md](./fuentes/08_Capitulo_VIII_Referencias.md) |
| Anexo A | Scripts `.sql` de ambos motores **adjuntos al PDF** con su huella SHA-256 | [fuentes/09_Anexo_A_Scripts.md](./fuentes/09_Anexo_A_Scripts.md) |
| Anexo B | Simulación `.pkt` y configuraciones **adjuntas al PDF** | [fuentes/10_Anexo_B_Simulacion.md](./fuentes/10_Anexo_B_Simulacion.md) |
| Anexo C | Manual de instalación y puesta a punto | [App/MANUAL_INSTALACION_Y_DEMO.md](../App/MANUAL_INSTALACION_Y_DEMO.md) |

Los archivos adjuntos (Anexos A y B) se abren desde el panel de adjuntos del lector de PDF (en Adobe Acrobat, el ícono del clip).

## Cómo regenerar el PDF

```powershell
npm install katex@0.16.11            # opcional, para las fórmulas de álgebra relacional
$env:KATEX_DIR = "$PWD\node_modules\katex\dist"
python scripts/build_memoria.py
```

Requiere `pandoc`, Python con `playwright` (Chromium), `pypdf`, `reportlab` y `openpyxl`. Los logotipos de la portada se toman de `MemoriaTecnica/recursos/logo_tecnm.png` y `logo_itsm.png`; si no existen, la portada deja el espacio marcado.
