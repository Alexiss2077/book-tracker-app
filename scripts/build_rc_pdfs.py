"""Genera los PDF del Capítulo IV (Redes de Computadoras).

Uso (desde la raíz del repositorio):  python scripts/build_rc_pdfs.py
Requiere: pandoc, Python con `playwright` (Chromium) y `pypdf`.
"""
import pathlib
import subprocess
import tempfile

from playwright.sync_api import sync_playwright
from pypdf import PdfReader, PdfWriter

RC = pathlib.Path(__file__).resolve().parent.parent / "RC"
SECCIONES = [
    ("4.1_Arquitectura_Jerarquica_LAN", "4.1 Arquitectura Jerárquica de la Red LAN Corporativa"),
    ("4.2_Topologia_Logica_y_Fisica", "4.2 Topología Lógica y Física de la Infraestructura"),
    ("4.3_Memoria_Calculo_VLSM", "4.3 Memoria de Cálculo y Direccionamiento IPv4 (VLSM)"),
    ("4.4_Cableado_Estructurado_y_SITE", "4.4 Cableado Estructurado y Especificación del SITE"),
    ("4.5_Seguridad_Conmutadores_y_Pruebas", "4.5 Seguridad en Conmutadores y Pruebas de Conectividad"),
]
CONSOLIDADO = "Capitulo_IV_Infraestructura_de_Red_y_Comunicaciones_RC.pdf"

CSS = """
@page { size: Letter; margin: 22mm 18mm 20mm 18mm; }
body { font-family: 'DejaVu Sans', Arial, sans-serif; font-size: 10.5pt; line-height: 1.45; color: #1d1d1f; }
h1 { font-size: 19pt; color: #13315c; border-bottom: 3px solid #13315c; padding-bottom: 6px; margin-top: 0; }
h2 { font-size: 14pt; color: #13315c; margin-top: 22px; border-bottom: 1px solid #c9d3e0; padding-bottom: 3px; page-break-after: avoid; }
h3 { font-size: 12pt; color: #1f4e79; margin-top: 16px; page-break-after: avoid; }
blockquote { margin: 10px 0; padding: 8px 14px; background: #f2f5f9; border-left: 4px solid #1f4e79; color: #333; }
blockquote p { margin: 2px 0; }
table { border-collapse: collapse; width: 100%; margin: 10px 0 14px; font-size: 8.6pt; page-break-inside: auto; }
tr { page-break-inside: avoid; }
th { background: #13315c; color: #fff; text-align: left; padding: 5px 6px; }
td { border: 1px solid #c9d3e0; padding: 4px 6px; vertical-align: top; }
tr:nth-child(even) td { background: #f7f9fc; }
code { font-family: 'DejaVu Sans Mono', Consolas, monospace; font-size: 8.8pt; background: #eef1f5; padding: 1px 3px; border-radius: 3px; }
pre { background: #f4f6f8; border: 1px solid #d5dbe3; padding: 8px 10px; font-size: 8.4pt; white-space: pre-wrap; page-break-inside: avoid; }
pre code { background: none; padding: 0; }
th code { background: rgba(255,255,255,.18); color: #fff; }
img { max-width: 100%; max-height: 205mm; display: block; margin: 8px auto 14px; page-break-inside: avoid; }
p:has(> img) { page-break-inside: avoid; }
hr { border: 0; border-top: 1px solid #c9d3e0; margin: 14px 0; }
"""

FOOTER = ("<div style='font-size:7.5pt;color:#666;width:100%;padding:0 18mm;display:flex;justify-content:space-between;'>"
          "<span>Book Tracker · Capítulo IV — Infraestructura de Red y Comunicaciones (IFD-1020)</span>"
          "<span>Página <span class='pageNumber'></span> de <span class='totalPages'></span></span></div>")

