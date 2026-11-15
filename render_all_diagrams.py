import os
import time
from generate_report import DIAGRAMS, render_plantuml_to_png, DIAGRAM_DIR

print(f"=== BẮT ĐẦU RENDER {len(DIAGRAMS)} SƠ ĐỒ PLANTUML SANG PNG ===")
success_count = 0

for key, puml in DIAGRAMS.items():
    out_file = os.path.join(DIAGRAM_DIR, f"{key}.png")
    print(f"[{success_count + 1}/{len(DIAGRAMS)}] Đang xử lý: {key} ...")
    res = render_plantuml_to_png(puml, out_file)
    if res and os.path.exists(res):
        success_count += 1
    else:
        print(f"  [ERROR] Không thể render sơ đồ: {key}")
    time.sleep(0.5)

print(f"\n=== HOÀN THÀNH: {success_count}/{len(DIAGRAMS)} SƠ ĐỒ ĐÃ ĐƯỢC LƯU VÀO {DIAGRAM_DIR} ===")

