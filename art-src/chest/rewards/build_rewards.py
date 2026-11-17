"""Build exportable workshop rewards in a separate scene; never edit the chest scene."""
import bpy, bmesh, math, os
from mathutils import Vector
from pathlib import Path

ROOT=Path(__file__).resolve().parents[3]
OUT=ROOT/'Assets/Resources/Chest/Rewards'
ART=ROOT/'art-src/chest/rewards'
PRE=ROOT/'docs/art/chest/rewards'
original_scene=bpy.context.window.scene
replace_original=original_scene.name.startswith('Workshop rewards preview')
scene=bpy.data.scenes.new('Workshop rewards build')
bpy.context.window.scene=scene
for old in list(bpy.data.scenes):
    if old != scene and old.name.startswith('Workshop rewards preview'):
        for obj in list(old.objects): bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.scenes.remove(old)
scene.name='Workshop rewards preview'
if replace_original: original_scene=scene
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.render.resolution_x=360; scene.render.resolution_y=360; scene.render.resolution_percentage=100
scene.render.film_transparent=True
scene.view_settings.view_transform='AgX'

atlas=bpy.data.materials.new('Rewards atlas'); atlas.use_nodes=True
nodes=atlas.node_tree.nodes; links=atlas.node_tree.links
bsdf=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
def image_node(filename, linear=False):
    n=nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(str(OUT/'Textures'/filename), check_existing=True)
    n.image.reload()
    if linear: n.image.colorspace_settings.name='Non-Color'
    return n
base=image_node('rewards_basecolor.png'); links.new(base.outputs['Color'],bsdf.inputs['Base Color'])
normal=image_node('rewards_normal.png',True); norm=nodes.new('ShaderNodeNormalMap'); links.new(normal.outputs['Color'],norm.inputs['Color']); links.new(norm.outputs['Normal'],bsdf.inputs['Normal'])
orm=image_node('rewards_orm.png',True); separate=nodes.new('ShaderNodeSeparateColor'); links.new(orm.outputs['Color'],separate.inputs['Color']); links.new(separate.outputs['Green'],bsdf.inputs['Roughness']); links.new(separate.outputs['Blue'],bsdf.inputs['Metallic'])

parts=[]
def configure(obj,band):
    obj.data.materials.clear(); obj.data.materials.append(atlas)
    if obj.type=='MESH':
        for poly in obj.data.polygons: poly.use_smooth=True
        while obj.data.uv_layers: obj.data.uv_layers.remove(obj.data.uv_layers[0])
        uv=obj.data.uv_layers.new(name='Atlas').data
        for poly in obj.data.polygons:
            for li in poly.loop_indices:
                v=obj.data.vertices[obj.data.loops[li].vertex_index].co
                uv[li].uv=((band+.13+(.74*((v.x*.33+v.z*.17)%1)))/8, (.1+(.8*((v.y*.31+v.z*.19)%1))))
    parts.append(obj); return obj

def apply(obj):
    bpy.context.view_layer.objects.active=obj; obj.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.select_set(False)

def bevel(obj, amount=.06, segments=1):
    mod=obj.modifiers.new('Soft machined edge','BEVEL'); mod.width=amount; mod.segments=segments
    bpy.context.view_layer.objects.active=obj; bpy.ops.object.modifier_apply(modifier=mod.name)

def cube(pos,size,band,rot=(0,0,0),bevel_width=.05):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos, rotation=rot); obj=bpy.context.object; obj.scale=size; apply(obj)
    if bevel_width: bevel(obj,bevel_width,1)
    return configure(obj,band)

def ball(pos,size,band,segments=16,rings=8):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=pos); obj=bpy.context.object; obj.scale=size; apply(obj); return configure(obj,band)

def cylinder(pos,radius,depth,band,verts=32,rot=(0,0,0),bevel_width=.04):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=pos, rotation=rot); obj=bpy.context.object
    if bevel_width: bevel(obj,bevel_width,1)
    return configure(obj,band)

def torus(pos,major,minor,band,rot=(0,0,0),scale=(1,1,1),segments=16):
    bpy.ops.mesh.primitive_torus_add(major_segments=segments,minor_segments=5,location=pos,rotation=rot,major_radius=major,minor_radius=minor)
    obj=bpy.context.object; obj.scale=scale; apply(obj); return configure(obj,band)

