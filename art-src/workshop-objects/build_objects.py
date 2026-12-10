"""Build the gift, basket, and album workshop icon sources in Blender.

Run Blender in background with --python build_objects.py -- OUTPUT_DIRECTORY
followed by optional object names (gift, basket, album).
"""
import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = Path(args[0]).resolve() if args else Path.cwd() / 'workshop-objects-render'
OUT.mkdir(parents=True, exist_ok=True)
selected = set(args[1:])
unknown = selected - {'gift', 'basket', 'album'}
if unknown:
    raise ValueError(f'Unknown object names: {sorted(unknown)}')

def mat(name, hex_color, rough=0.75, fiber=False, metal=0):
    c = tuple((int(hex_color[i:i + 2], 16) / 255 for i in (0, 2, 4)))
    c = tuple((((v + 0.055) / 1.055) ** 2.4 if v > 0.04045 else v / 12.92 for v in c))
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*c, 1)
    m.use_nodes = True
    n = m.node_tree.nodes
    l = m.node_tree.links
    bs = n.get('Principled BSDF')
    bs.inputs['Base Color'].default_value = (*c, 1)
    bs.inputs['Roughness'].default_value = rough
    bs.inputs['Metallic'].default_value = metal
    bs.inputs['Specular IOR Level'].default_value = 0.22
    if fiber:
        noise = n.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 140
        noise.inputs['Detail'].default_value = 2
        bump = n.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value = 0.22
        bump.inputs['Distance'].default_value = 0.012
        l.new(noise.outputs['Fac'], bump.inputs['Height'])
        l.new(bump.outputs['Normal'], bs.inputs['Normal'])
        bs.inputs['Sheen Weight'].default_value = 0.22
    return m
ruby = mat('Ruby woven cloth', 'A42E43', fiber=True)
cream = mat('Ivory woven ribbon', 'EFE1C7', 0.65, True)
darkruby = mat('Ruby seam', '722638', fiber=True)
wood = mat('Warm wicker', 'B98B55', 0.8, True)
wood2 = mat('Honey rim', 'CCA675', 0.72, True)
inside = mat('Basket inner linen', 'D9C6A7', fiber=True)
paper = mat('Warm paper', 'F1E5CF', 0.9)
cover = mat('Sage cloth album', '57776A', fiber=True)
spine = mat('Dark sage spine', '355548', fiber=True)
gold = mat('Muted brass', 'BF9C56', 0.46, metal=0.35)

def apply(o, m):
    o.data.materials.append(m)
    if o.type == 'MESH':
        for p in o.data.polygons:
            p.use_smooth = True
    return o

def box(name, pos, size, m, bevel=0.08):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos)
    o = bpy.context.object
    o.name = name
    o.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    mod = o.modifiers.new('Soft stitched edges', 'BEVEL')
    mod.width = bevel
    mod.segments = 4
    o.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
    return apply(o, m)

def cord(name, points, r, m, closed=False):
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.resolution_u = 12
    cu.bevel_depth = r
    cu.bevel_resolution = 3
    sp = cu.splines.new('BEZIER')
    sp.bezier_points.add(len(points) - 1)
    for p, co in zip(sp.bezier_points, points):
        p.co = co
        p.handle_left_type = p.handle_right_type = 'AUTO'
    sp.use_cyclic_u = closed
    o = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(o)
    return apply(o, m)

def ellipse(name, rx, ry, z, r, m):
    return cord(name, [(rx * math.cos(i * math.tau / 16), ry * math.sin(i * math.tau / 16), z) for i in range(16)], r, m, True)

def ribbon(name, points, width, m):
    # Model ribbon as a woven strip with real thickness and rounded edges.
    verts = []
    for x, y, z in points:
        verts += [(x, y - width / 2, z), (x, y + width / 2, z)]
    faces = [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(len(points) - 1)]
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    sub = o.modifiers.new('Soft ribbon bend', 'SUBSURF')
    sub.levels = 2
    solid = o.modifiers.new('Ribbon thickness', 'SOLIDIFY')
    solid.thickness = 0.025
    bevel = o.modifiers.new('Ribbon edge', 'BEVEL')
    bevel.width = 0.018
    bevel.segments = 2
    return apply(o, m)

