"""Compila la Memoria Técnica consolidada del Proyecto Integrador (Book Tracker).

Uso (desde la raíz del repositorio):
    python scripts/build_memoria.py

Requisitos: pandoc, Python con `playwright` (Chromium), `pypdf`, `reportlab` y `openpyxl`.
Opcional: KaTeX para las fórmulas de álgebra relacional (`npm install katex` y la variable
de entorno KATEX_DIR apuntando a node_modules/katex/dist). Sin KaTeX las fórmulas quedan en TeX.
Opcional: logotipos en MemoriaTecnica/recursos/logo_tecnm.png y logo_itsm.png para la portada.

Salida: MemoriaTecnica/Memoria_Tecnica_Book_Tracker.pdf
"""
from __future__ import annotations

import hashlib
import html
import io
import os
import pathlib
import re
import subprocess
import tempfile

import openpyxl
from playwright.sync_api import sync_playwright
from pypdf import PdfReader, PdfWriter
from reportlab.lib.colors import Color
from reportlab.pdfgen import canvas

RAIZ = pathlib.Path(__file__).resolve().parent.parent
MT = RAIZ / "MemoriaTecnica"
FUENTES = MT / "fuentes"
TMP = pathlib.Path(tempfile.mkdtemp(prefix="memoria_"))
SALIDA = MT / "Memoria_Tecnica_Book_Tracker.pdf"
KATEX = pathlib.Path(os.environ["KATEX_DIR"]) if os.environ.get("KATEX_DIR") else None

TITULO = "Book Tracker: Plataforma Integral de Gestión de Lectura, Biblioteca Personal Física y Digital, Registro de Hábitos, Analítica Lectora y Comunidad Social"

# --------------------------------------------------------------------------- estilos
CSS = """
@page { size: Letter; margin: 22mm 18mm 20mm 18mm; }
body { font-family: 'DejaVu Sans', Arial, sans-serif; font-size: 10.3pt; line-height: 1.45; color: #1d1d1f; }
h1 { font-size: 18pt; color: #13315c; border-bottom: 3px solid #13315c; padding-bottom: 6px; margin-top: 0; }
h2 { font-size: 13.5pt; color: #13315c; margin-top: 20px; border-bottom: 1px solid #c9d3e0; padding-bottom: 3px; page-break-after: avoid; }
h3 { font-size: 11.5pt; color: #1f4e79; margin-top: 14px; page-break-after: avoid; }
h4 { font-size: 10.5pt; color: #1f4e79; page-break-after: avoid; }
blockquote { margin: 10px 0; padding: 8px 14px; background: #f2f5f9; border-left: 4px solid #1f4e79; color: #333; }
blockquote p { margin: 2px 0; }
table { border-collapse: collapse; width: 100%; margin: 8px 0 14px; font-size: 8.4pt; page-break-inside: auto; }
tr { page-break-inside: avoid; }
th { background: #13315c; color: #fff; text-align: left; padding: 4px 6px; }
th code { background: rgba(255,255,255,.18); color: #fff; }
td { border: 1px solid #c9d3e0; padding: 3px 6px; vertical-align: top; }
tr:nth-child(even) td { background: #f7f9fc; }
code { font-family: 'DejaVu Sans Mono', Consolas, monospace; font-size: 8.6pt; background: #eef1f5; padding: 1px 3px; border-radius: 3px; }
pre { background: #f4f6f8; border: 1px solid #d5dbe3; padding: 8px 10px; font-size: 8.2pt; white-space: pre-wrap; page-break-inside: avoid; }
pre code { background: none; padding: 0; }
img { max-width: 100%; max-height: 200mm; display: block; margin: 8px auto 12px; page-break-inside: avoid; }
hr { border: 0; border-top: 1px solid #c9d3e0; margin: 12px 0; }
.capturas { display: grid; grid-template-columns: 1fr 1fr; gap: 4mm 5mm; } .capturas figure { margin: 0; page-break-inside: avoid; } .capturas img { width: 100%; max-height: none; margin: 0; border: 1px solid #c9d3e0; } .capturas figcaption { font-size: 8pt; color: #333; margin-top: 1.5mm; line-height: 1.3; }
.refs p { padding-left: 1.27cm; text-indent: -1.27cm; margin: 0 0 8px; word-break: break-word; }
.math.display { display: block; margin: 6px 0; font-size: 9pt; } .math.display .katex-display { margin: 0; overflow: visible; } .math.display { text-align: left; padding-left: 4mm; text-indent: -4mm; line-height: 1.9; } .math.display .katex { font-size: 1.05em; }
"""

PIE = ("<div style='font-size:7.5pt;color:#666;width:100%;padding:0 18mm;display:flex;justify-content:space-between;'>"
       "<span>Book Tracker · Memoria Técnica del Proyecto Integrador · TecNM / ITS Monclova</span>"
       "<span>{seccion}</span></div>")