def line(points,radius,band,closed=False,resolution=0):
    cu=bpy.data.curves.new('Rounded yarn','CURVE'); cu.dimensions='3D'; cu.resolution_u=1; cu.bevel_depth=radius; cu.bevel_resolution=resolution; cu.resolution_u=1
    sp=cu.splines.new('POLY'); sp.points.add(len(points)-1)
    for p,co in zip(sp.points,points): p.co=(*co,1)
    sp.use_cyclic_u=closed
    obj=bpy.data.objects.new('Thread',cu); scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True); bpy.context.view_layer.objects.active=obj; bpy.ops.object.convert(target='MESH')
    return configure(obj,band)

def blade(sign):
    # Rounded outline widens near the hinge and narrows to a tip.
    coords=[(-.10,-.12),(.09,-.12),(.16,.22),(.13,.54),(.055,.83),(0,.94),(-.03,.54)]
    verts=[(sign*(x+.13*y),y,z) for z in (-.035,.035) for x,y in coords]
    n=len(coords); faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    mesh=bpy.data.meshes.new('Tapered blade'); mesh.from_pydata(verts,[],faces); mesh.update()
    obj=bpy.data.objects.new('Blade',mesh); scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True); bpy.context.view_layer.objects.active=obj
    bevel(obj,.025,2); configure(obj,1)

def finish(name):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in parts: obj.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); obj=bpy.context.object; obj.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    # Recalculate winding of all disconnected parts after joins and bevels.
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    bm=bmesh.new(); bm.from_mesh(obj.data); bmesh.ops.triangulate(bm,faces=bm.faces[:])
    degenerate=[f for f in bm.faces if f.calc_area()<1e-10]
    if degenerate: bmesh.ops.delete(bm,geom=degenerate,context='FACES')
    loose=[v for v in bm.verts if not v.link_faces]
    if loose: bmesh.ops.delete(bm,geom=loose,context='VERTS')
    bm.to_mesh(obj.data); bm.free(); obj.data.update()
    obj.select_set(False); parts.clear(); return obj

models=[]
# Coin with bevel and raised yarn emblem.
cylinder((0,0,0),.68,.14,0); torus((0,0,.083),.55,.032,0)
ball((0,0,.1),(.23,.23,.035),5)
for i in range(3): line([(-.19,-.11+i*.105,.145),(.19,.1+i*.105,.145)],.018,0)
models.append(finish('Coin'))
# Scissors with real holes and individually tapered blades.
torus((-.29,-.38,0),.21,.065,0,scale=(.85,1.08,1)); torus((.29,-.38,-.03),.21,.065,0,scale=(.85,1.08,1))
line([(-.20,-.25,0),(-.11,-.11,0),(0,-.02,0)],.065,0)
line([(.20,-.25,-.03),(.11,-.11,-.03),(0,-.02,-.03)],.065,0)
blade(1); blade(-1); cylinder((0,-.02,.075),.085,.08,0,verts=16)
models.append(finish('Scissors'))
# Open wooden tray with inset textile and a raised +1.
cube((0,0,-.14),(1.35,.95,.18),2,bevel_width=.08)
for x in (-.60,.60): cube((x,0,.02),(.14,.95,.25),2,bevel_width=.04)
for y in (-.40,.40): cube((0,y,.02),(1.1,.14,.25),2,bevel_width=.04)
cube((0,0,-.025),(1.02,.67,.07),4,bevel_width=.025)
cube((-.18,.02,.045),(.07,.37,.045),3,bevel_width=.015); cube((-.18,.02,.045),(.37,.07,.045),3,bevel_width=.015)
cube((.22,.02,.045),(.08,.37,.045),3,bevel_width=.015)
models.append(finish('Slot'))
# Spool and raised return arrow.
cylinder((0,0,0),.35,.68,4,verts=24,rot=(math.pi/2,0,0)); cylinder((0,-.38,0),.45,.10,2,verts=24,rot=(math.pi/2,0,0)); cylinder((0,.38,0),.45,.10,2,verts=24,rot=(math.pi/2,0,0))
for y in (-.21,-.07,.07,.21): torus((0,y,0),.355,.028,5,rot=(math.pi/2,0,0))
line([(-.20,.0,.38),(-.15,.20,.39),(.03,.25,.39),(.22,.15,.39),(.22,-.05,.39),(.12,-.15,.39)],.043,0)
line([(-.20,.0,.38),(-.28,.12,.38)],.043,0); line([(-.20,.0,.38),(-.04,.03,.38)],.043,0)
models.append(finish('Undo'))
# Pocket watch, enamel face and raised hands.
cylinder((0,0,0),.62,.18,0); cylinder((0,0,.105),.51,.045,3); torus((0,0,.14),.53,.045,0)
cube((0,.69,0),(.19,.17,.13),0,bevel_width=.03); torus((0,.82,0),.12,.032,0,scale=(1,1.15,1))
for a in range(0,360,90):
    p=math.radians(a); ball((.40*math.sin(p),.40*math.cos(p),.14),(.025,.025,.018),2,8,4)
