import bpy, bmesh, math, os, random
from mathutils import Vector
import numpy as np

script_path=globals().get('__file__', '')
if os.path.basename(script_path) != 'build_chest.py':
    script_path=bpy.data.filepath
if not script_path or os.path.basename(os.path.dirname(script_path)) != 'chest':
    raise RuntimeError('Run build_chest.py with __file__ set, or open art-src/chest/knitted_chest.blend first')
ROOT=os.path.abspath(os.path.join(os.path.dirname(script_path),'..','..'))
ART=os.path.join(ROOT,'art-src/chest')
OUT=os.path.join(ROOT,'Assets/Resources/Chest')
PRE=os.path.join(ROOT,'docs/art/chest')
for p in (ART, OUT+'/Textures', ART+'/exports', PRE): os.makedirs(p,exist_ok=True)
# A separate scene protects the open file's original scene and objects.
bpy.context.preferences.filepaths.save_version=0
# Remove only earlier generated studio scenes; retain the original user's scene.
if bpy.data.scenes.get('Scene'):
    bpy.context.window.scene=bpy.data.scenes['Scene']
for previous in list(bpy.data.scenes):
    if previous.name.startswith('Knitted Chest Studio'):
        for obj in list(previous.objects): bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.scenes.remove(previous)
scene=bpy.data.scenes.new('Knitted Chest Studio')
bpy.context.window.scene=scene
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.render.resolution_x=720; scene.render.resolution_y=720; scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.film_transparent=False
scene.world=bpy.data.worlds.new('Chest Warm World')
scene.world.color=(0.28,0.25,0.20)
scene.render.fps=30; scene.frame_start=1; scene.frame_end=49
scene.view_settings.view_transform='AgX'
game=bpy.data.collections.new('Chest Game'); scene.collection.children.link(game)
studio=bpy.data.collections.new('Chest Studio'); scene.collection.children.link(studio)

def relink(o, coll):
    for c in list(o.users_collection): c.objects.unlink(o)
    coll.objects.link(o)

def empty(name, loc, parent=None):
    o=bpy.data.objects.new(name,None); game.objects.link(o); o.location=loc
    if parent: o.parent=parent
    return o
root=empty('ChestRoot',(0,0,0))
body=empty('Body',(0,0,0),root)
lid=empty('Lid_Hinge',(0,.76,1.43),root)
clasp=empty('Clasp',(0,-.835,1.38),root)
socket=empty('RewardSocket',(0,0,1.1),root)

