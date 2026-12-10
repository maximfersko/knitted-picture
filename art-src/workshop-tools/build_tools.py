"""Six original workshop miniatures, rendered independently of existing chest/gift sources.
Run: Blender --background --python art-src/workshop-tools/build_tools.py
To rebuild selected renders, add -- followed by the icon names.
"""
import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/Resources/ItemIcons/WorkshopV2'
ART = ROOT / 'art-src/workshop-tools'
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.render.resolution_x = 256
scene.render.resolution_y = 256
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
scene.view_settings.view_transform = 'AgX'


def material(name, color, metallic=0, rough=.62):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    # Author colors in sRGB; node values are linear.
    rgb = [v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4 for v in color]
    bsdf.inputs['Base Color'].default_value = (*rgb, 1)
    bsdf.inputs['Metallic'].default_value = metallic
    bsdf.inputs['Roughness'].default_value = rough
    return mat


teal = material('Matte glazed sage', (.26, .53, .49))
cream = material('Warm ivory cotton', (.93, .86, .71))
wood = material('Honey beech', (.65, .40, .22))
wood_light = material('Cut beech edge', (.80, .57, .33))
steel = material('Satin steel', (.67, .73, .72), .52, .47)
gold = material('Brushed warm brass', (.91, .65, .22), .45, .48)
gold_light = material('Pale brass edge', (1, .80, .40), .32, .48)
ink = material('Recess warm umber', (.22, .18, .13))
parts = []


def finish_part(obj, mat, bevel=0):
    obj.data.materials.append(mat)
    if bevel:
        modifier = obj.modifiers.new('Rounded workshop edges', 'BEVEL')
        modifier.width = bevel
        modifier.segments = 4
    if obj.type == 'MESH':
        modifier = obj.modifiers.new('Weighted corner normals', 'WEIGHTED_NORMAL')
        modifier.keep_sharp = True
    parts.append(obj)
    return obj


def cube(loc, size, mat, bevel=.05):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
    obj = bpy.context.object
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish_part(obj, mat, bevel)


def cylinder(loc, radius, depth, mat, rotation=(0, 0, 0), bevel=.025):
    bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=radius, depth=depth, location=loc, rotation=rotation)
    return finish_part(bpy.context.object, mat, bevel)