def _katex_tags() -> str:
    if not KATEX:
        return ""
    css = (KATEX / "katex.min.css").as_uri()
    js = (KATEX / "katex.min.js").as_uri()
    return (f"<link rel='stylesheet' href='{css}'><script src='{js}'></script>"
            "<script>document.addEventListener('DOMContentLoaded',()=>{document.querySelectorAll('.math').forEach(e=>{"
            "try{katex.render(e.textContent,e,{displayMode:false,throwOnError:false});}catch(x){}});"
            "document.fonts.ready.then(()=>{document.querySelectorAll('.math.display').forEach(e=>{"
            "let w=0;e.querySelectorAll('.katex-html .base').forEach(x=>{w=Math.max(w,x.getBoundingClientRect().width);});"
            "const r=640/w;if(w>0&&r<1){e.style.zoom=Math.max(r,0.55).toFixed(3);}});document.body.dataset.listo='1';});});</script>")


def pagina(cuerpo: str, base: pathlib.Path, css_extra: str = "") -> str:
    return (f"<!doctype html><html lang='es'><head><meta charset='utf-8'><base href='{base.as_uri()}/'>"
            f"<style>{CSS}{css_extra}</style>{_katex_tags()}</head><body>{cuerpo}</body></html>")


def md_a_html(md: pathlib.Path | str, texto: str | None = None) -> str:
    args = ["pandoc", "-f", "gfm+tex_math_dollars", "-t", "html5", "--katex"]
    if texto is None:
        args.append(str(md))
    r = subprocess.run(args, input=texto, check=True, capture_output=True, text=True)
    cuerpo = r.stdout
    # pandoc --katex agrega sus propias etiquetas solo en modo standalone; aquí no hay nada que quitar
    return cuerpo


class Impresor:
    def __init__(self, page):
        self.page = page
        self.n = 0

    def pdf(self, html_doc: str, nombre: str, seccion: str = "", pie: bool = True, horizontal: bool = False) -> pathlib.Path:
        self.n += 1
        f = TMP / f"{self.n:03d}_{nombre}.html"
        f.write_text(html_doc, encoding="utf-8")
        self.page.goto(f.as_uri(), wait_until="load")
        if KATEX and "class=\"math" in html_doc:
            self.page.wait_for_function("document.body.dataset.listo === '1'", timeout=20000)
        destino = TMP / f"{self.n:03d}_{nombre}.pdf"
        opciones = dict(path=str(destino), format="Letter", print_background=True,
                        prefer_css_page_size=not horizontal, landscape=horizontal)
        if pie:
            opciones.update(display_header_footer=True, header_template="<span></span>",
                            footer_template=PIE.format(seccion=html.escape(seccion)))
        self.page.pdf(**opciones)
        return destino


# --------------------------------------------------------------------------- contenido generado
def portada_html() -> str:
    def logo(nombre: str, texto: str) -> str:
        p = MT / "recursos" / nombre
        if p.exists():
            return f"<img src='{p.as_uri()}' style='height:30mm;max-width:60mm;object-fit:contain;margin:0'>"
        return (f"<div style='height:30mm;width:48mm;border:1.5px dashed #9aa9bd;color:#7a889b;font-size:8pt;"
                f"display:flex;align-items:center;justify-content:center;text-align:center'>{texto}</div>")

    return f"""<!doctype html><html lang='es'><head><meta charset='utf-8'><style>
@page {{ size: Letter; margin: 0; }}
body {{ margin:0; font-family:'DejaVu Sans',Arial,sans-serif; color:#1d1d1f; }}
.p {{ height:279mm; box-sizing:border-box; padding:20mm 22mm 18mm; display:flex; flex-direction:column; }}
.logos {{ display:flex; justify-content:space-between; align-items:center; }}
.inst {{ text-align:center; color:#13315c; font-weight:bold; font-size:12.5pt; line-height:1.55; margin-top:6mm; }}
.inst span {{ font-weight:normal; font-size:11pt; color:#333; }}
.band {{ margin:12mm 0 8mm; border-top:4px solid #13315c; border-bottom:4px solid #13315c; padding:9mm 4mm; text-align:center; }}
.band .k {{ font-size:11pt; letter-spacing:3px; color:#1f4e79; }}
.band h1 {{ font-size:30pt; color:#13315c; margin:4mm 0 3mm; }}
.band .t {{ font-size:12pt; color:#333; line-height:1.45; }}
table {{ width:100%; border-collapse:collapse; font-size:10pt; margin-top:4mm; }}
td {{ padding:2.2mm 3mm; vertical-align:top; border-bottom:1px solid #d7dee8; }}
td.h {{ color:#13315c; font-weight:bold; width:34%; }}
.fecha {{ margin-top:auto; text-align:center; font-size:10.5pt; color:#333; }}
</style></head><body><div class='p'>
<div class='logos'>{logo('logo_tecnm.png', 'Logotipo<br>TecNM')}{logo('logo_itsm.png', 'Logotipo<br>ITS Monclova')}</div>
<div class='inst'>TECNOLÓGICO NACIONAL DE MÉXICO<br>Instituto Tecnológico Superior de Monclova<br>
<span>Ingeniería Informática · V Semestre</span></div>
<div class='band'><div class='k'>MEMORIA TÉCNICA · PROYECTO INTEGRADOR</div><h1>BOOK TRACKER</h1>
<div class='t'>Plataforma Integral de Gestión de Lectura, Biblioteca Personal<br>
Física y Digital, Registro de Hábitos, Analítica Lectora<br>y Comunidad Social</div></div>
<table>
<tr><td class='h'>Integrantes</td><td>Cesar Alexis De Luna Jiménez · No. de control 24050023 (Estudiante A)<br>
Gabriela Natalia De León Alvarez · No. de control 24050024 (Estudiante B)</td></tr>
<tr><td class='h'>Análisis y Modelado de Sistemas de Información (IFE-1005)</td><td>Ing. Mayela del C. Valadez Zamarrón</td></tr>
<tr><td class='h'>Fundamentos de Base de Datos (AEF-1031)</td><td>M.C. Rubén M. Riojas Rodríguez</td></tr>
<tr><td class='h'>Redes de Computadoras (IFD-1020)</td><td>Ing. Javier Martínez Campos</td></tr>
<tr><td class='h'>Taller de Legislación Informática (IFR-1024)</td><td>M.C. Carmina González Escobedo</td></tr>
</table>
<div class='fecha'>Monclova, Coahuila de Zaragoza · Noviembre de 2026</div>
</div></body></html>"""