# The image atlas stores a yarn color pattern and separate brass, blue metal and lining tiles.
size=1024
v,u=np.mgrid[0:size,0:size]; band=(u//256).astype(int)
colors=np.array([[.184,.431,.451],[.435,.576,.710],[.886,.690,.290],[.34,.24,.16]],dtype=np.float32)
base=colors[np.minimum(band,3)]
# Large yarn loops read at small size; understated cloth variation survives mipmaps.
# Repeating V-shaped knitted courses, generated directly into the atlas.
phase=(v*.19 - np.abs((u % 32)-16)*.20)
thread=np.cos(phase)*(.65+.35*np.cos(u*.196))
noise=np.sin(u*.137+v*.231)*np.sin(u*.071-v*.117)
factor=np.where(band==0,1+.075*thread+.018*noise,1+.018*noise)
rgb=np.clip(base*factor[:,:,None],0,1)

def image_png(name, pixels, path, colorspace='sRGB'):
    im=bpy.data.images.new(name,width=size,height=size,alpha=True)
    im.colorspace_settings.name=colorspace
    rgba=np.empty((size,size,4),dtype=np.float32); rgba[:,:,:3]=pixels; rgba[:,:,3]=1
    im.pixels.foreach_set(rgba.ravel()); im.filepath_raw=path; im.file_format='PNG'; im.save(); im.pack()
    return im
baseim=image_png('Chest Base Color',rgb,OUT+'/Textures/chest_basecolor.png')
height=np.where(band==0, thread, 0.0)
dy,dx=np.gradient(height)
norm=np.empty((size,size,3),dtype=np.float32); norm[:,:,0]=np.clip(.5-dx*.28,0,1); norm[:,:,1]=np.clip(.5-dy*.28,0,1); norm[:,:,2]=1
normalim=image_png('Chest Tangent Normal',norm,OUT+'/Textures/chest_normal.png','Non-Color')
orm=np.empty((size,size,3),dtype=np.float32); orm[:,:,0]=1; orm[:,:,1]=np.where(band==0,.82,np.where(band==3,.92,.34)); orm[:,:,2]=np.where((band==1)|(band==2),.8,0)
ormim=image_png('Chest ORM',orm,OUT+'/Textures/chest_orm.png','Non-Color')
mat=bpy.data.materials.new('Chest Atlas'); mat.use_nodes=True
nodes=mat.node_tree.nodes; links=mat.node_tree.links
bs=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
tex=nodes.new('ShaderNodeTexImage'); tex.image=baseim; links.new(tex.outputs['Color'],bs.inputs['Base Color'])
nt=nodes.new('ShaderNodeTexImage'); nt.image=normalim; nm=nodes.new('ShaderNodeNormalMap'); links.new(nt.outputs['Color'],nm.inputs['Color']); links.new(nm.outputs['Normal'],bs.inputs['Normal'])
ot=nodes.new('ShaderNodeTexImage'); ot.image=ormim
sep=nodes.new('ShaderNodeSeparateColor'); links.new(ot.outputs['Color'],sep.inputs['Color']); links.new(sep.outputs['Green'],bs.inputs['Roughness']); links.new(sep.outputs['Blue'],bs.inputs['Metallic'])

parts={body:[],lid:[],clasp:[]}
def setup(o,name,group,tile):
    o.name=name; relink(o,game); o.data.materials.clear(); o.data.materials.append(mat)
    o['atlas_tile']=tile; o.parent=group; o.matrix_parent_inverse=group.matrix_world.inverted()
    parts[group].append(o); return o

def box(name, loc, dims, tile, group=body, bevel=.07):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object; o.dimensions=dims
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=o.modifiers.new('Rounded edges','BEVEL'); mod.width=bevel; mod.segments=2
        bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in o.data.polygons: p.use_smooth=False
    return setup(o,name,group,tile)

def uvball(name,loc,scale,tile,group=body,segments=12,rings=6):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings,location=loc); o=bpy.context.object
    o.scale=scale; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for p in o.data.polygons: p.use_smooth=True
    return setup(o,name,group,tile)

def tube(name, pts, radius, tile, group=body, resolution=5):
    curve=bpy.data.curves.new(name,'CURVE'); curve.dimensions='3D'; curve.resolution_u=1; curve.bevel_depth=radius; curve.bevel_resolution=1; curve.resolution_u=2
    spline=curve.splines.new('POLY'); spline.points.add(len(pts)-1)
    for p,co in zip(spline.points,pts): p.co=(*co,1)
    o=bpy.data.objects.new(name,curve); game.objects.link(o); bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.convert(target='MESH'); o.select_set(False)
    return setup(o,name,group,tile)

# Broad rounded base consists of walls rather than a solid block.
box('Bottom',(0,0,.19),(2.30,1.45,.25),0,bevel=.12)
box('Front',(0,-.66,.77),(2.34,.20,1.16),0,bevel=.09)
box('Back',(0,.66,.77),(2.34,.20,1.16),0,bevel=.09)
box('Left',(-1.07,0,.77),(.20,1.25,1.16),0,bevel=.09)
box('Right',(1.07,0,.77),(.20,1.25,1.16),0,bevel=.09)
box('Interior lining',(0,0,.34),(1.98,1.13,.08),3,bevel=.03)
for y in (-.73,.73):
    box('Lower blue rim',(0,y,.31),(2.4,.08,.16),1,bevel=.03)
    box('Upper brass rim',(0,y,1.34),(2.40,.09,.12),2,bevel=.035)
for x in (-1.16,1.16):
    box('Side lower rim',(x,0,.31),(.08,1.45,.16),1,bevel=.025)
    box('Side upper rim',(x,0,1.34),(.09,1.46,.12),2,bevel=.025)
