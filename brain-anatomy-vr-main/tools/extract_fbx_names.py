import re
from pathlib import Path

fbx = Path(__file__).resolve().parents[1] / "Assets/Project/Models/blender-brain-opt.fbx"
data = fbx.read_bytes()
strings = re.findall(rb"[\x20-\x7e]{4,}", data)

valid = set()
for raw in strings:
    t = raw.decode("ascii", "ignore")
    if len(t) < 4 or len(t) > 55:
        continue
    if not t[0].isupper():
        continue
    if re.search(r"[{}\\]|FBX|Blender|Material|Geometry|Deform|Shape|Layer|NodeAttribute", t):
        continue
    if re.match(r"^[A-Za-z][A-Za-z0-9 .,'\-]+(\.(L|R|CL|CR|M))?$", t):
        if " " in t or re.search(r"\.(L|R|CL|CR|M)$", t) or t in ("Amygdala", "Fornix"):
            valid.add(t)

bad = re.compile(r"^[A-Z0-9]{1,3}\.[LR]$")
clean = sorted(x for x in valid if not bad.match(x))

out = Path(__file__).resolve().parents[1] / "brain_mesh_names.txt"
out.write_text("\n".join(clean), encoding="utf-8")
print(len(clean))
for x in clean:
    print(x)
