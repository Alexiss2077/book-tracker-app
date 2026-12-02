# Scripts de Automatización Documental

Esta carpeta contiene los scripts en Python utilizados para generar los diagramas, entregables en PDF/Word y la Memoria Técnica consolidada del proyecto **Book Tracker**.

> **Convención de ejecución:** Todos los scripts están diseñados para ejecutarse desde la **raíz del repositorio** (`python scripts/<nombre_script>.py`).

---

## Inventario de Scripts

| Script | Propósito | Entradas / Salidas Principales | Dependencias |
| :--- | :--- | :--- | :--- |
| [`build_memoria.py`](./build_memoria.py) | Compila la Memoria Técnica consolidada oficial con portada, índice, marcadores, numeración global y Anexos A y B adjuntos. | **Salida:** [`MemoriaTecnica/Memoria_Tecnica_Book_Tracker.pdf`](../MemoriaTecnica/Memoria_Tecnica_Book_Tracker.pdf) | `pandoc`, `playwright` (Chromium), `pypdf`, `reportlab`, `openpyxl` *(opcional: `katex`)* |
| [`build_rc_pdfs.py`](./build_rc_pdfs.py) | Genera los PDFs individuales (`4.1`–`4.5`) y el capítulo consolidado de Redes de Computadoras. | **Entrada:** `RC/4.*.md`<br>**Salida:** [`RC/Capitulo_IV_Infraestructura_de_Red_y_Comunicaciones_RC.pdf`](../RC/Capitulo_IV_Infraestructura_de_Red_y_Comunicaciones_RC.pdf) y PDFs individuales | `pandoc`, `playwright` (Chromium), `pypdf` |
| [`generate_mermaid_files.py`](./generate_mermaid_files.py) | Genera los archivos fuente de diagramas Mermaid para TLI. | **Salida:** [`TLI/diagramas/mmd/`](../TLI/diagramas/mmd/) | Biblioteca estándar de Python |
| [`optimize_tall_diagrams.py`](./optimize_tall_diagrams.py) | Optimiza fuentes Mermaid con proporciones muy verticales para mejorar su legibilidad en documentos. | **Salida:** [`TLI/diagramas/mmd/`](../TLI/diagramas/mmd/) y PNGs actualizados | `requests`, `Pillow` |
| [`render_mermaid_to_png.py`](./render_mermaid_to_png.py) | Renderiza los diagramas `.mmd` de TLI a imágenes PNG usando `mermaid.ink`. | **Entrada:** [`TLI/diagramas/mmd/`](../TLI/diagramas/mmd/)<br>**Salida:** [`TLI/diagramas/png/`](../TLI/diagramas/png/) | `requests`, `Pillow` |
| [`build_word_docs.py`](./build_word_docs.py) | Convierte los entregables Markdown de TLI (`6.1`–`6.6`) y el Capítulo VI a formato Word editable. | **Entrada:** `TLI/6.*.md`<br>**Salida:** [`wordTLI/`](../wordTLI/) | `python-docx` |
| [`build_word_docs_with_images.py`](./build_word_docs_with_images.py) | Versión extendida que convierte los documentos de TLI a Word incrustando los diagramas PNG correspondientes. | **Entrada:** `TLI/6.*.md` y `TLI/diagramas/png/`<br>**Salida:** [`wordTLI/`](../wordTLI/) | `python-docx`, `Pillow` |
| [`merge_all_tli_pdfs.py`](./merge_all_tli_pdfs.py) | Une la portada/introducción del Capítulo VI con los PDFs `6.1`–`6.6` en un único archivo con marcadores. | **Entrada:** `TLI/*.pdf`<br>**Salida:** [`TLI/TLI_Consolidado_Todos_Los_Entregables.pdf`](../TLI/TLI_Consolidado_Todos_Los_Entregables.pdf) | `pypdf` |

---

## Flujos Comunes

### Regenerar la Memoria Técnica completa
```powershell
python scripts/build_memoria.py
```

### Regenerar los PDFs de Redes de Computadoras (RC)
```powershell
python scripts/build_rc_pdfs.py
```

### Regenerar diagramas y consolidado de TLI
```powershell
python scripts/generate_mermaid_files.py
python scripts/render_mermaid_to_png.py
python scripts/build_word_docs_with_images.py
python scripts/merge_all_tli_pdfs.py
```