def divisor_html(numero: str, titulo: str, asignatura: str, filas: list[tuple[str, str]]) -> str:
    tabla = "".join(f"<tr><td>{html.escape(a)}</td><td>{b}</td></tr>" for a, b in filas)
    cuerpo = f"""<div style='height:225mm;display:flex;flex-direction:column;justify-content:center'>
<div style='font-size:13pt;letter-spacing:4px;color:#1f4e79'>{numero}</div>
<h1 style='font-size:26pt;border:0;margin:4mm 0 2mm'>{html.escape(titulo)}</h1>
<div style='font-size:11pt;color:#444;margin-bottom:10mm'>{html.escape(asignatura)}</div>
<table><tr><th style='width:42%'>Sección de la memoria</th><th>Documento que la desarrolla</th></tr>{tabla}</table></div>"""
    return pagina(cuerpo, MT)


def tabla_1_4_1() -> str:
    wb = openpyxl.load_workbook(RAIZ / "FBD/2.3_Diccionario_de_Datos_100_Tablas.xlsx", read_only=True, data_only=True)
    filas = [r for r in wb["Resumen"].iter_rows(min_row=5, values_only=True) if r[0] and str(r[0]).isdigit()]
    out = ["**Tabla 1.4.1.** Lista nominal de las 100 tablas.\n",
           "| # | Tabla | Autor | Submódulo | Tipo | Datos (LFPDPPP) | Campos | FK de negocio |",
           "|---|---|---|---|---|---|---|---|"]
    for r in filas:
        autor = "A · De Luna" if "Estudiante A" in r[2] else "B · De León"
        out.append(f"| {r[0]} | `{r[1]}` | {autor} | {r[3]} | {r[4]} | {r[5]} | {r[6]} | {r[7]} |")
    return "\n".join(out)


BASE = {"descripcion", "creado_por", "fecha_creacion", "modificado_por", "fecha_modificacion", "eliminado_por", "fecha_eliminacion", "estatus"}


