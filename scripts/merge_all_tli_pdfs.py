import os
from pypdf import PdfWriter, PdfReader

pdf_files = [
    ("6.1_Aviso_de_Privacidad_y_Fundamentacion_Constitucional.pdf", "6.1 Tratamiento de Datos Personales, Art. 16 y Aviso de Privacidad"),
    ("6.2_Justificacion_Tecnico_Legal_Criptografia.pdf", "6.2 Dictamen Técnico-Jurídico de Criptografía Obligatoria"),
    ("6.3_Contrato_Desarrollo_Software_y_SLA.pdf", "6.3 Contrato de Desarrollo de Software a Medida y SLA"),
    ("6.4_Terminos_Condiciones_y_EULA_SaaS.pdf", "6.4 Términos y Condiciones de Uso, Licencia EULA y SaaS"),
    ("6.5_Expediente_INDAUTOR_y_Dictamen_Licencias.pdf", "6.5 Expediente de Registro ante INDAUTOR y Dictamen Multi-SGBD"),
    ("6.6_Delitos_Informaticos_y_Matriz_Mitigacion.pdf", "6.6 Delitos Informáticos y Matriz de Mitigación Técnica Multidisciplinaria")
]

output_merged_path = "TLI/TLI_Consolidado_Todos_Los_Entregables.pdf"
print(f"Merging all TLI PDFs into: {output_merged_path}")

writer = PdfWriter()

# First, let's extract the official cover page and intro from Capitulo_VI
capitulo_vi_path = "TLI/Capitulo_VI_Gestion_Normativa_Juridica_y_Contractual_TLI.pdf"
if os.path.exists(capitulo_vi_path):
    print("Adding official cover page and chapter introduction from Capitulo_VI...")
    reader = PdfReader(capitulo_vi_path)
    # The first 2 pages are the cover page and introductory traceability diagram
    writer.append(capitulo_vi_path, pages=(0, 2), outline_item="Portada Institucional y Trazabilidad Multidisciplinaria")

for filename, outline_title in pdf_files:
    filepath = os.path.join("TLI", filename)
    if os.path.exists(filepath):
        print(f"Appending {filename} ({outline_title})...")
        writer.append(filepath, outline_item=outline_title)
    else:
        print(f"Warning: {filepath} not found!")

with open(output_merged_path, "wb") as f_out:
    writer.write(f_out)
writer.close()

reader_final = PdfReader(output_merged_path)
print(f"SUCCESS! Merged PDF created at: {output_merged_path}")
print(f"Total pages: {len(reader_final.pages)}, File size: {os.path.getsize(output_merged_path)} bytes")