for x in (-.77,.77):
    box('Front blue strap',(x,-.775,.79),(.23,.09,1.05),1,bevel=.035)
    box('Back blue strap',(x,.775,.79),(.23,.09,1.05),1,bevel=.035)
    for y in (-.775,.775):
        for z in (.42,.62,.95,1.2): uvball('Rivet',(x,y+(-.055 if y<0 else .055),z),(.044,.022,.044),2)
for x in (-.93,.93):
    for y in (-.53,.53): box('Foot',(x,y,.13),(.34,.30,.22),2,bevel=.07)
# Raised border frames and coarse stitched accents.
for x in (-.47,.47): box('Inset seam vertical',(x,-.77,.81),(.035,.034,.82),2,bevel=.012)
for z in (.42,1.19): box('Inset seam horizontal',(0,-.77,z),(.96,.034,.035),2,bevel=.012)
for i in range(11):
    x=-.40+i*.08
    for z in (.48,1.13):
        o=box('Embroidery stitch',(x,-.797,z),(.043,.018,.013),2,bevel=.005); o.rotation_euler[1]=(-1 if i%2 else 1)*.38
# A yarn emblem adds a recognizable silhouette to the front panel.
uvball('Front yarn badge',(0,-.813,.80),(.225,.025,.225),2,segments=20,rings=10)
uvball('Front yarn inset',(0,-.84,.80),(.185,.02,.185),0,segments=20,rings=10)
for k in range(-2,3):
    pts=[]
    for i in range(13):
        x=-.135+i*.0225; z=.80+k*.048+.028*math.sin((x+.135)/.27*math.pi)
        pts.append((x,-.866,z))
    tube('Front yarn strand',pts,.009,2)
# domed, hollow lid shell; arch opens downwards, inner surface is retained.
N=16; verts=[]
for x in (-1.16,1.16):
    for inner in (False,True):
        for i in range(N+1):
            t=math.pi*i/N; y=-.75*math.cos(t); z=1.43+.48*math.sin(t)-(0.105 if inner else 0)
            verts.append((x,y,z))
def idx(side,inner,i): return side*2*(N+1)+inner*(N+1)+i
faces=[]
for i in range(N):
    faces.extend([(idx(0,0,i),idx(1,0,i),idx(1,0,i+1),idx(0,0,i+1)),(idx(0,1,i+1),idx(1,1,i+1),idx(1,1,i),idx(0,1,i))])
    for s in (0,1):
        side=(idx(s,0,i),idx(s,0,i+1),idx(s,1,i+1),idx(s,1,i))
        faces.append(side if s == 0 else tuple(reversed(side)))
for i in (0,N): faces.append((idx(0,0,i),idx(0,1,i),idx(1,1,i),idx(1,0,i)))
mesh=bpy.data.meshes.new('Arched hollow lid mesh'); mesh.from_pydata(verts,[],faces); mesh.update(); o=bpy.data.objects.new('Quilted domed lid',mesh); game.objects.link(o); setup(o,o.name,lid,0)
# Close the arched side panels while keeping the underside open.
for x in (-1.158,1.158):
    capverts=[(x,-.75*math.cos(math.pi*i/N),1.43+.48*math.sin(math.pi*i/N)) for i in range(N+1)]
    capmesh=bpy.data.meshes.new('Lid end cap mesh'); capmesh.from_pydata(capverts,[],[tuple(range(N+1)) if x < 0 else tuple(reversed(range(N+1)))]); capmesh.update()
    cap=bpy.data.objects.new('Lid end cap',capmesh); game.objects.link(cap); setup(cap,cap.name,lid,0)
for x in (-.79,.79):
    pts=[]
    for i in range(N+1):
        t=math.pi*i/N; pts.append((x,-.763*math.cos(t),1.46+.495*math.sin(t)))
    tube('Blue lid band',pts,.068,1,lid)
