"""Match the existing FieldYarn optical contract from the actual transparent renders."""
from pathlib import Path
from PIL import Image

RAW = Path('/tmp/field-yarn-render')
OUT = Path(__file__).resolve().parents[2] / 'Assets/Resources/FieldYarn'
sample = Image.open(RAW/'ball_0.png').convert('RGBA')
bounds = sample.getchannel('A').point(lambda a: 255 if a > 8 else 0).getbbox()
scale = (256*.85)/(bounds[2]-bounds[0])
size = tuple(round(n*scale) for n in sample.size)
center = ((bounds[0]+bounds[2])/2*scale, (bounds[1]+bounds[3])/2*scale)
position = (round(128-center[0]), round(256*229/480-center[1]))
for i in range(12):
    im = Image.open(RAW/('ball_'+str(i)+'.png')).convert('RGBA')
    im = im.resize(size,Image.Resampling.LANCZOS)
    canvas = Image.new('RGBA',(256,256))
    canvas.paste(im,position)
    canvas.save(OUT/('ball_'+str(i)+'.png'))
    print(i,canvas.getchannel('A').point(lambda a: 255 if a>8 else 0).getbbox())
