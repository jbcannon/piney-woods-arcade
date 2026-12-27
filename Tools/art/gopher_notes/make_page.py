"""Rebuild index.html: each field note beside its picture (or its prompt if the picture is missing).
Run from Tools/art:  python gopher_notes/make_page.py"""
import re, os, html
D = os.path.dirname(os.path.abspath(__file__))
cs = open(os.path.join(D, "../../../Assets/Games/PocketGopher/Scripts/GopherGame.cs"), encoding="utf-8").read()
block = cs[cs.index("public string[] fieldNotes"):]
notes = re.findall(r'^\s*"(.*)",\s*$', block[:block.index("};")], re.M)
prompts = open(os.path.join(D, "gemini_prompts.txt"), encoding="utf-8").read()
items = [("1-2", "Pocket gopher lifestyle", "1_pocket_gopher_lifestyle.png"),
         ("3-4", "Cotton rats", "2_cotton_rats.png"),
         ("5-6", "Fossil limestone", "3_fossil_limestone.png"),
         ("7-8", "Wild hogs", "4_wild_hogs.png"),
         ("9-10", "The glow", "5_the_glow.png")]
rows = []
for i, ((lv, name, fn), text) in enumerate(zip(items, notes), 1):
    if os.path.exists(os.path.join(D, fn)):
        pic = f'<img src="{fn}">'
    else:
        m = re.search(rf"=== {i}\..*?===\n(.*?)(?=\n===|\Z)", prompts, re.S)
        pic = f'<div class="todo"><b>PICTURE NEEDED ({fn})</b><pre>{html.escape(m.group(1).strip() if m else "")}</pre></div>'
    rows.append(f'<div class="card"><div class="pic">{pic}</div><div class="txt"><h2>{i}. {name} <span>levels {lv}</span></h2><p>{html.escape(text)}</p><small>{len(text)} characters</small></div></div>')
page = """<!DOCTYPE html><html><head><meta charset="utf-8"><title>Pocket Gopher field notes</title><style>
body{background:#2a2018;color:#f0e6d0;font-family:sans-serif;max-width:1100px;margin:auto;padding:20px}
.card{display:flex;gap:24px;background:#3b2d22;border-radius:8px;padding:16px;margin:16px 0;align-items:center}
.pic{flex:0 0 420px}.pic img{width:420px;image-rendering:pixelated;border-radius:4px}
.todo{border:2px dashed #c9a060;padding:10px;font-size:11px}.todo pre{white-space:pre-wrap;font-family:inherit}
h2{margin:0 0 8px;color:#ffd27a}h2 span{font-size:14px;color:#b9a888;font-weight:normal}
p{font-family:monospace;font-size:15px;line-height:1.5}small{color:#9a8a70}
</style></head><body><h1>Pocket Gopher field notes (one per 2 levels)</h1>""" + "".join(rows) + "</body></html>"
open(os.path.join(D, "index.html"), "w", encoding="utf-8").write(page)
print("page rebuilt")