def gift():
    box('Padded ruby box', (0, 0, 0.62), (1.6, 1.42, 1.23), ruby, 0.16)
    box('Lid seam', (0, 0, 1.18), (1.68, 1.5, 0.075), darkruby, 0.06)
    box('Padded lid', (0, 0, 1.29), (1.72, 1.55, 0.21), ruby, 0.11)
    box('Front wrapping band', (0, -0.726, 0.64), (0.27, 0.045, 1.2), cream, 0.025)
    box('Back wrapping band', (0, 0.726, 0.64), (0.27, 0.045, 1.2), cream, 0.025)
    box('Side wrapping band', (-0.81, 0, 0.64), (0.045, 0.27, 1.2), cream, 0.025)
    box('Other side band', (0.81, 0, 0.64), (0.045, 0.27, 1.2), cream, 0.025)
    box('Top ribbon X', (0, 0, 1.408), (1.67, 0.27, 0.035), cream, 0.016)
    box('Top ribbon Y', (0, 0, 1.431), (0.27, 1.51, 0.035), cream, 0.016)
    ribbon('Left bow loop', [(0, 0, 1.49), (-0.32, 0, 1.93), (-0.74, 0.01, 1.87), (-0.73, 0.02, 1.53), (-0.39, 0.01, 1.42), (0, 0, 1.49)], 0.22, cream)
    ribbon('Right bow loop', [(0, 0, 1.49), (0.32, 0, 1.93), (0.74, 0.01, 1.87), (0.73, 0.02, 1.53), (0.39, 0.01, 1.42), (0, 0, 1.49)], 0.22, cream)
    box('Ribbon knot', (0, -0.02, 1.55), (0.3, 0.34, 0.25), cream, 0.095)
    ribbon('Left ribbon tail', [(-0.1, -0.04, 1.5), (-0.22, -0.13, 1.45), (-0.38, -0.24, 1.43), (-0.51, -0.36, 1.41)], 0.21, cream)
    ribbon('Right ribbon tail', [(0.1, 0.06, 1.49), (0.23, 0.18, 1.45), (0.38, 0.28, 1.43), (0.49, 0.41, 1.41)], 0.21, cream)

def basket():
    # The wall uses individual reeds so the basket remains open between them.
    bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=1.0, depth=0.16, location=(0, 0, 0.18))
    bottom = bpy.context.object
    bottom.name = 'Oval linen bottom'
    bottom.scale = (0.79, 0.58, 1.0)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel = bottom.modifiers.new('Soft covered edge', 'BEVEL')
    bevel.width = 0.04
    bevel.segments = 4
    bottom.modifiers.new('Weighted normals', 'WEIGHTED_NORMAL')
    apply(bottom, inside)
    for j in range(7):
        z = 0.18 + j * 0.105
        scale = 0.88 + 0.16 * j / 6
        ellipse('Horizontal woven reed', 0.94 * scale, 0.69 * scale, z, 0.039, wood if j % 2 else wood2)
    for i in range(32):
        a = i * math.tau / 32
        pts = []
        for j in range(13):
            t = j / 12
            radial = 1 + 0.022 * math.cos(j * math.pi)
            pts.append((0.94 * (0.88 + 0.16 * t) * math.cos(a) * radial, 0.69 * (0.88 + 0.16 * t) * math.sin(a) * radial, 0.14 + 0.72 * t))
        cord('Upright wicker strand', pts, 0.031, wood)
    ellipse('Thick braided rim', 1.0, 0.735, 0.87, 0.075, wood2)
    ellipse('Inner rim binding', 0.91, 0.65, 0.87, 0.027, cream)
    cord('Handle', [(-0.83, 0.2, 0.78), (-0.86, 0.22, 1.3), (-0.63, 0.24, 1.76), (0, 0.25, 1.97), (0.63, 0.24, 1.76), (0.86, 0.22, 1.3), (0.83, 0.2, 0.78)], 0.085, wood2)
    for side in (-1, 1):
        for j in range(4):
            cord('Handle fastening', [(side * 0.86, 0.1 + j * 0.03, 0.73), (side * 0.93, 0.1 + j * 0.03, 0.82), (side * 0.86, 0.1 + j * 0.03, 0.92)], 0.018, cream)