def diccionario_html() -> str:
    wb = openpyxl.load_workbook(RAIZ / "FBD/2.3_Diccionario_de_Datos_100_Tablas.xlsx", read_only=True, data_only=True)
    resumen = [r for r in wb["Resumen"].iter_rows(min_row=5, values_only=True) if r[0] and str(r[0]).isdigit()]
    partes = ["<h1>3.4 Diccionario de Datos Estructurado</h1>",
              "<p>Ficha técnica de las 100 tablas, tomada del libro oficial <code>FBD/2.3_Diccionario_de_Datos_100_Tablas.xlsx</code> "
              "(1,339 campos). Cada ficha indica el autor responsable, el submódulo, el tipo de tabla, la clasificación de datos personales "
              "según la LFPDPPP y la descripción operativa; cada campo, sus tipos en ambos motores, longitud, nulabilidad, restricciones y "
              "descripción. Las 8 columnas de auditoría y baja lógica de <code>EntidadBase</code> son iguales en todas las tablas: se describen una vez en la primera ficha y se omiten en las demás.</p>"]
    base = None
    for r in resumen:
        num, tabla = r[0], r[1]
        ws = wb[tabla]
        filas = list(ws.iter_rows(values_only=True))
        desc = next((f[2] for f in filas[:12] if f[0] == "Descripción operativa del negocio"), "") or ""
        inicio = next(i for i, f in enumerate(filas) if f[0] == "#" and f[1] == "Campo") + 1
        campos = [f for f in filas[inicio:] if f[0] and str(f[0]).isdigit()]
        if base is None:
            base = [f for f in campos if f[1] in BASE]
        campos = [f for f in campos if f[1] not in BASE]
        partes.append(
            f"<div class='ficha'><div class='fh'><b>#{int(num):03d} · <code>{tabla}</code></b>"
            f"<span>{html.escape(r[2])} · {r[3]} · {r[4]} · {r[5]} · {r[6]} campos (8 de EntidadBase) · {r[7]} FK de negocio</span></div>"
            f"<div class='fd'>{html.escape(str(desc))}</div><table><tr><th>#</th><th>Campo</th><th>SQL Server</th><th>PostgreSQL</th>"
            "<th>Long.</th><th>Nulo</th><th>PK</th><th>FK → tabla</th><th>UQ</th><th>CHECK</th><th>Defecto</th><th>Dato</th><th>Descripción</th></tr>")
        for f in campos:
            v = ["" if c is None else html.escape(str(c)) for c in f[:14]]
            fk = v[8] if v[7] == "Sí" else ""
            partes.append(f"<tr><td>{v[0]}</td><td><code>{v[1]}</code></td><td>{v[2]}</td><td>{v[3]}</td><td>{v[4]}</td><td>{v[5]}</td>"
                          f"<td>{v[6]}</td><td>{fk}</td><td>{v[9]}</td><td class='ck'>{v[10]}</td><td>{v[11]}</td><td>{v[12]}</td><td>{v[13]}</td></tr>")
        partes.append("</table></div>")
    comun = ["<div class='ficha'><div class='fh'><b>Columnas comunes <code>EntidadBase</code></b><span>Presentes en las 100 tablas; "
             "en las fichas siguientes se omiten para no repetirlas</span></div><table><tr><th>Campo</th><th>SQL Server</th><th>PostgreSQL</th>"
             "<th>Nulo</th><th>FK → tabla</th><th>CHECK</th><th>Defecto</th><th>Descripción</th></tr>"]
    for f in base or []:
        v = ["" if c is None else html.escape(str(c)) for c in f[:14]]
        comun.append(f"<tr><td><code>{v[1]}</code></td><td>{v[2]}</td><td>{v[3]}</td><td>{v[5]}</td><td>{v[8] if v[7] == 'Sí' else ''}</td>"
                     f"<td class='ck'>{v[10]}</td><td>{v[11]}</td><td>{v[13]}</td></tr>")
    comun.append("</table></div>")
    partes.insert(2, "".join(comun))
    extra = """
@page { size: Letter landscape; margin: 14mm 12mm 16mm 12mm; }
table { font-size: 6.6pt; margin: 2px 0 0; } td, th { padding: 1.5px 3px; } th { font-size: 6.4pt; }
code { font-size: 6.6pt; padding: 0; background: none; }
.ficha { margin: 0 0 9px; } .fh { display:flex; justify-content:space-between; background:#e8eef7; padding:3px 6px; font-size:8pt; border-left:4px solid #13315c; page-break-after: avoid; }
.fh span { color:#333; font-size:7.4pt; } .fh code { font-size:8pt; } .fd { font-size:7.2pt; color:#333; padding:2px 6px 3px; page-break-after: avoid; }
td.ck { max-width: 42mm; word-break: break-word; }
"""
    return pagina("".join(partes), MT, extra)


def reducida(png: pathlib.Path, lado: int = 4200) -> pathlib.Path:
    """Copia reducida de una imagen muy grande (las figuras E-R miden hasta 8000 px)."""
    from PIL import Image
    im = Image.open(png)
    if max(im.size) <= lado:
        return png
    im.thumbnail((lado, lado), Image.LANCZOS)
    destino = TMP / png.name
    im.save(destino, optimize=True)
    return destino


def figuras_er_html() -> str:
    figs = [("ER_General_Completo_100_Tablas.png", "Diagrama E-R general con las 100 tablas y sus 132 relaciones de negocio"),
            ("ER00_Mapa_General_Dominios_y_Jerarquias_EER.png", "ER00 · Mapa general de dominios, herencia EntidadBase y jerarquías"),
            ("ER01_A1_A5_Seguridad_RBAC_Privacidad_ARCO.png", "ER01 · Estudiante A, A1–A5: seguridad, RBAC, privacidad y ARCO"),
            ("ER02_A6_A9_Catalogo_Biblioteca_Copias_Importacion.png", "ER02 · Estudiante A, A6–A9: catálogo, biblioteca, copias e importación"),
            ("ER03_B1_B3_Sesiones_Notas_Resenas.png", "ER03 · Estudiante B, B1–B3: sesiones, notas y reseñas"),
            ("ER04_B4_B6_Metas_Habitos_Notificaciones_Logros.png", "ER04 · Estudiante B, B4–B6: metas, hábitos, notificaciones y logros"),
            ("ER05_B7_B9_Estadisticas_Clubes_Social_Auditoria.png", "ER05 · Estudiante B, B7–B9: estadísticas, clubes, social y auditoría")]
    partes = []
    for i, (f, t) in enumerate(figs):
        salto = "page-break-before:always;" if i else ""
        partes.append(f"<div style='{salto}height:178mm;display:flex;flex-direction:column;justify-content:center'>"
                      f"<img src='{reducida(RAIZ / 'FBD/diagramas/png' / f).as_uri()}' style='max-height:165mm;max-width:100%;margin:0 auto'>"
                      f"<p style='text-align:center;font-size:9pt;color:#333;margin:4mm 0 0'><b>Figura 3.1.{i + 1}.</b> {t}</p></div>")
    extra = "@page { size: Letter landscape; margin: 12mm; }"
    return pagina("<h2 style='margin-top:0'>3.1 Familia de diagramas Entidad-Relación extendido</h2>" + "".join(partes), MT, extra)


