from pathlib import Path
import sys
from PIL import Image

if len(sys.argv) < 4:
    raise SystemExit('Usage: pack_sprites.py RENDERS SPRITES ASSET [ASSET ...]')

source = Path(sys.argv[1])
destination=Path(sys.argv[2])
destination.mkdir(parents=True,exist_ok=True)
for name in sys.argv[3:]:
    with Image.open(source/(name+'.png')) as raw:
        rgba=raw.convert('RGBA')
    mask=rgba.getchannel('A')
    box=mask.point(lambda n:255 if n>12 else 0).getbbox()
    rgba=rgba.crop(box)
    rgba.thumbnail((218,218),Image.Resampling.LANCZOS)
    card=Image.new('RGBA',(256,256))
    card.alpha_composite(rgba,((256-rgba.width)//2,(256-rgba.height)//2))
    card.save(destination/(name+'.png'),optimize=True)