def torus(loc, radius, tube, mat, rotation=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_torus_add(major_segments=64, minor_segments=12,
        major_radius=radius, minor_radius=tube, location=loc, rotation=rotation)
    obj = bpy.context.object
    obj.scale = scale
    for p in obj.data.polygons:
        p.use_smooth = True
    return finish_part(obj, mat)


def shape(points, bottom, top, mat, bevel=.035):
    n = len(points)
    verts = [(x, y, z) for z in (bottom, top) for x, y in points]
    faces = [tuple(reversed(range(n))), tuple(range(n, 2*n))]
    faces.extend((i, (i+1) % n, (i+1) % n+n, i+n) for i in range(n))
    mesh = bpy.data.meshes.new('Silhouette')
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new('Hand finished part', mesh)
    scene.collection.objects.link(obj)
    return finish_part(obj, mat, bevel)


def cord(points, radius, mat):
    curve = bpy.data.curves.new('Continuous rounded strand', 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = radius
    curve.bevel_resolution = 4
    spline = curve.splines.new('POLY')
    spline.points.add(len(points)-1)
    for p, xyz in zip(spline.points, points):
        p.co = (*xyz, 1)
    obj = bpy.data.objects.new('Rounded strand', curve)
    scene.collection.objects.link(obj)
    parts.append(obj)
    curve.materials.append(mat)
    return obj


models = {}


def done(name):
    models[name] = list(parts)
    for p in parts:
        p.name = name + ':' + p.name
    parts.clear()


# Clearly open satin blades; two real handle holes remain visible at 24 points.
for side in (-1, 1):
    torus((side*.31, -.43, 0), .22, .074, teal, scale=(.90, 1.12, 1))
    cord([(side*.24, -.25, 0), (side*.12, -.10, 0), (0, .02, 0)], .067, teal)
    shape([(side*x, y) for x, y in [(-.075, -.08), (.10, -.06), (.28, .73), (.21, .94), (.12, .70)]],
          -.025 + (side+1)*.025, .065+(side+1)*.025, steel, .024)
cylinder((0, .015, .125), .085, .065, gold)
done('scissors')

# A cloth-covered return arrow with a brass tip and a clear opening at small sizes.
arrow_points = []
for i in range(49):
    angle = math.radians(-65 + i*177/48)
    arrow_points.append((.48*math.cos(angle), .48*math.sin(angle), .045))
cord(arrow_points, .124, teal)
end = Vector(arrow_points[-1]).to_2d()
direction = Vector((-.93, -.37))
normal = Vector((-direction.y, direction.x))
shape([tuple(end + direction*.38), tuple(end - direction*.10 + normal*.205),
       tuple(end - direction*.10 - normal*.205)], -.05, .135, gold_light, .035)
done('undo')

# Free wooden nest, with an unmistakable large ivory plus.
cube((0, 0, -.10), (1.25, 1.0, .19), wood, .12)
cube((0, 0, .005), (1.04, .79, .10), teal, .10)
for x in (-.55, .55): cube((x, 0, .08), (.16, .86, .25), wood_light, .065)
for y in (-.42, .42): cube((0, y, .08), (1.10, .16, .25), wood_light, .065)
cube((0, 0, .105), (.115, .47, .08), cream, .035)
cube((0, 0, .105), (.47, .115, .08), cream, .035)
done('slot')

# Mechanical stopwatch: generous dial, one hand, chunky crown and distinct silhouette.
cylinder((0, 0, 0), .61, .19, teal, bevel=.055)
cylinder((0, 0, .11), .51, .075, cream)
torus((0, 0, .14), .535, .047, gold_light)
cube((0, .72, .015), (.24, .20, .16), gold, .04)
cube((0, .835, .015), (.34, .12, .20), gold_light, .035)
for angle in (0, math.pi/2, math.pi, 3*math.pi/2):
    x, y = .4*math.sin(angle), .4*math.cos(angle)
    tick = cube((x, y, .169), (.045, .12, .025), ink, .01)
    tick.rotation_euler.z = -angle
cord([(0, -.12, .20), (0, .25, .20)], .035, teal)
cord([(0, 0, .205), (.19, -.10, .205)], .03, teal)
cylinder((0, 0, .215), .065, .035, gold)
done('time')

# Currency is a tangible four-hole brass button, rather than a tiny embossed glyph.
button = cylinder((0, 0, 0), .61, .18, gold, bevel=.04)
for x in (-.135, .135):
    for y in (-.135, .135):
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=.073, depth=.5, location=(x,y,0))
        cutter = bpy.context.object
        modifier = button.modifiers.new('Thread hole', 'BOOLEAN')
        modifier.operation = 'DIFFERENCE'
        modifier.object = cutter
        bpy.context.view_layer.objects.active = button
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        bpy.data.objects.remove(cutter, do_unlink=True)
torus((0, 0, .095), .48, .026, gold_light)
done('coin')

# A single friendly rounded star with broad faces and a softly bevelled brass edge.
points = []
for i in range(10):
    angle = math.pi/2 + i*math.pi/5
    radius = .72 if i % 2 == 0 else .355
    points.append((radius*math.cos(angle), radius*math.sin(angle)))
shape(points, -.105, .13, gold_light, .075)
done('star')

world = bpy.data.worlds.new('Warm diffuse workshop')
world.use_nodes = True
scene.world = world
background = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
background.inputs['Color'].default_value = (.78, .74, .66, 1)
background.inputs['Strength'].default_value = .45


def aim(obj, point):
    obj.rotation_euler = (Vector(point)-obj.location).to_track_quat('-Z', 'Y').to_euler()


for loc, power, size, color in [((-3,-4,6), 420, 4.5, (1,.90,.76)), ((4,1,5), 260, 4, (.85,.93,1)), ((0,4,3),120,3,(1,.91,.77))]:
    data = bpy.data.lights.new('Large softbox', 'AREA')
    data.energy, data.size, data.color = power, size, color
    obj = bpy.data.objects.new('Large softbox', data)
    scene.collection.objects.link(obj)
    obj.location = loc
    aim(obj, (0,0,0))
camera_data = bpy.data.cameras.new('Shared orthographic miniature camera')
camera = bpy.data.objects.new('Shared orthographic miniature camera', camera_data)
scene.collection.objects.link(camera)
camera.location = (1.4, -2.0, 8)
aim(camera, (0,0,0))
camera_data.type = 'ORTHO'
camera_data.ortho_scale = 1.93
scene.camera = camera
selected = set(sys.argv[sys.argv.index('--') + 1:]) if '--' in sys.argv else set(models)
if selected - models.keys():
    raise ValueError(f'Unknown workshop icons: {sorted(selected - models.keys())}')
for name, objects in models.items():
    if name not in selected:
        continue
    for other_objects in models.values():
        for obj in other_objects: obj.hide_render = obj not in objects
    scene.render.filepath = str(OUT / (name+'.png'))
    bpy.ops.render.render(write_still=True)
    print('WORKSHOP_RENDER', name, flush=True)
for objects in models.values():
    for obj in objects: obj.hide_render = False
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'workshop_tools.blend'))
print('Workshop six ready', flush=True)