def tabla_hashes(archivos: list[tuple[str, pathlib.Path]], titulo: str) -> str:
    out = [f"**{titulo}**\n", "| Archivo adjunto | Tamaño | SHA-256 |", "|---|---|---|"]
    for nombre, p in archivos:
        d = p.read_bytes()
        out.append(f"| `{nombre}` | {len(d) / 1024:,.1f} KB | `{hashlib.sha256(d).hexdigest()}` |")
    return "\n".join(out)


# --------------------------------------------------------------------------- utilidades PDF
def buscar_pagina(pdf: pathlib.Path, clave: str | None) -> int:
    if not clave:
        return 0
    r = PdfReader(str(pdf))
    for i, p in enumerate(r.pages):
        if clave in (p.extract_text() or ""):
            return i
    print(f"  aviso: no se encontró '{clave}' en {pdf.name}; se usa la primera página")
    return 0


def sello_numero(ancho: float, alto: float, numero: int) -> PdfReader:
    buf = io.BytesIO()
    c = canvas.Canvas(buf, pagesize=(ancho, alto))
    c.setFillColor(Color(0.35, 0.4, 0.47))
    c.setFont("Helvetica", 7.5)
    c.drawRightString(ancho - 22, alto - 16, f"Memoria Técnica · Pág. {numero}")
    c.save()
    buf.seek(0)
    return PdfReader(buf)


