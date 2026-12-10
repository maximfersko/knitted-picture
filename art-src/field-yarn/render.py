"""Render the authored GLB mesh and embedded normal/roughness maps, no runtime changes.
Blender --background --python art-src/field-yarn/render.py
Then: python3 art-src/field-yarn/finish.py (Pillow).
"""
import bpy
import colorsys
from pathlib import Path
from mathutils import Vector

HERE = Path(__file__).resolve().parent
RAW = Path('/tmp/field-yarn-render')
RAW.mkdir(parents=True, exist_ok=True)
COLORS = ['FFFFFF','26262E','8C9198','E8333A','FF8A1F','FFD419',
          '2DB34A','4CC3F5','2552D9','B04FD8','FF6FB7','8A5530']
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(HERE / 'field-yarn.glb'))
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 48
scene.cycles.use_denoising = True
scene.render.resolution_x = scene.render.resolution_y = 512
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'Standard'
scene.view_settings.exposure = -.65

# Keep actual texture variation and normal/roughness wiring. Only replace red pigment.
tints = []
for mat in bpy.data.materials:
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    base = next(n for n in nodes if n.type == 'TEX_IMAGE' and n.image and 'basecolor' in n.image.name)
    separate = nodes.new('ShaderNodeSeparateColor')
    links.new(base.outputs['Color'], separate.inputs['Color'])
    neutral = nodes.new('ShaderNodeMath')
    neutral.operation = 'MULTIPLY'
    neutral.use_clamp = True
    neutral.inputs[1].default_value = 1.8
    links.new(separate.outputs['Red'], neutral.inputs[0])
    tint = nodes.new('ShaderNodeMixRGB')
    tint.blend_type = 'MULTIPLY'
    tint.inputs[0].default_value = 1
    links.new(neutral.outputs[0], tint.inputs[1])
    links.new(tint.outputs[0], bsdf.inputs['Base Color'])
    tints.append(tint)

world = bpy.data.worlds.new('Neutral diffuse studio')
world.use_nodes = True
scene.world = world
background = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
background.inputs['Color'].default_value = (1, 1, 1, 1)
background.inputs['Strength'].default_value = .65
def aim(obj):
    obj.rotation_euler = (Vector((0,0,.5))-obj.location).to_track_quat('-Z','Y').to_euler()
for position, power in [((-3,-4,6),400), ((4,1,4),180)]:
    data = bpy.data.lights.new('Large softbox', 'AREA')
    data.energy, data.size = power, 4
    obj = bpy.data.objects.new('Large softbox', data)
    scene.collection.objects.link(obj)
    obj.location = position
    aim(obj)
data = bpy.data.cameras.new('Front diagonal windings')
data.type, data.ortho_scale = 'ORTHO', 1.3
camera = bpy.data.objects.new('Front diagonal windings', data)
scene.collection.objects.link(camera)
camera.location = (0,-4,1.4)
aim(camera)
scene.camera = camera
def linear(v):
    return v/12.92 if v <= .04045 else ((v+.055)/1.055)**2.4
for index, hex_color in enumerate(COLORS):
    rgb = tuple(int(hex_color[i:i+2],16)/255 for i in (0,2,4))
    h,s,v = colorsys.rgb_to_hsv(*rgb)
    rgb = colorsys.hsv_to_rgb(h,min(1,s*1.15),min(1,v*1.04+.01))
    for tint in tints:
        tint.inputs[2].default_value = (*map(linear,rgb),1)
    scene.render.filepath = str(RAW / ('ball_'+str(index)+'.png'))
    bpy.ops.render.render(write_still=True)
    print('FIELD_YARN_READY',index,flush=True)
bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'field-yarn.blend'))
