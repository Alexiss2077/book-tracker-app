import os
import base64
import time
import requests
from PIL import Image

os.makedirs('TLI/diagramas/png', exist_ok=True)
mmd_dir = 'TLI/diagramas/mmd'
png_dir = 'TLI/diagramas/png'

mmd_files = sorted([f for f in os.listdir(mmd_dir) if f.endswith('.mmd')])
print(f"Found {len(mmd_files)} mermaid files to render.")

for mmd_file in mmd_files:
    base_name = os.path.splitext(mmd_file)[0]
    mmd_path = os.path.join(mmd_dir, mmd_file)
    png_path = os.path.join(png_dir, f"{base_name}.png")
    
    with open(mmd_path, 'r', encoding='utf-8') as f:
        code = f.read().strip()
        
    b64 = base64.urlsafe_b64encode(code.encode('utf-8')).decode('ascii')
    url = f"https://mermaid.ink/img/{b64}?bgColor=white"
    
    print(f"Rendering {mmd_file}...")
    success = False
    for attempt in range(3):
        try:
            resp = requests.get(url, timeout=15)
            if resp.status_code == 200 and len(resp.content) > 500:
                with open(png_path, 'wb') as pf:
                    pf.write(resp.content)
                # Verify with PIL
                img = Image.open(png_path)
                print(f"  [OK] Saved: {png_path} ({img.size[0]}x{img.size[1]}px, {len(resp.content)} bytes)")
                success = True
                break
            else:
                print(f"  [Attempt {attempt+1}] Status {resp.status_code}, length {len(resp.content)}. Retrying...")
                time.sleep(1)
        except Exception as e:
            print(f"  [Attempt {attempt+1}] Error: {e}. Retrying...")
            time.sleep(1)
            
    if not success:
        print(f"  [FAIL] Could not render {mmd_file}")

print("RENDERING PROCESS FINISHED!")