line([(0,0,.17),(.03,.25,.17)],.026,2); line([(0,0,.17),(.21,-.07,.17)],.024,2); ball((0,0,.18),(.045,.045,.025),0,8,4)
models.append(finish('Time'))
# Fine round strands in two crossing bundles cover the oblong core.
ball((0,0,0),(.72,.48,.40),5,20,10)
for count, tilt, radius, group in ((28,-.20,.032,0),):
    for idx in range(count):
        pts=[]
        axial=-.60+idx*(1.20/(count-1))
        angle = tilt + .035*math.sin(idx*.30)
        extent=math.sqrt(max(.05,1-(axial/.76)**2))
        for j in range(16):
            t=2*math.pi*j/16
            x=axial; y=.50*extent*math.cos(t); z=.42*extent*math.sin(t)
            pts.append((x*math.cos(angle)-y*math.sin(angle),x*math.sin(angle)+y*math.cos(angle),z))
        line(pts,radius,5+((idx//3+group)%2),True,1)
line([(.48,-.30,.17),(.62,-.34,.18),(.72,-.29,.18)],.025,6,resolution=1)
models.append(finish('Yarn'))

# Export only exactly the six meshes; no studio objects, lights, or animation.
bpy.ops.object.select_all(action='DESELECT')
for obj in models: obj.select_set(True)
bpy.context.view_layer.objects.active=models[0]
bpy.ops.export_scene.fbx(filepath=str(OUT/'knitted_rewards.fbx'),use_selection=True,object_types={'MESH'},bake_anim=False,add_leaf_bones=False,path_mode='AUTO')
bpy.ops.export_scene.gltf(filepath=str(ART/'exports/knitted_rewards.glb'),export_format='GLB',use_selection=True,export_animations=False)

# Preview uses the same geometry and atlas as the exports.
world=bpy.data.worlds.new('Soft studio'); scene.world=world; world.use_nodes=True
background=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND'); background.inputs['Color'].default_value=(.75,.71,.65,1); background.inputs['Strength'].default_value=.55

def aim(obj, target): obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
def light(loc,power,size):
    data=bpy.data.lights.new('Softbox','AREA'); data.energy=power; data.shape='DISK'; data.size=size
    obj=bpy.data.objects.new('Softbox',data); scene.collection.objects.link(obj); obj.location=loc; aim(obj,(0,0,0))
light((-3,-2,5),450,4); light((4,1,4),250,3); light((0,4,3),200,3)
camera_data=bpy.data.cameras.new('Reward camera'); camera=bpy.data.objects.new('Reward camera',camera_data); scene.collection.objects.link(camera); camera.location=(2.2,-3.2,7.5); aim(camera,(0,0,0)); camera_data.type='ORTHO'; camera_data.ortho_scale=2.15; scene.camera=camera
scene.render.image_settings.file_format='PNG'
for obj in models:
    for other in models: other.hide_render=(other!=obj)
    scene.render.filepath=str(PRE/(obj.name.lower()+'.png')); bpy.ops.render.render(write_still=True)
    print('REWARD',obj.name,'triangles',sum(max(0,len(p.vertices)-2) for p in obj.data.polygons))
for obj in models: obj.hide_render=False
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'knitted_rewards.blend'),copy=True)
bpy.context.window.scene=original_scene
print('Reward exports and images ready')
