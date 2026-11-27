import os
import re
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import parse_xml
from docx.oxml.ns import nsdecls
from PIL import Image

def set_cell_background(cell, fill_hex):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)

def set_cell_margins(cell, top=100, bottom=100, left=150, right=150):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = parse_xml(f'<w:tcMar {nsdecls("w")}><w:top w:w="{top}" w:type="dxa"/><w:bottom w:w="{bottom}" w:type="dxa"/><w:left w:w="{left}" w:type="dxa"/><w:right w:w="{right}" w:type="dxa"/></w:tcMar>')
    tcPr.append(tcMar)

def set_table_borders(table, color="D3D3D3"):
    tblPr = table._tbl.tblPr
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="4" w:space="0" w:color="{color}"/>'
        f'<w:bottom w:val="single" w:sz="6" w:space="0" w:color="{color}"/>'
        f'<w:insideH w:val="single" w:sz="4" w:space="0" w:color="{color}"/>'
        f'<w:insideV w:val="none"/>'
        f'<w:left w:val="none"/>'
        f'<w:right w:val="none"/>'
        f'</w:tblBorders>'
    )
    tblPr.append(borders)

def format_paragraph_text(p, text):
    tokens = re.split(r'(\*\*.*?\*\*|\*.*?\*|`.*?`)', text)
    for token in tokens:
        if not token:
            continue
        if token.startswith('**') and token.endswith('**'):
            run = p.add_run(token[2:-2])
            run.bold = True
        elif token.startswith('*') and token.endswith('*'):
            run = p.add_run(token[1:-1])
            run.italic = True
        elif token.startswith('`') and token.endswith('`'):
            run = p.add_run(token[1:-1])
            run.font.name = 'Consolas'
            run.font.size = Pt(9.5)
            run.font.color.rgb = RGBColor(0x99, 0x00, 0x00)
        else:
            p.add_run(token)

def add_diagram_image(doc, img_name, caption_text):
    img_path = os.path.join('TLI/diagramas/png', img_name)
    if not os.path.exists(img_path):
        print(f"Warning: Image {img_path} not found!")
        return
    
    # Calculate optimal width
    pil_img = Image.open(img_path)
    w, h = pil_img.size
    aspect = h / w
    
    # Default width: 6.0 inches (page width between 1-inch margins is 6.5 in)
    target_w = 6.0
    target_h = target_w * aspect
    
    # If height exceeds 6.2 inches, constrain by height
    if target_h > 6.2:
        target_h = 6.2
        target_w = target_h / aspect
        
    p_img = doc.add_paragraph()
    p_img.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_img.paragraph_format.space_before = Pt(8)
    p_img.paragraph_format.space_after = Pt(2)
    p_img.paragraph_format.keep_with_next = True
    
    run_img = p_img.add_run()
    run_img.add_picture(img_path, width=Inches(target_w), height=Inches(target_h))
    
    p_cap = doc.add_paragraph()
    p_cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_cap.paragraph_format.space_before = Pt(2)
    p_cap.paragraph_format.space_after = Pt(8)
    r_cap = p_cap.add_run(caption_text)
    r_cap.italic = True
    r_cap.font.size = Pt(8.5)
    r_cap.font.color.rgb = RGBColor(0x55, 0x55, 0x55)

def create_doc_base():
    doc = docx.Document()
    sec = doc.sections[0]
    sec.top_margin = Inches(1.0)
    sec.bottom_margin = Inches(1.0)
    sec.left_margin = Inches(1.0)
    sec.right_margin = Inches(1.0)
    
    footer = sec.footer
    f_p = footer.paragraphs[0]
    f_p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    f_run = f_p.add_run("TecNM · Instituto Tecnológico Superior de Monclova · Book Tracker · TLI (IFR-1024)")
    f_run.font.size = Pt(8.5)
    f_run.font.color.rgb = RGBColor(0x88, 0x88, 0x88)
    
    return doc

