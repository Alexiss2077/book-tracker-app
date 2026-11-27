import os
import re
import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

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
    # Regex to split on bold, italic, code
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

def create_doc_base():
    doc = docx.Document()
    sec = doc.sections[0]
    sec.top_margin = Inches(1.0)
    sec.bottom_margin = Inches(1.0)
    sec.left_margin = Inches(1.0)
    sec.right_margin = Inches(1.0)
    
    # Header & Footer
    footer = sec.footer
    f_p = footer.paragraphs[0]
    f_p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    f_run = f_p.add_run("TecNM · Instituto Tecnológico Superior de Monclova · Book Tracker · TLI (IFR-1024)")
    f_run.font.size = Pt(8.5)
    f_run.font.color.rgb = RGBColor(0x88, 0x88, 0x88)
    
    return doc

def parse_md_to_docx(md_content, doc):
    lines = md_content.split('\n')
    i = 0
    in_code_block = False
    code_lines = []
    
    while i < len(lines):
        line = lines[i]
        stripped = line.strip()
        
        # Check code block
        if stripped.startswith('```'):
            if in_code_block:
                # end code block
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
                
                # spacer
                sp = doc.add_paragraph()
                sp.paragraph_format.space_after = Pt(4)
                sp.paragraph_format.space_before = Pt(0)
                
                in_code_block = False
                code_lines = []
            else:
                in_code_block = True
                code_lines = []
            i += 1
            continue
            
        if in_code_block:
            code_lines.append(line)
            i += 1
            continue
            
        # Empty line
        if not stripped:
            i += 1
            continue
            
        # Mermaid skip (we already have diagrams in text/code or table)
        if stripped.startswith('flowchart') or stripped.startswith('sequenceDiagram') or stripped.startswith('pie title'):
            # skip until blank or next section
            i += 1
            continue

        # Horizontal Rule
        if stripped in ['---', '***', '___']:
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(6)
            p.paragraph_format.space_after = Pt(6)
            run = p.add_run("_________________________________________________________________________________")
            run.font.size = Pt(8)
            run.font.color.rgb = RGBColor(0xCC, 0xCC, 0xCC)
            i += 1
            continue
            
        # Heading 1
        if line.startswith('# '):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(14)
            p.paragraph_format.space_after = Pt(6)
            p.paragraph_format.keep_with_next = True
            run = p.add_run(line[2:].strip())
            run.bold = True
            run.font.size = Pt(18)
            run.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D) # Navy TecNM
            i += 1
            continue

        # Heading 2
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

        # Heading 3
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

        # Heading 4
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

        # Blockquote (> text)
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

        # Table (| col | col |)
        if stripped.startswith('|') and stripped.endswith('|'):
            # Collect all table lines
            table_lines = []
            while i < len(lines) and lines[i].strip().startswith('|') and lines[i].strip().endswith('|'):
                table_lines.append(lines[i].strip())
                i += 1
            
            # Filter out separator line | :--- | :--- |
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
                
                # space after table
                sp = doc.add_paragraph()
                sp.paragraph_format.space_before = Pt(2)
                sp.paragraph_format.space_after = Pt(4)
            continue

        # Bullet list (* or -)
        if stripped.startswith('* ') or stripped.startswith('- '):
            p = doc.add_paragraph(style='List Bullet')
            p.paragraph_format.space_before = Pt(1)
            p.paragraph_format.space_after = Pt(2)
            format_paragraph_text(p, stripped[2:].strip())
            for r in p.runs:
                r.font.size = Pt(10)
            i += 1
            continue

        # Numbered list (1. 2. etc.)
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

        # Regular paragraph
        p = doc.add_paragraph()
        p.paragraph_format.space_before = Pt(2)
        p.paragraph_format.space_after = Pt(5)
        p.paragraph_format.line_spacing = 1.15
        format_paragraph_text(p, stripped)
        for r in p.runs:
            r.font.size = Pt(10.5)
            r.font.name = 'Calibri'
        i += 1

def build_individual_doc(md_path, docx_path):
    print(f"Compiling {md_path} -> {docx_path}")
    with open(md_path, 'r', encoding='utf-8') as f:
        content = f.read()
    
    doc = create_doc_base()
    parse_md_to_docx(content, doc)
    doc.save(docx_path)
    print(f"Saved: {docx_path}")