PORTADA = """<!doctype html><html><head><meta charset="utf-8"><style>
@page { size: Letter; margin: 0; }
body { margin: 0; font-family: 'DejaVu Sans', Arial, sans-serif; color: #1d1d1f; }
.p { height: 279mm; box-sizing: border-box; padding: 34mm 26mm; display: flex; flex-direction: column; }
.top { font-size: 12pt; color: #13315c; font-weight: bold; line-height: 1.6; text-align: center; }
.band { margin: 30mm 0 14mm; border-top: 4px solid #13315c; border-bottom: 4px solid #13315c; padding: 16mm 0; text-align: center; }
.band .cap { font-size: 13pt; letter-spacing: 3px; color: #1f4e79; }
.band h1 { font-size: 26pt; color: #13315c; margin: 6mm 0 4mm; }
.band .sub { font-size: 12.5pt; color: #333; }
.meta { font-size: 11pt; line-height: 1.9; margin-top: auto; }
.meta b { color: #13315c; }
</style></head><body><div class="p">
<div class="top">Tecnológico Nacional de México<br>Instituto Tecnológico Superior de Monclova<br>Ingeniería Informática</div>
<div class="band"><div class="cap">CAPÍTULO IV</div><h1>Infraestructura de Red y Comunicaciones</h1>
<div class="sub">Redes de Computadoras · IFD-1020<br>Proyecto Integrador <i>Book Tracker</i></div></div>
<div class="meta">
<b>Docente titular:</b> Ing. Javier Martínez Campos<br>
<b>Autores:</b> Cesar Alexis De Luna Jiménez (24050023) · Gabriela Natalia De León Alvarez (24050024)<br>
<b>Contenido:</b> 4.1 Arquitectura jerárquica · 4.2 Topología · 4.3 VLSM · 4.4 Cableado y SITE · 4.5 Seguridad y pruebas · Anexo B (simulación)<br>
<b>Fecha:</b> Noviembre de 2026<br>
<b>Lugar:</b> Monclova, Coahuila</div>
</div></body></html>"""


def html_de(md: pathlib.Path) -> str:
    cuerpo = subprocess.run(["pandoc", str(md), "-f", "gfm", "-t", "html5"],
                            check=True, capture_output=True, text=True).stdout
    return (f"<!doctype html><html lang='es'><head><meta charset='utf-8'>"
            f"<base href='{RC.as_uri()}/'><style>{CSS}</style></head><body>{cuerpo}</body></html>")


def imprimir(page, html: str, destino: pathlib.Path, pie: bool = True) -> None:
    with tempfile.NamedTemporaryFile("w", suffix=".html", delete=False, encoding="utf-8") as f:
        f.write(html)
    page.goto(pathlib.Path(f.name).as_uri(), wait_until="load")
    opciones = dict(path=str(destino), format="Letter", print_background=True, prefer_css_page_size=True)
    if pie:
        opciones.update(display_header_footer=True, header_template="<span></span>", footer_template=FOOTER)
    page.pdf(**opciones)


def main() -> None:
    with sync_playwright() as p:
        nav = p.chromium.launch()
        page = nav.new_page()
        for nombre, _ in SECCIONES:
            imprimir(page, html_de(RC / f"{nombre}.md"), RC / f"{nombre}.pdf")
            print("ok", nombre)
        portada = RC / "_portada.pdf"
        imprimir(page, PORTADA, portada, pie=False)
        nav.close()

    w = PdfWriter()
    w.append(str(portada), outline_item="Portada")
    for nombre, titulo in SECCIONES:
        w.append(str(RC / f"{nombre}.pdf"), outline_item=titulo)
    w.add_metadata({"/Title": "Capítulo IV — Infraestructura de Red y Comunicaciones (Book Tracker)",
                    "/Author": "Cesar Alexis De Luna Jiménez; Gabriela Natalia De León Alvarez"})
    with open(RC / CONSOLIDADO, "wb") as f:
        w.write(f)
    portada.unlink()
    print("ok", CONSOLIDADO, len(PdfReader(str(RC / CONSOLIDADO)).pages), "páginas")


if __name__ == "__main__":
    main()
