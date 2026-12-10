import math
import sys
from pathlib import Path
import bpy
from mathutils import Vector

arguments = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
if not arguments:
    raise SystemExit('Pass an output folder after --')
OUT = Path(arguments[0])
OUT.mkdir(parents=True, exist_ok=True)
PI = math.pi

def rgb(hex_color):
    values = [int(hex_color[i:i+2],16)/255 for i in (0,2,4)]
    return (*(v/12.92 if v<.04045 else ((v+.055)/1.055)**2.4 for v in values),1)

def material(name, color, roughness=.65, metal=0, cloth=False):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    n=m.node_tree.nodes
    surface=n.get('Principled BSDF')
    surface.inputs['Base Color'].default_value=rgb(color)
    surface.inputs['Roughness'].default_value=roughness
    surface.inputs['Metallic'].default_value=metal
    if cloth and not n.get('Fibers'):
        tex=n.new('ShaderNodeTexNoise'); tex.name='Fibers'
        tex.inputs['Scale'].default_value=125
        bump=n.new('ShaderNodeBump')
        bump.inputs['Strength'].default_value=.31
        bump.inputs['Distance'].default_value=.014
        m.node_tree.links.new(tex.outputs['Fac'],bump.inputs['Height'])
        m.node_tree.links.new(bump.outputs['Normal'],surface.inputs['Normal'])
    return m

gold=material('Satin honey brass','BF8D47',.48,.57)
silver=material('Satin silver','C6C9C4',.47,.53)
cloth_green=material('Sage cloth','708768',.88,0,True)
cloth_red=material('Berry cloth','963C4A',.86,0,True)
cream=material('Ivory thread','FFE8BD',.85,0,True)
green=material('Forest green enamel','3E6450',.58,.12)
dark=material('Keyhole interior','212A25',.91)
violet=[material('Amethyst '+str(i),c,.45,.12) for i,c in enumerate(('A47AC3','8960AC','75488D','C49BDC','512D75','AE82CB'))]

def reset():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)

def finish(obj,mat,bevel=0,smooth=False):
    obj.data.materials.append(mat)
    if bevel:
        b=obj.modifiers.new('Soft workshop edges','BEVEL'); b.width=bevel; b.segments=4
        obj.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
    if smooth:
        for f in obj.data.polygons: f.use_smooth=True
    return obj

def disk(x,y,z,r,depth,mat,bevel=.024):
    bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=r,depth=depth,location=(x,y,z))
    return finish(bpy.context.object,mat,bevel,True)