def main() -> None:
    AMSI = RAIZ / "AMSI"
    amsi = [AMSI / "1.1_Ingenieria_de_Requisitos.pdf",
            AMSI / "1.2 Modelado del Negocio y Casos de Uso.pdf",
            AMSI / "1.3 Modelado de Interacción y Secuencia Criptográfica.pdf",
            AMSI / "1.4 Diagrama General de Clases, Componentes, Despliegue y Prototipos.pdf"]
    tli = sorted((RAIZ / "TLI").glob("6.[1-6]_*.pdf"))
    scripts_sql = sorted((RAIZ / "FBD/scripts").glob("*/*"))
    configs = sorted((RAIZ / "RC/configuraciones").glob("*.txt"))
    pkt = RAIZ / "RC/BookTracker_Red_Corporativa.pkt"

    with sync_playwright() as p:
        nav = p.chromium.launch()
        imp = Impresor(nav.new_page())

        # Cada elemento: (pdf, título para marcador, nivel, saltar primera página, [(sección índice, clave de búsqueda)])
        docs: list[dict] = []

        def agrega(pdf, marcador, nivel=1, desde=0, indice=None):
            docs.append(dict(pdf=pdf, marcador=marcador, nivel=nivel, desde=desde, indice=indice or []))

        agrega(imp.pdf(portada_html(), "portada", pie=False), "Portada", 0)
        agrega(imp.pdf(pagina(md_a_html(FUENTES / "00_Resumen_Ejecutivo.md"), FUENTES), "resumen", "Resumen ejecutivo"),
               "Resumen ejecutivo / Abstract", 0, indice=[("Resumen ejecutivo", None), ("Abstract", "Abstract")])
        docs.append(dict(indice_general=True))

        # Capítulo I
        md1 = (FUENTES / "01_Capitulo_I_Fundamentacion.md").read_text(encoding="utf-8").replace("<!-- TABLA_1_4_1 -->", tabla_1_4_1())
        cap1 = imp.pdf(pagina(md_a_html(None, md1), FUENTES), "cap1", "Capítulo I · Fundamentación")
        agrega(cap1, "Capítulo I: Fundamentación y Descripción del Entorno", 0, indice=[
            ("CAPÍTULO I: FUNDAMENTACIÓN Y DESCRIPCIÓN DEL ENTORNO", None),
            ("1.1 Diagnóstico de la organización o problemática elegida", "1.1 Diagnóstico"),
            ("1.2 Justificación técnica, operativa y económica", "1.2 Justificación técnica"),
            ("1.3 Objetivo general y objetivos específicos", "1.3 Objetivo general"),
            ("1.4 Matriz de deslinde y distribución de módulos por integrante", "1.4 Matriz de deslinde")])

        # Capítulo II
        agrega(imp.pdf(divisor_html("CAPÍTULO II", "Análisis y Modelado del Sistema de Información", "Análisis y Modelado de Sistemas de Información (IFE-1005)", [
            ("2.1 Catálogo de requerimientos funcionales y no funcionales", "AMSI 1.1 · Ingeniería de Requisitos (85 RF y 30 RNF)"),
            ("2.2 Diagramas de casos de uso y especificaciones expandidas", "AMSI 1.2 · Modelado del Negocio y Casos de Uso"),
            ("2.3 Especificación del flujo de autenticación segura (Login)", "AMSI 1.2 · CU-A-01 Autenticación y Control de Sesión"),
            ("2.4 Diagramas de secuencia transaccionales y criptográficos", "AMSI 1.3 · Modelado de Interacción y Secuencia Criptográfica"),
            ("2.5 Diagrama general de clases y paquetes", "AMSI 1.4 · sección 2"),
            ("2.6 Modelo de componentes y arquitectura de despliegue", "AMSI 1.4 · secciones 3 y 4"),
            ("2.7 Prototipos de interfaces de usuario", "AMSI 1.4 · sección 5")]), "div2", pie=False),
            "Capítulo II: Análisis y Modelado del Sistema (AMSI)", 0, indice=[("CAPÍTULO II: ANÁLISIS Y MODELADO DEL SISTEMA DE INFORMACIÓN (AMSI)", None)])
        agrega(amsi[0], "2.1 Requerimientos funcionales y no funcionales", indice=[("2.1 Catálogo formal de requerimientos funcionales y no funcionales", None)])
        agrega(amsi[1], "2.2 Casos de uso y especificaciones expandidas", indice=[
            ("2.2 Diagramas de casos de uso y especificaciones tabulares expandidas", None),
            ("2.3 Especificación del flujo de autenticación segura (Login)", "CU-A-01")])
        agrega(amsi[2], "2.4 Diagramas de secuencia", indice=[("2.4 Diagramas de secuencia transaccionales y de interacción criptográfica", None)])
        agrega(amsi[3], "2.5–2.7 Clases, componentes, despliegue y prototipos", indice=[
            ("2.5 Diagrama general de clases y paquetes del sistema", None),
            ("2.6 Modelo de componentes y arquitectura de despliegue", "Componentes"),
            ("2.7 Prototipos de interfaces de usuario (Mockups)", "Prototipo")])

        # Capítulo III
        fbd = RAIZ / "FBD"
        agrega(imp.pdf(divisor_html("CAPÍTULO III", "Diseño y Normalización de la Base de Datos", "Fundamentos de Base de Datos (AEF-1031)", [
            ("3.1 Modelo conceptual: E-R extendido global", "FBD 2.1 · secciones 1 y 3, y Figuras 3.1.1 a 3.1.7"),
            ("3.2 Transformación al esquema relacional e integridad referencial", "FBD 2.1 · secciones 2, 4, 5 y 6"),
            ("3.3 Memoria analítica de normalización (1FN a BCNF)", "FBD 2.2 · Normalización 1FN → BCNF"),
            ("3.4 Diccionario de datos estructurado", "FBD 2.3 · fichas técnicas de las 100 tablas"),
            ("3.5 Álgebra relacional y consultas SQL", "FBD 2.4 · 10 consultas formales y su SQL")]), "div3", pie=False),
            "Capítulo III: Diseño y Normalización de la Base de Datos (FBD)", 0, indice=[("CAPÍTULO III: DISEÑO Y NORMALIZACIÓN DE LA BASE DE DATOS (FBD)", None)])
        agrega(imp.pdf(pagina(md_a_html(fbd / "2.1_Modelado_Conceptual_ER_y_Logico_Relacional.md"), fbd), "fbd21", "Capítulo III · 3.1 y 3.2 Modelo E-R y relacional"),
               "3.1–3.2 Modelo E-R extendido y esquema relacional", indice=[
                   ("3.1 Modelo conceptual: diagrama Entidad-Relación extendido global", None),
                   ("3.2 Transformación al esquema relacional e integridad referencial", "Reglas Formales de Conversión")])
        agrega(imp.pdf(figuras_er_html(), "er", "Capítulo III · Diagramas E-R", horizontal=True), "Figuras 3.1.1–3.1.7 Diagramas E-R", 2)
        agrega(fbd / "2.2_Normalizacion_1FN_a_BCNF.pdf", "3.3 Normalización 1FN a BCNF", indice=[("3.3 Memoria analítica de normalización (1FN a BCNF) de las 100 tablas", None)])
        agrega(imp.pdf(diccionario_html(), "dicc", "Capítulo III · 3.4 Diccionario de datos", horizontal=True), "3.4 Diccionario de datos (100 fichas)",
               indice=[("3.4 Diccionario de datos estructurado (autor por tabla)", None)])
        agrega(imp.pdf(pagina(md_a_html(fbd / "2.4_Algebra_Relacional_y_Consultas_SQL.md"), fbd), "fbd24", "Capítulo III · 3.5 Álgebra relacional y SQL"),
               "3.5 Álgebra relacional y consultas SQL", indice=[("3.5 Operaciones formales en álgebra relacional y consultas SQL avanzadas", None)])

        # Capítulo IV
        rc = RAIZ / "RC/Capitulo_IV_Infraestructura_de_Red_y_Comunicaciones_RC.pdf"
        agrega(imp.pdf(divisor_html("CAPÍTULO IV", "Infraestructura de Red y Comunicaciones", "Redes de Computadoras (IFD-1020)", [
            ("4.1 Arquitectura jerárquica de la red LAN corporativa", "RC 4.1"),
            ("4.2 Topología lógica y física de la infraestructura", "RC 4.2"),
            ("4.3 Memoria de cálculo y direccionamiento IPv4 (VLSM)", "RC 4.3"),
            ("4.4 Cableado estructurado y centro de datos (SITE)", "RC 4.4"),
            ("4.5 Seguridad en conmutadores (Port Security y VTY)", "RC 4.5 · incluye la matriz de pruebas")]), "div4", pie=False),
            "Capítulo IV: Infraestructura de Red y Comunicaciones (RC)", 0, indice=[("CAPÍTULO IV: INFRAESTRUCTURA DE RED Y COMUNICACIONES (RC)", None)])
        agrega(rc, "4.1–4.5 Red LAN corporativa", desde=1, indice=[
            ("4.1 Arquitectura jerárquica de la red LAN corporativa", "4.1 Arquitectura Jerárquica"),
            ("4.2 Topología lógica y física de la infraestructura", "4.2 Topología Lógica y Física"),
            ("4.3 Memoria de cálculo y tabla de direccionamiento IPv4 mediante VLSM", "4.3 Memoria de Cálculo"),
            ("4.4 Especificación técnica del cableado estructurado y centro de datos (SITE)", "4.4 Especificación Técnica"),
            ("4.5 Resumen de configuraciones de seguridad en conmutadores (Port Security y VTY)", "4.5 Resumen de Configuraciones")])

        # Capítulo V
        agrega(imp.pdf(pagina(md_a_html(FUENTES / "05_Capitulo_V_Implementacion_MultiSGBD.md"), FUENTES), "cap5", "Capítulo V · Implementación multi-SGBD"),
               "Capítulo V: Implementación Multi-SGBD y Comparativa Técnica (FBD)", 0, indice=[
                   ("CAPÍTULO V: IMPLEMENTACIÓN MULTI-SGBD Y COMPARATIVA TÉCNICA (FBD)", None),
                   ("5.1 Implementación en Microsoft SQL Server", "5.1 Implementación en Microsoft"),
                   ("5.2 Implementación en SGBD de software libre (PostgreSQL)", "5.2 Implementación en SGBD"),
                   ("5.3 Dictamen de compatibilidad y reporte comparativo de sintaxis SQL", "5.3 Dictamen"),
                   ("5.4 Pruebas funcionales de persistencia de credenciales criptográficas", "5.4 Pruebas funcionales")])

        # Capítulo VI
        titulos_tli = ["6.1 Datos personales, Art. 16 Constitucional y Aviso de Privacidad",
                       "6.2 Justificación técnico-legal de la criptografía obligatoria",
                       "6.3 Contrato de desarrollo de software a medida y SLA",
                       "6.4 Términos y condiciones / EULA y SaaS",
                       "6.5 Registro de software ante INDAUTOR y dictamen de licencias",
                       "6.6 Tipificación de delitos informáticos y matriz de prevención"]
        agrega(imp.pdf(divisor_html("CAPÍTULO VI", "Gestión Normativa, Jurídica y Contractual", "Taller de Legislación Informática (IFR-1024)",
                                    [(t, f"TLI {t[:3]}") for t in titulos_tli]), "div6", pie=False),
               "Capítulo VI: Gestión Normativa, Jurídica y Contractual (TLI)", 0, indice=[("CAPÍTULO VI: GESTIÓN NORMATIVA, JURÍDICA Y CONTRACTUAL (TLI)", None)])
        for pdf, t in zip(tli, titulos_tli):
            agrega(pdf, t, indice=[(t, None)])

        # Capítulos VII y VIII
        agrega(imp.pdf(pagina(md_a_html(FUENTES / "07_Capitulo_VII_Conclusiones.md"), FUENTES), "cap7", "Capítulo VII · Conclusiones"),
               "Capítulo VII: Conclusiones y Trabajo a Futuro", 0, indice=[("CAPÍTULO VII: CONCLUSIONES DEL PROYECTO Y TRABAJO A FUTURO", None)])
        agrega(imp.pdf(pagina(md_a_html(FUENTES / "08_Capitulo_VIII_Referencias.md"), FUENTES), "cap8", "Capítulo VIII · Referencias"),
               "Capítulo VIII: Fuentes de Información y Referencias (APA)", 0, indice=[("CAPÍTULO VIII: FUENTES DE INFORMACIÓN Y REFERENCIAS (APA)", None)])

        # Anexos
        adj_a = [(f"{s.parent.name}/{s.name}", s) for s in scripts_sql]
        mda = (FUENTES / "09_Anexo_A_Scripts.md").read_text(encoding="utf-8").replace(
            "<!-- TABLA_ANEXO_A -->", tabla_hashes(adj_a, "Tabla A.1. Scripts adjuntos y su huella SHA-256."))
        agrega(imp.pdf(pagina(md_a_html(None, mda), FUENTES), "anexoA", "Anexo A · Scripts SQL"), "Anexo A: Scripts ejecutables SQL", 0,
               indice=[("ANEXO A: Scripts ejecutables .sql (SQL Server y PostgreSQL)", None)])
        adj_b = [(pkt.name, pkt)] + [(f"configuraciones/{c.name}", c) for c in configs]
        mdb = (FUENTES / "10_Anexo_B_Simulacion.md").read_text(encoding="utf-8").replace(
            "<!-- TABLA_ANEXO_B -->", tabla_hashes(adj_b, "Tabla B.1. Archivos adjuntos y su huella SHA-256."))
        agrega(imp.pdf(pagina(md_a_html(None, mdb), FUENTES), "anexoB", "Anexo B · Simulación de red"), "Anexo B: Simulación de red (.pkt)", 0,
               indice=[("ANEXO B: Archivo de topología y simulación de red .pkt", None)])
        app = RAIZ / "App"
        agrega(imp.pdf(pagina(md_a_html(app / "MANUAL_INSTALACION_Y_DEMO.md"), app), "anexoC", "Anexo C · Manual de instalación"),
               "Anexo C: Manual de instalación y puesta a punto", 0, indice=[("ANEXO C: Manual de instalación y puesta a punto de la solución", None)])

        # Índice general (dos pasadas: primero se mide cuántas páginas ocupa)
        def indice_pdf(entradas: list[tuple[str, int, bool]]) -> pathlib.Path:
            filas = "".join(
                f"<tr class='{'c' if cap else 's'}'><td>{html.escape(t)}</td><td class='n'>{n}</td></tr>" for t, n, cap in entradas)
            extra = ("table.ix{font-size:9.6pt;border:0} table.ix td{border:0;padding:2.4px 4px;background:none!important}"
                     "tr.c td{font-weight:bold;color:#13315c;padding-top:9px!important} tr.s td:first-child{padding-left:16px}"
                     "td.n{text-align:right;width:14mm}")
            return imp.pdf(pagina(f"<h1>Índice General</h1><table class='ix'>{filas}</table>", MT, extra), "indice", "Índice general")

        def calcular(pag_indice: int) -> list[tuple[str, int, bool]]:
            entradas, actual = [], 1
            for d in docs:
                if d.get("indice_general"):
                    actual += pag_indice
                    continue
                d["inicio"] = actual
                for titulo, clave in d["indice"]:
                    off = buscar_pagina(d["pdf"], clave) - d["desde"] if clave else 0
                    es_cap = titulo.isupper() or titulo.startswith(("ANEXO", "Resumen", "Abstract"))
                    entradas.append((titulo, actual + max(off, 0), es_cap))
                actual += len(PdfReader(str(d["pdf"])).pages) - d["desde"]
            return entradas

        borrador = indice_pdf(calcular(1))
        n_ind = len(PdfReader(str(borrador)).pages)
        ind_final = indice_pdf(calcular(n_ind))
        nav.close()

    # Ensamble
    w = PdfWriter()
    padres: dict[int, object] = {}
    for d in docs:
        if d.get("indice_general"):
            pdf, marcador, nivel, desde = ind_final, "Índice general", 0, 0
        else:
            pdf, marcador, nivel, desde = d["pdf"], d["marcador"], d["nivel"], d["desde"]
        r = PdfReader(str(pdf))
        primera = len(w.pages)
        for pg in r.pages[desde:]:
            w.add_page(pg)
        padre = padres.get(nivel - 1) if nivel > 0 else None
        padres[nivel] = w.add_outline_item(marcador, primera, parent=padre)

    for i, pg in enumerate(w.pages):
        if i == 0:
            continue
        ancho, alto = float(pg.mediabox.width), float(pg.mediabox.height)
        pg.merge_page(sello_numero(ancho, alto, i + 1).pages[0])
        pg.compress_content_streams()

    for nombre, ruta in adj_a + adj_b:
        w.add_attachment(nombre.replace("/", "_"), ruta.read_bytes())

    w.add_metadata({"/Title": "Memoria Técnica — Book Tracker (Proyecto Integrador V, TecNM / ITS Monclova)",
                    "/Author": "Cesar Alexis De Luna Jiménez; Gabriela Natalia De León Alvarez",
                    "/Subject": "AMSI IFE-1005 · FBD AEF-1031 · RC IFD-1020 · TLI IFR-1024"})
    w.page_mode = "/UseOutlines"
    w.compress_identical_objects(remove_identicals=True, remove_orphans=True)
    with open(SALIDA, "wb") as f:
        w.write(f)
    print(f"ok {SALIDA.relative_to(RAIZ)}: {len(PdfReader(str(SALIDA)).pages)} páginas, {SALIDA.stat().st_size / 1e6:.1f} MB")


if __name__ == "__main__":
    main()