for x in (-1.13,1.13):
    pts=[]
    for i in range(N+1):
        t=math.pi*i/N; pts.append((x,-.755*math.cos(t),1.45+.48*math.sin(t)))
    tube('Gold lid piping',pts,.036,2,lid)
for x in (-.79,.79):
    box('Hinge left',(x,.75,1.37),(.23,.23,.18),2,body,bevel=.045)
    box('Hinge upper',(x,.75,1.52),(.23,.21,.17),2,lid,bevel=.045)
# Prominent clasp and an embossed yarn mark.
box('Latch plate',(0,-.84,1.40),(.43,.13,.43),2,clasp,bevel=.065)
box('Latch dark inset',(0,-.92,1.40),(.27,.055,.27),3,clasp,bevel=.045)
uvball('Yarn medallion',(0,-.96,1.40),(.115,.035,.115),2,clasp,segments=16,rings=8)
for k in (-1,0,1):
    pts=[]
    for i in range(9):
        x=-.085+i*.021; z=1.40+k*.028+.025*math.sin((x+.085)/.17*math.pi)
        pts.append((x,-1.001,z))
    tube('Yarn engraved thread',pts,.006,3,clasp)

# Project each component into the appropriate atlas tile; then combine rigid pieces.
for group,objs in parts.items():
    for o in objs:
        if o.type!='MESH': continue
        uv=o.data.uv_layers.active or o.data.uv_layers.new(name='UVMap')
        tile=int(o['atlas_tile'])
        for poly in o.data.polygons:
            normal=poly.normal
            for li in poly.loop_indices:
                co=o.data.vertices[o.data.loops[li].vertex_index].co
                if abs(normal.z)>.65: a,b=co.x,co.y
                elif abs(normal.y)>.65: a,b=co.x,co.z
                else: a,b=co.y,co.z
                uv.data[li].uv=((tile+.5+max(-.43,min(.43,a*.15)))/4,.5+max(-.46,min(.46,b*.25)))
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.join()
    merged=bpy.context.object; merged.name=group.name+'_Mesh'; merged.select_set(False)
    # Remove zero-area pole faces while keeping all other UVs and normals.
    bm=bmesh.new(); bm.from_mesh(merged.data)
    degenerate=[f for f in bm.faces if f.calc_area() <= 1e-12]
    if degenerate: bmesh.ops.delete(bm,geom=degenerate,context='FACES')
    loose_edges=[e for e in bm.edges if not e.link_faces]
    if loose_edges: bmesh.ops.delete(bm,geom=loose_edges,context='EDGES')
    loose_verts=[v for v in bm.verts if not v.link_edges]
    if loose_verts: bmesh.ops.delete(bm,geom=loose_verts,context='VERTS')
    bm.to_mesh(merged.data); bm.free(); merged.data.update()

# Two distinct actions: NLA strips are named as clips for export.
def animate_open():
    def key(o,frame,rot=None,loc=None,scale=None):
        if rot is not None: o.rotation_euler=rot; o.keyframe_insert(data_path='rotation_euler',frame=frame)
        if loc is not None: o.location=loc; o.keyframe_insert(data_path='location',frame=frame)
        if scale is not None: o.scale=scale; o.keyframe_insert(data_path='scale',frame=frame)
    for f,angle in [(1,0),(7,0),(11,0),(15,0),(18,-3),(23,-115),(28,-100),(34,-107),(40,-105),(49,-105)]: key(lid,f,(math.radians(angle),0,0))
    lid.animation_data.action.name='Open'
    for f,rz,z in [(1,0,0),(6,-3,0),(9,3,0),(12,-2,0),(15,0,0),(20,0,.08),(25,0,0),(31,0,.025),(38,0,0),(49,0,0)]: key(root,f,(0,0,math.radians(rz)),(0,0,z))
    root.animation_data.action.name='Open_Body'
    for f,a in [(1,0),(13,0),(16,-22),(19,-38),(25,-38),(49,-38)]: key(clasp,f,(math.radians(a),0,0))
    clasp.animation_data.action.name='Open_Clasp'
    for obj in (lid,root,clasp):
        act=obj.animation_data.action; track=obj.animation_data.nla_tracks.new(); track.name='Open'; strip=track.strips.new('Open',1,act); obj.animation_data.action=None
    for f,angle in [(1,0),(5,0),(24,-105),(49,-105)]: key(lid,f,(math.radians(angle),0,0))
    for f in (1,49): key(root,f,(0,0,0),(0,0,0))
    for f,a in [(1,0),(5,0),(24,-38),(49,-38)]: key(clasp,f,(math.radians(a),0,0))
    for obj in (lid,root,clasp):
        act=obj.animation_data.action; act.name='OpenCalm_'+obj.name
        track=obj.animation_data.nla_tracks.new(); track.name='OpenCalm'; track.strips.new('OpenCalm',1,act); obj.animation_data.action=None
    # The closed/regular clip is active in the editable file.
    for obj in (lid,root,clasp):
        for tr in obj.animation_data.nla_tracks: tr.mute=(tr.name!='Open')