def block(loc,extent,mat,bevel=.05,parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    ob=bpy.context.object
    ob.dimensions=extent
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if parent: ob.parent=parent
    return finish(ob,mat,bevel)

def cord(pts,r,mat,closed=False,parent=None):
    data=bpy.data.curves.new('Cord','CURVE'); data.dimensions='3D'; data.resolution_u=16
    data.bevel_depth=r; data.bevel_resolution=5; data.use_fill_caps=True
    sp=data.splines.new('BEZIER'); sp.bezier_points.add(len(pts)-1); sp.use_cyclic_u=closed
    for p,v in zip(sp.bezier_points,pts):
        p.co=v; p.handle_left_type=p.handle_right_type='AUTO'
    ob=bpy.data.objects.new('Rounded cord',data); bpy.context.collection.objects.link(ob)
    ob.data.materials.append(mat)
    if parent: ob.parent=parent
    return ob

def ring(x,y,z,rx,ry,r,mat,parent=None):
    return cord([(x+math.cos(i*PI/6)*rx,y+math.sin(i*PI/6)*ry,z) for i in range(12)],r,mat,True,parent)

def polygon(name,xy,z,depth,mat,bevel=.018):
    n=len(xy)
    verts=[(x,y,h) for h in (z-depth*.5,z+depth*.5) for x,y in xy]
    faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    faces.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    mesh=bpy.data.meshes.new(name); mesh.from_pydata(verts,[],faces); mesh.update()
    ob=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(ob)
    return finish(ob,mat,bevel)

def medal(metal,textile,is_gold):
    for sign in (-1,1):
        polygon('Ribbon',[(sign*.18,-.34),(sign*.46,-.34),(sign*.56,-.88),(sign*.36,-.79),(sign*.26,-.89)],-.045,.10,textile)
        cord([(sign*.24,-.42,.018),(sign*.34,-.76,.018)],.018,cream)
    disk(0,.15,0,.62,.22,metal)
    disk(0,.15,.117,.51,.075,textile)
    ring(0,.15,.15,.542,.542,.027,metal)
    if is_gold:
        cord([(-.24,-.04,.18),(-.1,.10,.18),(.05,.24,.18),(.25,.42,.18)],.047,gold)
        cord([(.18,.31,.20),(.29,.26,.18),(.33,.13,.18),(.14,.02,.18),(-.06,.07,.18),(-.24,-.04,.18)],.023,cream)
    else:
        star=[((.31 if i%2==0 else .158)*math.cos(PI/2+i*PI/5),.15+(.31 if i%2==0 else .158)*math.sin(PI/2+i*PI/5)) for i in range(10)]
        polygon('Embroidered star',star,.187,.062,cream)
        for i in range(5):
            angle=PI/2+i*2*PI/5
            cord([(math.cos(angle)*.08,.15+math.sin(angle)*.08,.225),(math.cos(angle)*.24,.15+math.sin(angle)*.24,.225)],.011,silver)

def key():
    bpy.ops.object.empty_add()
    ob=bpy.context.object; ob.rotation_euler.z=-.66
    ring(0,.47,.02,.30,.29,.098,gold,ob)
    block((0,-.17,.01),(.17,.79,.19),gold,.052,ob)
    block((.08,-.43,.01),(.33,.12,.19),gold,.033,ob)
    block((.16,-.58,.01),(.43,.13,.19),gold,.04,ob)
    block((0,.19,.02),(.26,.12,.24),gold,.037,ob)

def lock():
    cord([(-.32,.06,0),(-.32,.53,0),(0,.75,0),(.32,.53,0),(.32,.06,0)],.10,silver)
    block((0,-.20,.025),(1.18,.92,.36),green,.16)
    disk(0,-.17,.214,.119,.022,dark,.009)
    polygon('Keyway',[(-.06,-.18),(.06,-.18),(.13,-.41),(-.13,-.41)],.223,.022,dark,.012)
    for x in (-.43,.43):
        for y in (-.49,.07): disk(x,y,.213,.047,.03,gold,.013)

def gem():
    outer=[(-.73,.18),(-.36,.63),(.40,.66),(.75,.23),(.25,-.67),(-.31,-.62)]
    inner=[(x*.62,y*.58) for x,y in outer]
    verts=[(x,y,.0) for x,y in outer]+[(x,y,.27) for x,y in inner]+[(0,-.04,-.35)]
    faces=[tuple(reversed(range(6,12)))]
    for i in range(6):
        j=(i+1)%6
        faces.extend(((i,j,j+6),(i,j+6,i+6),(j,i,12)))
    mesh=bpy.data.meshes.new('Gem facets'); mesh.from_pydata(verts,[],faces); mesh.update()
    ob=bpy.data.objects.new('Amethyst',mesh); bpy.context.collection.objects.link(ob)
    for m in violet: mesh.materials.append(m)
    for i,p in enumerate(mesh.polygons): p.material_index=(0,2,3,4,0,1,5)[i%7]
    bpy.context.view_layer.objects.active=ob; ob.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')

def render(name,build):
    reset(); build()
    scene=bpy.context.scene
    scene.render.engine='CYCLES'; scene.cycles.samples=12; scene.cycles.use_denoising=True
    scene.render.film_transparent=True
    scene.render.resolution_x=scene.render.resolution_y=480
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'; scene.render.image_settings.color_mode='RGBA'
    scene.view_settings.view_transform='AgX'
    scene.world.use_nodes=True
    bg=scene.world.node_tree.nodes.get('Background')
    bg.inputs['Color'].default_value=(.82,.85,.9,1); bg.inputs['Strength'].default_value=.34
    bpy.ops.object.camera_add(location=(.37,-.62,5))
    camera=bpy.context.object; scene.camera=camera
    camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO'; camera.data.ortho_scale=2.14
    for pos,power,size in [((-2.6,3.8,4.0),620,4),((3,-1,3.4),165,3)]:
        data=bpy.data.lights.new('Softbox','AREA'); data.energy=power; data.size=size
        light=bpy.data.objects.new('Softbox',data); scene.collection.objects.link(light)
        light.location=pos; light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(OUT/(name+'.png')); bpy.ops.render.render(write_still=True)

wood=material('Honey wood','B2865E',.73,0,True)
linen=material('Plain flax','DFCEB1',.90,0,True)
coral=material('Dyed coral wool','C77260',.88,0,True)
blue=material('Powder blue wool','7097BD',.85,0,True)
peach=material('Apricot wool','D99575',.86,0,True)

def hoop():
    disk(0,-.045,0,.70,.09,linen,.014)
    ring(0,-.045,.0,.75,.75,.079,wood)
    ring(0,-.045,.026,.713,.713,.023,wood)
    block((0,.74,0),(.30,.16,.13),wood,.035)
    block((0,.82,.039),(.38,.052,.095),gold,.024)
    disk(-.159,.826,.079,.075,.05,gold,.013)

def knot():
    cord([(-.83,-.27,.0),(-.49,-.29,.0),(-.16,-.05,.14),(.24,.27,.15),(.39,.21,.03),(.22,-.12,-.07),(-.19,-.22,.04),(-.39,.03,.19),(-.23,.33,.23),(.10,.23,.09),(.51,-.14,.02),(.78,-.31,.0)],.132,coral)

def woven_ball(x,y,r,mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=48,ring_count=32,radius=r*.94,location=(x,y,0))
    finish(bpy.context.object,mat,smooth=True)
    for angle,span,zoff in [(0,.75,0),(.86,.64,.03),(-.48,.65,.065)]:
        for i in range(-2,3):
            offset=i*r*.235
            pts=[]
            for j in range(9):
                t=-span+2*span*j/8
                u=t*r
                zz=math.sqrt(max(0,r*r-u*u-offset*offset))+zoff
                pts.append((x+u*math.cos(angle)-offset*math.sin(angle),y+u*math.sin(angle)+offset*math.cos(angle),zz*.85))
            cord(pts,r*.125,mat)

def linked():
    woven_ball(-.46,.06,.36,blue)
    woven_ball(.46,.02,.36,peach)
    cord([(-.28,-.16,.19),(-.12,-.28,.19),(.11,-.26,.19),(.24,-.12,.19)],.048,peach)

def ice():
    woven_ball(0,.01,.58,blue)
    frost=material('Frosted ice','94C8E6',.4,.15)
    nodes=frost.node_tree.nodes
    surface=nodes.get('Principled BSDF')
    surface.inputs['Transmission Weight'].default_value=.31
    shell=[(-.70,-.31),(-.44,-.68),(.29,-.65),(.67,-.29),(.56,.04),(.38,-.20),(.08,-.32),(-.23,-.27),(-.39,-.07)]
    polygon('Ice shell',shell,.34,.29,frost,.065)
    cord([(-.44,-.35,.50),(-.24,-.43,.50),(-.20,-.61,.50)],.021,cream)
    cord([(.04,-.35,.50),(.23,-.43,.50),(.36,-.38,.50)],.018,cream)

def trophy():
    profile=[(.0,-.78),(.48,-.78),(.49,-.66),(.39,-.55),(.19,-.54),(.14,-.38),(.13,-.25),(.28,-.16),(.44,.03),(.52,.40),(.51,.56),(.43,.58),(.41,.44),(.35,.15),(.23,-.01),(.0,-.08)]
    verts=[(r*math.cos(i*PI/32),y,r*math.sin(i*PI/32)) for r,y in profile for i in range(64)]
    faces=[(j*64+i,j*64+(i+1)%64,(j+1)*64+(i+1)%64,(j+1)*64+i) for j in range(len(profile)-1) for i in range(64)]
    me=bpy.data.meshes.new('Trophy cup'); me.from_pydata(verts,[],faces); me.update()
    ob=bpy.data.objects.new('Trophy',me); bpy.context.collection.objects.link(ob)
    finish(ob,gold,smooth=True); me.materials.append(cloth_green)
    for face in me.polygons: face.material_index=int(face.index//64<3)
    for f in (-1,1):
        cord([(f*.44,.41,0),(f*.68,.40,0),(f*.72,.21,0),(f*.61,.02,0),(f*.39,-.04,0)],.063,gold)


jobs=[('silver-medal',lambda: medal(silver,cloth_green,False)),('gold-medal',lambda:medal(gold,cloth_red,True)),('key',key),('lock',lock),('gem',gem),('hoop',hoop),('trophy',trophy),('knot',knot),('ice',ice),('linked',linked)]
requested = arguments[1:]
for name,build in jobs:
    if not requested or name in requested: render(name,build)