def build_consolidated_chapter_vi():
    consolidated_path = "wordTLI/Capitulo_VI_Gestion_Normativa_Juridica_y_Contractual_TLI.docx"
    print(f"Building consolidated memory: {consolidated_path}")
    doc = create_doc_base()
    
    # Institutional Cover Page
    p_inst = doc.add_paragraph()
    p_inst.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_inst.paragraph_format.space_before = Pt(36)
    p_inst.paragraph_format.space_after = Pt(4)
    r = p_inst.add_run("TECNOLÓGICO NACIONAL DE MÉXICO")
    r.bold = True
    r.font.size = Pt(18)
    r.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)
    
    p_inst2 = doc.add_paragraph()
    p_inst2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_inst2.paragraph_format.space_after = Pt(24)
    r2 = p_inst2.add_run("INSTITUTO TECNOLÓGICO SUPERIOR DE MONCLOVA")
    r2.bold = True
    r2.font.size = Pt(15)
    r2.font.color.rgb = RGBColor(0x00, 0x56, 0x91)

    p_carr = doc.add_paragraph()
    p_carr.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_carr.paragraph_format.space_after = Pt(30)
    rc = p_carr.add_run("INGENIERÍA INFORMÁTICA · V SEMESTRE\nPROYECTO INTEGRADOR MULTIDISCIPLINARIO TERMINAL")
    rc.font.size = Pt(12)
    rc.bold = True
    rc.font.color.rgb = RGBColor(0x44, 0x44, 0x44)

    p_proj = doc.add_paragraph()
    p_proj.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_proj.paragraph_format.space_after = Pt(12)
    rp = p_proj.add_run("BOOK TRACKER")
    rp.bold = True
    rp.font.size = Pt(26)
    rp.font.color.rgb = RGBColor(0x1B, 0x36, 0x5D)

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_sub.paragraph_format.space_after = Pt(36)
    rsub = p_sub.add_run("Plataforma Integral de Gestión de Lectura, Biblioteca Personal Física y Digital,\nRegistro de Hábitos, Analítica Lectora y Comunidad Social\n\n"
                         "CAPÍTULO VI: GESTIÓN NORMATIVA, JURÍDICA Y CONTRACTUAL\n"
                         "TALLER DE LEGISLACIÓN INFORMÁTICA (IFR-1024)")
    rsub.font.size = Pt(12.5)
    rsub.bold = True
    rsub.font.color.rgb = RGBColor(0x22, 0x22, 0x22)

    # Table of Authors & Faculty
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
    p_loc.paragraph_format.space_before = Pt(40)
    rloc = p_loc.add_run("Monclova, Coahuila de Zaragoza · Noviembre de 2026")
    rloc.font.size = Pt(10.5)
    rloc.font.color.rgb = RGBColor(0x66, 0x66, 0x66)

    # Page Break for content
    doc.add_page_break()

    # Read each markdown deliverable and append
    md_files = [
        "TLI/6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.md",
        "TLI/6.2_Justificacion_Tecnico_Legal_Criptografia.md",
        "TLI/6.3_Contrato_Desarrollo_Software_y_SLA.md",
        "TLI/6.4_Terminos_Condiciones_y_EULA_SaaS.md",
        "TLI/6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.md",
        "TLI/6.6_Delitos_Informaticos_y_Matriz_Mitigacion.md"
    ]

    for md_f in md_files:
        if os.path.exists(md_f):
            print(f"Appending {md_f} to consolidated memory...")
            with open(md_f, 'r', encoding='utf-8') as f:
                content = f.read()
            parse_md_to_docx(content, doc)
            doc.add_page_break()

    doc.save(consolidated_path)
    print(f"Consolidated memory successfully generated at: {consolidated_path}")

if __name__ == '__main__':
    os.makedirs('wordTLI', exist_ok=True)
    mapping = [
        ("TLI/6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.md", "wordTLI/6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.docx"),
        ("TLI/6.2_Justificacion_Tecnico_Legal_Criptografia.md", "wordTLI/6.2_Justificacion_Tecnico_Legal_Criptografia.docx"),
        ("TLI/6.3_Contrato_Desarrollo_Software_y_SLA.md", "wordTLI/6.3_Contrato_Desarrollo_Software_y_SLA.docx"),
        ("TLI/6.4_Terminos_Condiciones_y_EULA_SaaS.md", "wordTLI/6.4_Terminos_Condiciones_y_EULA_SaaS.docx"),
        ("TLI/6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.md", "wordTLI/6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.docx"),
        ("TLI/6.6_Delitos_Informaticos_y_Matriz_Mitigacion.md", "wordTLI/6.6_Delitos_Informaticos_y_Matriz_Mitigacion.docx"),
    ]
    for md_f, docx_f in mapping:
        build_individual_doc(md_f, docx_f)
    
    build_consolidated_chapter_vi()
    print("ALL WORD DOCUMENTS SUCCESSFULLY GENERATED!")
