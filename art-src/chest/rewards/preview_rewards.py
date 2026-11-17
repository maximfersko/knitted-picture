"""Produce small visual checks and animation from the exported reward meshes."""
import bpy, math
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3]; PRE=ROOT/'docs/art/chest/rewards'; TMP=Path('/private/tmp/reward-preview')
TMP.mkdir(exist_ok=True)
original=bpy.context.window.scene
scene=bpy.data.scenes.get('Workshop rewards preview')
bpy.context.window.scene=scene
models={o.name:o for o in scene.objects if o.name in ('Coin','Scissors','Slot','Undo','Time','Yarn')}
for obj in models.values(): obj.hide_render=True
scene.render.image_settings.file_format='PNG'; scene.cycles.samples=12
scene.render.resolution_x=240; scene.render.resolution_y=240
mat=models['Yarn'].data.materials[0]; base=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and 'rewards_basecolor' in n.image.name)
original_image=base.image
models['Yarn'].hide_render=False
for name in ('plain','melange','sparkle','rainbow','golden'):
    base.image=bpy.data.images.load(str(TMP/(name+'.png')),check_existing=False)
    scene.render.filepath=str(PRE/('yarn-'+name+'.png')); bpy.ops.render.render(write_still=True)
base.image=original_image
for name in ('Coin','Time','Yarn'): models[name].hide_render=False
scene.render.resolution_x=600; scene.render.resolution_y=600; scene.cycles.samples=8
scene.camera.data.ortho_scale=6.4; scene.camera.location=(0,0,10); scene.camera.rotation_euler=(0,0,0)
scene.camera.rotation_euler=(Vector((0,0,0))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
for frame in range(48):
    for i,name in enumerate(('Coin','Time','Yarn')):
        obj=models[name]; start=2+i*2; t=max(0,min(1,(frame-start)/11))
        obj.hide_render=frame<start
        u=1-(1-t)**3
        x=(i-1)*1.55*u; y=1.7+(-2.45)*u + .42*math.sin(math.pi*t)
        if frame>23 and i==1:
            select=min(1,(frame-23)/4); y += .20*select
            if frame>29:
                transfer=min(1,(frame-29)/9); x += 2.05*transfer; y += 2.3*transfer
        settle=math.sin(min(1,max(0,(frame-start-11)/4))*math.pi)*.08 if frame>=start+11 else 0
        obj.location=(x,y+settle,0)
        obj.scale=(.58,.58,.58)
        obj.rotation_euler=(math.radians(18+15*(1-t)),math.radians(-24+30*(1-t)),math.radians((1-t)*(-25+i*25)))
    scene.render.filepath=str(TMP/('frame-%03d.png'%frame)); bpy.ops.render.render(write_still=True)
for obj in models.values(): obj.location=(0,0,0); obj.rotation_euler=(0,0,0); obj.scale=(1,1,1); obj.hide_render=False
scene.camera.data.ortho_scale=2.15; scene.camera.location=(2.2,-3.2,7.5); scene.camera.rotation_euler=(Vector((0,0,0))-scene.camera.location).to_track_quat('-Z','Y').to_euler()
bpy.context.window.scene=original
print('Variant frames and motion frames ready')