# Mapping of file and mermaid block index to diagram and caption
DIAGRAM_MAP = {
    "6.1": [
        ("TLI01_Principios_Rectores_LFPDPPP.png", "Figura 6.1.1: Principios Rectores del Tratamiento de Datos Personales en Book Tracker (LFPDPPP)"),
        ("TLI02_Distribucion_Datos_Por_Categoria_Legal.png", "Figura 6.1.2: Clasificación y Tipología Legal de Datos en el Esquema de 100 Tablas"),
        ("TLI03_Secuencia_Procedimiento_Derechos_ARCO.png", "Figura 6.1.3: Diagrama de Secuencia del Ejercicio Telemático de Derechos ARCO y Baja Lógica")
    ],
    "6.2": [
        ("TLI04_Comparativa_Algoritmos_Criptograficos.png", "Figura 6.2.1: Comparativa Criptográfica: Algoritmos Prohibidos vs. Acreditados (Argon2id / bcrypt)"),
        ("TLI05_Secuencia_Autenticacion_Criptografica_4Capas.png", "Figura 6.2.2: Secuencia de Autenticación Criptográfica en 4 Capas Desacopladas")
    ],
    "6.3": [
        ("TLI06_Matriz_Severidad_Incidentes_SLA.png", "Figura 6.3.1: Matriz Operativa de Evaluación de Severidad de Incidentes y Tiempos de Restauración (SLA)")
    ],
    "6.4": [
        ("TLI07_Regimen_Licenciamiento_EULA_SaaS.png", "Figura 6.4.1: Estructura del Régimen de Licenciamiento para Usuario Final (EULA SaaS)"),
        ("TLI08_Secuencia_Portabilidad_y_Baja_Logica.png", "Figura 6.4.2: Flujo Técnico de Portabilidad de Datos y Aplicación de Baja Lógica Simbólica")
    ],
    "6.5": [
        ("TLI09_Derechos_Morales_vs_Patrimoniales_LFDA.png", "Figura 6.5.1: Deslinde Jurídico de Derechos de Autor: Morales Inalienables vs. Patrimoniales Cedidos (LFDA)"),
        ("TLI10_Comparativa_Estrategica_Licenciamiento_SGBD.png", "Figura 6.5.2: Comparativa de Modelos de Licenciamiento Multi-SGBD: Microsoft SQL Server vs. PostgreSQL 16")
    ],
    "6.6": [
        ("TLI11_Tipificacion_Delitos_CPF_y_Coahuila.png", "Figura 6.6.1: Marco Penal Informático: Tipos Penales Federales (CPF) y Estatales (Coahuila)"),
        ("TLI12_Matriz_Mitigacion_Tecnica_Multidisciplinaria.png", "Figura 6.6.2: Mapeo de Control y Mitigación Técnica Multidisciplinaria (RC, FBD, AMSI)"),
        ("TLI13_Secuencia_Cadena_Custodia_Evidencia_Digital.png", "Figura 6.6.3: Protocolo Pericial y Cadena de Custodia de Evidencia Digital (CNPP)")
    ]
}