def album():
    # The raised cream embroidery remains readable when downsampled.
    box('Page block', (0, 0, 0.23), (1.43, 1.75, 0.28), paper, 0.045)
    box('Bottom cover', (0, 0, 0.055), (1.62, 1.94, 0.12), cover, 0.07)
    box('Top padded cover', (0, 0, 0.425), (1.64, 1.97, 0.16), cover, 0.08)
    box('Bound rounded spine', (-0.745, 0, 0.24), (0.22, 1.95, 0.43), spine, 0.095)
    for j in range(4):
        z = 0.125 + j * 0.054
        cord('Page edges', [(-0.61, -0.883, z), (0.68, -0.883, z)], 0.006, inside)
    for y in (-0.68, 0.68):
        box('Brass corner cap', (0.7, y, 0.518), (0.13, 0.25, 0.035), gold, 0.025)
    ellipse('Yarn embroidery ring', 0.32, 0.32, 0.517, 0.02, cream)
    for j in range(4):
        x = -0.22 + j * 0.14
        cord('Embroidered winding', [(x, -0.21, 0.526), (x - 0.07, 0, 0.528), (x, 0.23, 0.526)], 0.017, cream)
    cord('Embroidered loose tail', [(0.23, -0.22, 0.526), (0.38, -0.33, 0.526), (0.43, -0.22, 0.526)], 0.019, cream)
    for j in range(14):
        y = -0.82 + j * 0.125
        cord('Spine stitching', [(-0.59, y, 0.514), (-0.59, y + 0.055, 0.514)], 0.008, cream)
scene = bpy.context.scene
if scene.world is None:
    scene.world = bpy.data.worlds.new('Studio fill')
for name, build in [('gift', gift), ('basket', basket), ('album', album)]:
    if selected and name not in selected:
        continue
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    build()
    objects = [o for o in scene.objects if o.type in ('MESH', 'CURVE')]
    bpy.context.view_layer.update()
    bounds = [o.matrix_world @ Vector(v) for o in objects for v in o.bound_box]
    lo = Vector(tuple((min((v[i] for v in bounds)) for i in range(3))))
    hi = Vector(tuple((max((v[i] for v in bounds)) for i in range(3))))
    center = (lo + hi) / 2
    extent = max(hi - lo)
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    scene.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = extent * 1.4
    view = Vector((2.6, -4.8, 3.0 if name != 'album' else 6.4)).normalized()
    cam.location = center + view * extent * 4
    cam.rotation_euler = (center - cam.location).to_track_quat('-Z', 'Y').to_euler()
    for label, position, energy, size in [('Large softbox', (-3, -4, 6), 70, 4), ('Soft fill', (4, -1, 3), 20, 4)]:
        light = bpy.data.lights.new(label, 'AREA')
        light.energy = energy * extent * extent
        light.size = size * extent
        o = bpy.data.objects.new(label, light)
        scene.collection.objects.link(o)
        o.location = center + Vector(position) * extent
        o.rotation_euler = (center - o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 24 if name == "basket" else 48
    scene.cycles.use_denoising = True
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.view_settings.view_transform = 'Standard'
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.85, 0.85, 0.85, 1)
    scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.55
    scene.render.filepath = str(OUT / (name + '.png'))
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT / (name + '.blend')))
    bpy.ops.render.render(write_still=True)
    print('READY', name, flush=True)