animate_open()

# A single NLA strip per clip is required by Blender's FBX exporter: multiple
# objects with identically named strips otherwise create duplicate FBX IDs.
# Animate export-only controller properties on Root, drive the other controls
# while baking, then remove the drivers and restore the editable NLA tracks.
fbx_channels={
    'Open': {
        'lid':[(1,0),(7,0),(11,0),(15,0),(18,-3),(23,-115),(28,-100),(34,-107),(40,-105),(49,-105)],
        'clasp':[(1,0),(13,0),(16,-22),(19,-38),(25,-38),(49,-38)]},
    'OpenCalm': {
        'lid':[(1,0),(5,0),(24,-105),(49,-105)],
        'clasp':[(1,0),(5,0),(24,-38),(49,-38)]}}
for track in root.animation_data.nla_tracks:
    root.animation_data.action=track.strips[0].action
    for prop,keys in fbx_channels[track.name].items():
        for frame,angle in keys:
            root['fbx_'+prop]=math.radians(angle)
            root.keyframe_insert(data_path='[\"fbx_'+prop+'\"]',frame=frame)
    root.animation_data.action=None

def export_fbx(path):
    states=[(track,track.mute) for obj in (root,lid,clasp) for track in obj.animation_data.nla_tracks]
    for obj in (root,lid,clasp):
        for track in obj.animation_data.nla_tracks: track.mute=(obj != root)
    for obj,prop in ((lid,'fbx_lid'),(clasp,'fbx_clasp')):
        fcurve=obj.driver_add('rotation_euler',0); driver=fcurve.driver; driver.type='SCRIPTED'
        var=driver.variables.new(); var.name='angle'; var.type='SINGLE_PROP'
        var.targets[0].id=root; var.targets[0].data_path='[\"'+prop+'\"]'; driver.expression='angle'
    try:
        bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'EMPTY','MESH'},apply_unit_scale=True,bake_anim=True,bake_anim_use_all_bones=False,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,add_leaf_bones=False,path_mode='AUTO')
    finally:
        for obj in (lid,clasp): obj.driver_remove('rotation_euler',0)
        for track,muted in states: track.mute=muted
    scene.frame_set(scene.frame_current)

# Preview-only studio, never selected for exports.
def studio_obj(o): relink(o,studio); return o
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.012)); floor=studio_obj(bpy.context.object); floor.name='Linen backdrop'
fmat=bpy.data.materials.new('Linen backdrop'); fmat.diffuse_color=(.83,.78,.68,1); fmat.use_nodes=True
next(n for n in fmat.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.83,.78,.68,1); floor.data.materials.append(fmat)
def point_at(o,p): o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def light(name,loc,power,size):
    data=bpy.data.lights.new(name,'AREA'); data.energy=power; data.shape='DISK'; data.size=size
    o=bpy.data.objects.new(name,data); studio.objects.link(o); o.location=loc; point_at(o,(0,0,.8))
