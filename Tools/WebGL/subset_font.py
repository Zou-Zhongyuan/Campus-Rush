"""Regenerate the browser-only font with fonttools and an upstream Noto Sans SC TTF."""

import hashlib
import json
from pathlib import Path
import sys

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

out = Path(__file__).resolve().parent
assets = out.parents[1] / "Assets"
source = Path(sys.argv[1])
raw = source.read_bytes()
blob = hashlib.sha1(b"blob %d\0" % len(raw) + raw).hexdigest()
if blob != "fb0637bafbcd804fe32152370a1225990745b4bc":
    raise SystemExit("Use the NotoSansSC[wght].ttf revision in the README.")

characters = set(chr(i) for i in range(32, 127))
for path in (assets / "Scripts").rglob("*.cs"):
    characters.update(path.read_text(encoding="utf-8-sig"))
for path in (assets / "Data").glob("*.json"):
    characters.update(json.dumps(json.loads(path.read_text(encoding="utf-8-sig")), ensure_ascii=False))
characters.update(" —–−…•×↑→↓←★☆￥？／ □■●○▶")
characters = {c for c in characters if c.isprintable() or c == "\u00a0"}
font = TTFont(source, recalcTimestamp=False)
missing = characters - set(map(chr, font.getBestCmap()))
if missing:
    print("Missing characters:", "".join(sorted(missing)))
options = subset.Options()
options.name_IDs += [13, 14]
options.hinting = False
subsetter = subset.Subsetter(options=options)
subsetter.populate(text="".join(sorted(characters)))
subsetter.subset(font)
instantiateVariableFont(font, {"wght": 500}, inplace=True)
for i, name in {1:"Campus UI", 2:"Regular", 3:"CampusUI-Regular-1", 4:"Campus UI Regular",
                6:"CampusUI-Regular", 16:"Campus UI", 17:"Regular"}.items():
    font["name"].removeNames(nameID=i)
    font["name"].setName(name, i, 3, 1, 0x409)
font.save(out / "CampusWeb.ttf")
print(len(font.getBestCmap()), "codepoints in CampusWeb.ttf")