def parse_md_to_docx_with_diagrams(md_content, doc, section_code=None):
    lines = md_content.split('\n')
    i = 0
    in_code_block = False
    code_block_lang = ''
    code_lines = []
    mermaid_count = 0
    
    while i < len(lines):
        line = lines[i]
        stripped = line.strip()
        
        # Code block delimiter
        if stripped.startswith('```'):
            if in_code_block:
                # Ending block
                if code_block_lang == 'mermaid':
                    # Instead of text, insert corresponding diagram image!
                    if section_code and section_code in DIAGRAM_MAP:
                        diag_list = DIAGRAM_MAP[section_code]
                        if mermaid_count < len(diag_list):
                            img_file, caption = diag_list[mermaid_count]
                            add_diagram_image(doc, img_file, caption)
                            mermaid_count += 1
                else:
                    table = doc.add_table(rows=1, cols=1)
                    table.alignment = WD_TABLE_ALIGNMENT.CENTER
                    cell = table.cell(0, 0)
                    set_cell_background(cell, "F4F6F9")
                    set_cell_margins(cell, top=140, bottom=140, left=200, right=200)
                    cp = cell.paragraphs[0]
                    cp.paragraph_format.space_before = Pt(2)
                    cp.paragraph_format.space_after = Pt(2)
                    code_text = '\n'.join(code_lines)
                    c_run = cp.add_run(code_text)
                    c_run.font.name = 'Consolas'
                    c_run.font.size = Pt(8.5)
                    c_run.font.color.rgb = RGBColor(0x22, 0x22, 0x22)
                    
                    sp = doc.add_paragraph()
                    sp.paragraph_format.space_after = Pt(4)
                    sp.paragraph_format.space_before = Pt(0)
                    
                in_code_block = False
                code_lines = []
                code_block_lang = ''
            else:
                in_code_block = True
                code_block_lang = stripped[3:].strip()
                code_lines = []
            i += 1
            continue
            
        if in_code_block:
            code_lines.append(line)
            i += 1
            continue
            
        if not stripped:
            i += 1
            continue
            
        if stripped in ['---', '***', '___']:
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(6)
            p.paragraph_format.space_after = Pt(6)
            run = p.add_run("_________________________________________________________________________________")
            run.font.size = Pt(8)
            run.font.color.rgb = RGBColor(0xCC, 0xCC, 0xCC)
            i += 1
            continue
            
        if line.startswith('# '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(14)
            p.paragraph_format.space_after = Pt(6)
            p.paragraph_format.keep_with_next = True
            run = p.add_run(line[2:].strip())
            run.bold = True
            run.font.size = Pt(18)
            run.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)
            i += 1
            continue

        if line.startswith('## '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(12)
            p.paragraph_format.space_after = Pt(4)
            p.paragraph_format.keep_with_next = True
            run = p.add_run(line[3:].strip())
            run.bold = True
            run.font.size = Pt(14)
            run.font.color.rgb = RGBColor(0x00, 0x56, 0x91)
            i += 1
            continue

        if line.startswith('### '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(10)
            p.paragraph_format.space_after = Pt(3)
            p.paragraph_format.keep_with_next = True
            run = p.add_run(line[4:].strip())
            run.bold = True
            run.font.size = Pt(12)
            run.font.color.rgb = RGBColor(0x22, 0x22, 0x22)
            i += 1
            continue

        if line.startswith('#### '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(8)
            p.paragraph_format.space_after = Pt(2)
            p.paragraph_format.keep_with_next = True
            run = p.add_run(line[5:].strip())
            run.bold = True
            run.font.size = Pt(11)
            run.font.color.rgb = RGBColor(0x33, 0x33, 0x33)
            i += 1
            continue

        if stripped.startswith('> '):
            table = doc.add_table(rows=1, cols=1)
            table.alignment = WD_TABLE_ALIGNMENT.CENTER
            cell = table.cell(0, 0)
            set_cell_background(cell, "F8F9FA")
            set_cell_margins(cell, top=80, bottom=80, left=150, right=150)
            cp = cell.paragraphs[0]
            cp.paragraph_format.space_before = Pt(2)
            cp.paragraph_format.space_after = Pt(2)
            quote_text = stripped[2:].strip()
            format_paragraph_text(cp, quote_text)
            for r in cp.runs:
                r.italic = True
                r.font.size = Pt(9.5)
                r.font.color.rgb = RGBColor(0x55, 0x55, 0x55)
            i += 1
            continue

        if stripped.startswith('|') and stripped.endswith('|'):
            table_lines = []
            while i < len(lines) and lines[i].strip().startswith('|') and lines[i].strip().endswith('|'):
                table_lines.append(lines[i].strip())
                i += 1
            
            data_lines = [l for l in table_lines if not re.match(r'^\|[\s:-]+\|$', l) and not all(c in '|:- ' for c in l)]
            if len(data_lines) >= 1:
                rows_data = []
                for row_line in data_lines:
                    cols = [c.strip() for c in row_line.strip('|').split('|')]
                    rows_data.append(cols)
                
                num_cols = max(len(r) for r in rows_data)
                wtable = doc.add_table(rows=len(rows_data), cols=num_cols)
                wtable.alignment = WD_TABLE_ALIGNMENT.CENTER
                set_table_borders(wtable)
                
                for r_idx, row in enumerate(rows_data):
                    is_header = (r_idx == 0)
                    for c_idx, val in enumerate(row):
                        if c_idx < num_cols:
                            cell = wtable.cell(r_idx, c_idx)
                            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
                            set_cell_margins(cell, top=80, bottom=80, left=100, right=100)
                            cp = cell.paragraphs[0]
                            cp.paragraph_format.space_before = Pt(1)
                            cp.paragraph_format.space_after = Pt(1)
                            format_paragraph_text(cp, val)
                            
                            if is_header:
                                set_cell_background(cell, "1F4E79")
                                for run in cp.runs:
                                    run.bold = True
                                    run.font.size = Pt(9.5)
                                    run.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
                            else:
                                if r_idx % 2 == 1:
                                    set_cell_background(cell, "FFFFFF")
                                else:
                                    set_cell_background(cell, "F2F5F8")
                                for run in cp.runs:
                                    run.font.size = Pt(9)
                
                sp = doc.add_paragraph()
                sp.paragraph_format.space_before = Pt(2)
                sp.paragraph_format.space_after = Pt(4)
            continue

        if stripped.startswith('* ') or stripped.startswith('- '):
            p = doc.add_paragraph(style='List Bullet')
            p.paragraph_format.space_before = Pt(1)
            p.paragraph_format.space_after = Pt(2)
            format_paragraph_text(p, stripped[2:].strip())
            for r in p.runs:
                r.font.size = Pt(10)
            i += 1
            continue

        num_m = re.match(r'^(\d+)\.\s+(.*)$', stripped)
        if num_m:
            p = doc.add_paragraph(style='List Number')
            p.paragraph_format.space_before = Pt(1)
            p.paragraph_format.space_after = Pt(2)
            format_paragraph_text(p, num_m.group(2).strip())
            for r in p.runs:
                r.font.size = Pt(10)
            i += 1
            continue

        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(2)
        p.paragraph_format.space_after = Pt(5)
        p.paragraph_format.line_spacing = 1.15
        format_paragraph_text(p, stripped)
        for r in p.runs:
            r.font.size = Pt(10.5)
            r.font.name = 'Calibri'
        i += 1

def build_individual_doc(md_path, docx_path, section_code):
    print(f"Compiling {md_path} -> {docx_path} (Section {section_code})")
    with open(md_path, 'r', encoding='utf-8') as f:
        content = f.read()
    
    doc = create_doc_base()
    parse_md_to_docx_with_diagrams(content, doc, section_code)
    doc.save(docx_path)
    print(f"  [OK] Saved {docx_path}")

def build_consolidated_chapter_vi():
    consolidated_path = "wordTLI/Capitulo_VI_Gestion_Normativa_Juridica_y_Contractual_TLI.docx"
    print(f"\nBuilding consolidated memory with diagrams: {consolidated_path}")
    doc = create_doc_base()
    
    # Official Institutional Cover Page
    p_inst = doc.add_paragraph()
    p_inst.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_inst.paragraph_format.space_before = Pt(24)
    p_inst.paragraph_format.space_after = Pt(4)
    r = p_inst.add_run("TECNOLÓGICO NACIONAL DE MÉXICO")
    r.bold = True
    r.font.size = Pt(18)
    r.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)
    
    p_inst2 = doc.add_paragraph()
    p_inst2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_inst2.paragraph_format.space_after = Pt(20)
    r2 = p_inst2.add_run("INSTITUTO TECNOLÓGICO SUPERIOR DE MONCLOVA")
    r2.bold = True
    r2.font.size = Pt(15)
    r2.font.color.rgb = RGBColor(0x00, 0x56, 0x91)

    p_carr = doc.add_paragraph()
    p_carr.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_carr.paragraph_format.space_after = Pt(24)
    rc = p_carr.add_run("INGENIERÍA INFORMÁTICA · V SEMESTRE\nPROYECTO INTEGRADOR MULTIDISCIPLINARIO TERMINAL")
    rc.font.size = Pt(12)
    rc.bold = True
    rc.font.color.rgb = RGBColor(0x44, 0x44, 0x44)

    p_proj = doc.add_paragraph()
    p_proj.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_proj.paragraph_format.space_after = Pt(8)
    rp = p_proj.add_run("BOOK TRACKER")
    rp.bold = True
    rp.font.size = Pt(26)
    rp.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_sub.paragraph_format.space_after = Pt(24)
    rsub = p_sub.add_run("Plataforma Integral de Gestión de Lectura, Biblioteca Personal Física y Digital,\nRegistro de Hábitos, Analítica Lectora y Comunidad Social\n\n"
                         "CAPÍTULO VI: GESTIÓN NORMATIVA, JURÍDICA Y CONTRACTUAL\n"
                         "TALLER DE LEGISLACIÓN INFORMÁTICA (IFR-1024)")
    rsub.font.size = Pt(12.5)
    rsub.bold = True
    rsub.font.color.rgb = RGBColor(0x22, 0x22, 0x22)

    table = doc.add_table(rows=2, cols=2)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(table)
    
    c00 = table.cell(0, 0)
    set_cell_background(c00, "1F4E79")
    p = c00.paragraphs[0]
    p.add_run("ESTUDIANTES / AUTORES (50/50)").bold = True
    p.runs[0].font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
    p.runs[0].font.size = Pt(10)

    c01 = table.cell(0, 1)
    set_cell_background(c01, "1F4E79")
    p = c01.paragraphs[0]
    p.add_run("DOCENTES DEL PROYECTO INTEGRADOR").bold = True
    p.runs[0].font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
    p.runs[0].font.size = Pt(10)

    c10 = table.cell(1, 0)
    set_cell_background(c10, "F8F9FA")
    set_cell_margins(c10, top=100, bottom=100, left=120, right=120)
    p1 = c10.paragraphs[0]
    p1.add_run("• Cesar Alexis De Luna Jiménez\n  No. de Control: 24050023 (Estudiante A · 50%)\n  Enfoque: Seguridad, Criptografía, RBAC y Catálogo\n\n"
               "• Gabriela Natalia De León Alvarez\n  No. de Control: 24050024 (Estudiante B · 50%)\n  Enfoque: Hábitos, Gamificación, SLA y Delitos").font.size = Pt(9)

    c11 = table.cell(1, 1)
    set_cell_background(c11, "F8F9FA")
    set_cell_margins(c11, top=100, bottom=100, left=120, right=120)
    p2 = c11.paragraphs[0]
    p2.add_run("• M.C. Carmina González Escobedo\n  Docente Titular de Taller de Legislación Informática\n\n"
               "• M.C. Rubén M. Riojas Rodríguez (FBD)\n"
               "• Ing. Mayela del C. Valadez Zamarrón (AMSI)\n"
               "• Ing. Javier Martínez Campos (Redes)").font.size = Pt(9)

    p_loc = doc.add_paragraph()
    p_loc.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_loc.paragraph_format.space_before = Pt(28)
    rloc = p_loc.add_run("Monclova, Coahuila de Zaragoza · Noviembre de 2026")
    rloc.font.size = Pt(10.5)
    rloc.font.color.rgb = RGBColor(0x66, 0x66, 0x66)

    doc.add_page_break()

    # Introduction / Executive Summary of Chapter VI with TLI00 diagram
    p_head = doc.add_paragraph()
    p_head.paragraph_format.space_before = Pt(12)
    p_head.paragraph_format.space_after = Pt(4)
    rh = p_head.add_run("Capítulo VI: Gestión Normativa, Jurídica y Contractual (TLI)")
    rh.bold = True
    rh.font.size = Pt(18)
    rh.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)

    p_intro = doc.add_paragraph()
    p_intro.paragraph_format.space_before = Pt(2)
    p_intro.paragraph_format.space_after = Pt(6)
    p_intro.paragraph_format.line_spacing = 1.15
    p_intro.add_run(
        "El presente capítulo consolida el marco legal, normativo y contractual de la plataforma corporativa "
        "Book Tracker conforme al programa de estudios de Taller de Legislación Informática (IFR-1024) y a los "
        "criterios de evaluación del Tecnológico Nacional de México. Articula la interconexión técnica y legal "
        "entre el diseño de software (AMSI), el modelo relacional de 100 tablas (FBD) y la infraestructura de red LAN (RC)."
    )

    add_diagram_image(doc, "TLI00_Trazabilidad_Multidisciplinaria.png", "Figura 6.0: Matriz de Trazabilidad Multidisciplinaria del Proyecto Integrador Book Tracker")

    doc.add_page_break()

    # Append each subchapter with its diagrams
    sections = [
        ("TLI/6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.md", "6.1"),
        ("TLI/6.2_Justificacion_Tecnico_Legal_Criptografia.md", "6.2"),
        ("TLI/6.3_Contrato_Desarrollo_Software_y_SLA.md", "6.3"),
        ("TLI/6.4_Terminos_Condiciones_y_EULA_SaaS.md", "6.4"),
        ("TLI/6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.md", "6.5"),
        ("TLI/6.6_Delitos_Informaticos_y_Matriz_Mitigacion.md", "6.6")
    ]

    for md_f, code in sections:
        if os.path.exists(md_f):
            print(f"Appending {md_f} (Section {code}) to consolidated memory...")
            with open(md_f, 'r', encoding='utf-8') as f:
                content = f.read()
            parse_md_to_docx_with_diagrams(content, doc, code)
            doc.add_page_break()

    doc.save(consolidated_path)
    print(f"Consolidated memory successfully generated at: {consolidated_path}")

if __name__ == '__main__':
    mapping = [
        ("TLI/6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.md", "wordTLI/6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.docx", "6.1"),
        ("TLI/6.2_Justificacion_Tecnico_Legal_Criptografia.md", "wordTLI/6.2_Justificacion_Tecnico_Legal_Criptografia.docx", "6.2"),
        ("TLI/6.3_Contrato_Desarrollo_Software_y_SLA.md", "wordTLI/6.3_Contrato_Desarrollo_Software_y_SLA.docx", "6.3"),
        ("TLI/6.4_Terminos_Condiciones_y_EULA_SaaS.md", "wordTLI/6.4_Terminos_Condiciones_y_EULA_SaaS.docx", "6.4"),
        ("TLI/6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.md", "wordTLI/6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.docx", "6.5"),
        ("TLI/6.6_Delitos_Informaticos_y_Matriz_Mitigacion.md", "wordTLI/6.6_Delitos_Informaticos_y_Matriz_Mitigacion.docx", "6.6"),
    ]
    for md_f, docx_f, s_code in mapping:
        build_individual_doc(md_f, docx_f, s_code)
    
    build_consolidated_chapter_vi()
    print("ALL WORD DOCUMENTS COMPILED WITH EMBEDDED DIAGRAMS!")
