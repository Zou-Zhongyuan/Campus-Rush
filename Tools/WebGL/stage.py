"""Stage only the shipping WebGL files for GitHub Pages, excluding Unity diagnostics."""
from pathlib import Path
import gzip
import hashlib
import json
import re
import shutil
import sys

base = Path(__file__).resolve().parent
project = base.parents[1]
build = Path(sys.argv[1]) if len(sys.argv) > 1 else project / 'Builds/WebGL'
site = Path(sys.argv[2]) if len(sys.argv) > 2 else project / 'Builds/Pages'
if site.exists() and any(site.iterdir()):
    raise SystemExit('Provide an empty output directory to avoid stale files.')
site.mkdir(parents=True, exist_ok=True)
(site / 'Build').mkdir()
manifest = {}
html = (build / 'index.html').read_text()
manifest['version'] = re.search(r'productVersion: "([^"]+)"', html)[1]
for key, tail in [('loader', 'loader.js'), ('framework', 'framework.js.unityweb'),
                  ('wasm', 'wasm.unityweb'), ('data', 'data.unityweb')]:
    matches = [f for f in (build / 'Build').glob('*.' + tail) if f.name in html]
    if len(matches) != 1 or not matches[0].stat().st_size:
        raise SystemExit(f'Incomplete WebGL build ({key}). Use BuildGame.Build with -campusTarget webgl.')
    file = matches[0]
    if key != 'loader':
        with gzip.open(file, 'rb') as src:
            payload = src.read()
        if key == 'wasm' and not payload.startswith(b'\x00asm'):
            raise SystemExit('Invalid WebAssembly module')
    shutil.copyfile(file, site / 'Build' / file.name)
    manifest[key] = 'Build/' + file.name

for icon in ['burger.png', 'rice.png', 'boba.png', 'coffee.png']:
    shutil.copyfile(project / 'Assets/Resources/UiArt' / icon, site / icon)
shutil.copyfile(project / 'Assets/Sprites/KenneyTinyCity/tilemap_packed.png', site / 'riders.png')
shutil.copyfile(base / 'OFL.txt', site / 'OFL.txt')
(site / '.nojekyll').touch()
template = base / 'site'
page = (template / 'index.html').read_text()
if f"v{manifest['version']}" not in page:
    raise SystemExit('Update desktop download links to match the new game version.')
for name in ['touch.js', 'game.js', 'style.css']:
    data = (template / name).read_text()
    if name == 'game.js':
        data = data.replace('/* BUILD_FILES */ null', json.dumps(manifest))
    filename = hashlib.sha256(data.encode()).hexdigest()[:12] + '.' + name
    page = page.replace('"' + name + '"', '"' + filename + '"')
    (site / filename).write_text(data)
(site / 'index.html').write_text(page)
print('Staged', site, manifest)
