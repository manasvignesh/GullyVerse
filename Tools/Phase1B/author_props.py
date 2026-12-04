"""Generate original low-poly neem and roadster bicycle modules for GullyVerse."""
import bpy
import math
import random
from pathlib import Path
from mathutils import Vector

output = Path.cwd() / "Assets/GullyVerse/Environment/Phase1B"
rng = random.Random(38)


def clean():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def material(name,color):
    result=bpy.data.materials.new(name)
    result.diffuse_color=(*color,1)
    return result


def rod(a,b,ra,rb,mat,sides=8):
    a,b=Vector(a),Vector(b)
    bpy.ops.mesh.primitive_cone_add(vertices=sides,radius1=ra,radius2=rb,depth=(b-a).length,location=(a+b)*.5)
    obj=bpy.context.object
    obj.rotation_euler=(b-a).to_track_quat("Z","Y").to_euler()
    obj.data.materials.append(mat)
    for p in obj.data.polygons:
        p.use_smooth=len(p.vertices)==4
    return obj


def path(points, mat):
    for (a,ra),(b,rb) in zip(points,points[1:]):
        rod(a,b,ra,rb,mat)


def export(name):
    # Apply object transforms when joining so the origin stays at ground level.
    bpy.ops.object.empty_add(location=(0,0,0))
    pivot=bpy.context.object
    users=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for obj in users:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=users[0]
    bpy.ops.object.join()
    obj=bpy.context.object
    bpy.context.scene.cursor.location=(0,0,0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.context.scene.unit_settings.system="METRIC"
    obj.name=name
    bpy.data.objects.remove(pivot,do_unlink=True)
    bpy.ops.export_scene.fbx(filepath=str(output/(name+".fbx")),use_selection=True,
                             axis_forward="-Z",axis_up="Y",add_leaf_bones=False)


bark=material("Neem bark",(.18,.10,.056))
greens=[material("Neem leaf "+str(i),rgb) for i,rgb in enumerate(((.14,.26,.077),(.23,.38,.095),(.34,.46,.128)))]
for low in (False,True):
    clean()
    path([((0,0,0),.58),((-.16,.09,1.5),.43),((.12,.05,3.3),.30),((.61,.05,5.1),.16),((.38,0,7.25),.045)],bark)
    for i in range(8):
        angle=i*2*math.pi/8+.25
        d=Vector((math.cos(angle),math.sin(angle),0))
        base=Vector((.15,.05,3.15+i%3*.46))
        split=d*2.5+Vector((0,0,5.9+i%3*.32))
        outer=d*4.1+Vector((0,0,6.5+i%2*.56))
        path([(base,.19 if i%2 else .23),(split,.13),(outer,.024)],bark)
        for j in range(2 if low else 4):
            offset=Vector((rng.uniform(-1.1,1.1),rng.uniform(-1.18,1.18),rng.uniform(-.34,.55)))
            p=split.lerp(outer,(j+.42)/(2 if low else 4))+offset
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1 if low else 2,radius=1,location=p)
            shape=bpy.context.object
            shape.scale=(rng.uniform(1.18,2.2),rng.uniform(1.24,2.1),rng.uniform(.94,1.60))
            shape.rotation_euler.z=rng.random()
            shape.data.materials.append(greens[(i+j)%3])
            for face in shape.data.polygons:
                face.use_smooth=not low
    for i in range(6):
        angle=i*math.pi/3
        root=(math.cos(angle)*1.15,math.sin(angle)*1.15,.07)
        rod(root,(0,0,.62),.11,.29,bark)
    export("Neem_LOD1" if low else "Neem_LOD0")

clean()
rubber=material("Cycle rubber",(.03,.03,.035))
steel=material("Cycle metal",(.40,.48,.47))
paint=material("Cycle enamel",(.39,.050,.025))
saddle=material("Cycle leather",(.12,.074,.042))
for x in (-.61,.61):
    bpy.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=6,location=(x,0,.33),
                                    major_radius=.298,minor_radius=.028,rotation=(math.pi/2,0,0))
    bpy.context.object.data.materials.append(rubber)
    for i in range(12):
        a=i*math.pi/6
        rod((x,0,.33),(x+.278*math.cos(a),0,.33+.278*math.sin(a)),.0036,.0036,steel,4)
    rod((x,-.045,.33),(x,.045,.33),.037,.037,steel,8)
rear=(-.61,0,.33)
crank=(-.10,0,.35)
seat=(-.24,0,.88)
front=(.61,0,.33)
stem=(.35,0,.82)
for a,b in ((rear,crank),(crank,seat),(rear,seat),(seat,stem),(crank,stem),(stem,front)):
    rod(a,b,.020,.020,paint)
rod(seat,(-.26,0,1.0),.017,.017,steel)
rod(stem,(.37,0,1.01),.020,.016,steel)
path([((.30,-.25,.98),.012),((.37,0,1.02),.013),((.30,.25,.98),.012)],steel)
rod((-.37,0,1.0),(-.19,0,1.01),.061,.035,saddle)
rod(crank,(-.10,.11,.35),.048,.048,steel)
rod((-.10,.11,.35),(.01,.14,.24),.012,.012,steel)
rod((-.02,.12,.24),(.04,.22,.24),.017,.017,rubber)
export("RoadsterCycle")

