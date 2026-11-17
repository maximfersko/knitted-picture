"""Generate the shared PBR atlas. Yarn bands 5/6 are neutral tint masks; band 7 is gold."""
from PIL import Image
import math, random
from pathlib import Path
random.seed(17)
out=Path(__file__).resolve().parents[3]/'Assets/Resources/Chest/Rewards/Textures'
out.mkdir(parents=True,exist_ok=True)
base=Image.new('RGB',(1024,1024)); norm=Image.new('RGB',(1024,1024)); orm=Image.new('RGB',(1024,1024))
colors=[(204,157,67),(126,157,175),(145,99,65),(230,218,189),(77,116,118),(229,225,213),(205,202,193),(215,168,66)]
rough=[.31,.27,.66,.88,.72,.9,.9,.33]
metal=[.82,.8,.04,0,0,0,0,.85]
for y in range(1024):
    for x in range(1024):
        i=x//128
        # Fine, restrained relief survives sampling without turning into geometry noise.
        v=math.sin(y*.11+math.sin(x*.045)*.5)*2.0 if i in (2,3,4,5,6) else math.sin(x*.045+y*.018)*1.1
        noise=random.random()*1.8-0.9
        c=colors[i]
        base.putpixel((x,y),tuple(max(0,min(255,int(q+v+noise))) for q in c))
        nx=128+int(9*math.sin(x*.055)) if i in (3,4,5,6) else 128
        ny=128+int(9*math.cos(y*.11)) if i in (3,4,5,6) else 128
        norm.putpixel((x,y),(nx,ny,255))
        orm.putpixel((x,y),(245,int(rough[i]*255),int(metal[i]*255)))
base.save(out/'rewards_basecolor.png'); norm.save(out/'rewards_normal.png'); orm.save(out/'rewards_orm.png')
