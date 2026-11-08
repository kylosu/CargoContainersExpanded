from pathlib import Path
from PIL import Image
import hashlib

root = Path(__file__).resolve().parents[2]
source_dir = root / 'artwork/medieval-cellar'
views = [
    ('cellar-east-master.png', '3319af24be5a3ef1d67f5799fd47619d9512e6a526c5258b0c70c44e3f6a3103', 'FreightCrateHalf/Container_east.png'),
    ('glacite-south-master.png', 'cee6a6b8e3f0c22386e00eab431ac2d532bd6495ecd2f033f8d245e8b81c3327', 'GlaciteCrate/Container_south.png'),
    ('glacite-east-master.png', 'b3c1174280a26ffd5f05e0bf9c012b26994aa04de2320c0634162dd53f10c836', 'GlaciteCrate/Container_east.png'),
]
for source_name, digest, destination in views:
    source = source_dir / source_name
    assert hashlib.sha256(source.read_bytes()).hexdigest() == digest
    image = Image.open(source).convert('RGBA').resize((292, 292), Image.Resampling.LANCZOS)
    canvas = Image.new('RGBA', (512, 512), (0, 0, 0, 0))
    canvas.paste(image, (110, 110))
    output = root / 'Textures/Things/Building/Medieval' / destination
    output.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(output)
