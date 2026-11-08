from pathlib import Path
from PIL import Image
import hashlib

root = Path(__file__).resolve().parents[2]
source = root / 'artwork/medieval-cellar/cellar-doors-2x2-master.png'
output = root / 'Textures/Things/Building/Medieval/FreightCrateHalf/Container_south.png'
assert hashlib.sha256(source.read_bytes()).hexdigest() == '2f49f6361e6be99ea9280860d8131a5cbae70a90a0c85b8d87b82eba3f34e7db'
image = Image.open(source).convert('RGBA').resize((292, 292), Image.Resampling.LANCZOS)
canvas = Image.new('RGBA', (512, 512), (0, 0, 0, 0))
canvas.paste(image, (110, 110))
output.parent.mkdir(parents=True, exist_ok=True)
canvas.save(output)