light('Large softbox',(-3,-4,6),500,5); light('Warm fill',(4,-1,3),300,4); light('Rim', (1,4,5),450,3)
# Preview-only reward glow. It is intentionally excluded from the game export.
glowdata=bpy.data.lights.new('Reward glow','POINT'); glowdata.color=(1.0,.62,.23); glowdata.shadow_soft_size=.7
glow=bpy.data.objects.new('Reward glow',glowdata); studio.objects.link(glow); glow.location=(0,0,1.4)
for frame,power in [(1,0),(17,0),(23,90),(30,35),(40,0),(49,0)]:
    glowdata.energy=power; glowdata.keyframe_insert(data_path='energy',frame=frame)
# Simple stitched gold motes in studio, each disappears before/after reveal.
for j in range(5):
    angle=j*2*math.pi/5
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=.045,location=(.25*math.cos(angle),.22*math.sin(angle),1.5)); mote=studio_obj(bpy.context.object); mote.name='Reward sparkle'
    sm=bpy.data.materials.new('Sparkle material'); sm.diffuse_color=(1,.65,.15,1); mote.data.materials.append(sm)
    for frame,scale,z in [(1,0,1.4),(18,0,1.4),(24,1,1.7),(32,.65,1.9),(38,0,2.0),(49,0,2.0)]:
        mote.scale=(scale,)*3; mote.location.z=z; mote.keyframe_insert(data_path='scale',frame=frame); mote.keyframe_insert(data_path='location',frame=frame)
camdata=bpy.data.cameras.new('Chest Camera'); cam=bpy.data.objects.new('Chest Camera',camdata); studio.objects.link(cam); cam.location=(4,-6,3.4); point_at(cam,(0,.12,1.2)); camdata.type='ORTHO'; camdata.ortho_scale=4.55; scene.camera=cam
scene.frame_set(1)
# Both strips must be enabled during export so FBX keeps both takes.
for ob in (root,lid,clasp):
    for track in ob.animation_data.nla_tracks: track.mute=False
# Game export: include only game objects. All transforms are keyed; no modifiers/curves exported.
bpy.ops.object.select_all(action='DESELECT')
for ob in game.objects: ob.select_set(True)
bpy.context.view_layer.objects.active=root
export_fbx(OUT+'/knitted_chest.fbx')
bpy.ops.export_scene.gltf(filepath=ART+'/exports/knitted_chest.glb',export_format='GLB',use_selection=True,export_animations=True,export_animation_mode='NLA_TRACKS',use_active_scene=True,export_optimize_animation_keep_anim_object=True)
# Low-detail meshes share pivot controls and the atlas; export separately.
bpy.ops.object.select_all(action='DESELECT')
lod=[]
for obj in list(game.objects):
    if obj.type=='MESH':
        copy=obj.copy(); copy.data=obj.data.copy(); game.objects.link(copy); copy.name=obj.name+'_LOD1'
        bpy.context.view_layer.objects.active=copy; mod=copy.modifiers.new('LOD1 simplify','DECIMATE'); mod.ratio=.44
        bpy.ops.object.modifier_apply(modifier=mod.name); lod.append(copy)
for ob in (root,body,lid,clasp,socket): ob.select_set(True)
for ob in lod: ob.select_set(True)
bpy.context.view_layer.objects.active=root
export_fbx(OUT+'/knitted_chest_LOD1.fbx')
for ob in lod: bpy.data.objects.remove(ob,do_unlink=True)
for ob in (root,lid,clasp):
    for track in ob.animation_data.nla_tracks: track.mute=(track.name!='Open')
scene.frame_set(1); scene.render.filepath=PRE+'/closed.png'; bpy.ops.render.render(write_still=True)
scene.frame_set(38); scene.render.filepath=PRE+'/open.png'; bpy.ops.render.render(write_still=True)
scene.frame_set(1)
# In final saved source, show only the new chest scene and make the model easy to inspect.
bpy.ops.wm.save_as_mainfile(filepath=ART+'/knitted_chest.blend')
for ob in game.objects:
    if ob.type=='MESH': print('MESH',ob.name,'tris',sum(len(p.vertices)-2 for p in ob.data.polygons),'materials',len(ob.data.materials))
print('CHEST BUILT',ART,OUT,PRE)
