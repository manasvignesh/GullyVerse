"""Refine the Phase 1A.2 bind mesh and keep its original 64-bone armature."""
import bpy
import json
import math
from pathlib import Path

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

root = Path.cwd()
assets = root / "Assets/GullyVerse/Experiments/Phase1A3"
recordings = root / "Recordings/Phase1A3"
rig = bpy.data.objects["Aarav_Rig"]
body = bpy.data.objects["Human_export"]
eyes = bpy.data.objects["Human.low-poly_export"]
shirt = bpy.data.objects["Human.male_casualsuit02_export"]
shoes = bpy.data.objects["Human.shoes03_export"]
hair = bpy.data.objects["Human.short02_export"]
bpy.data.objects.remove(bpy.data.objects["Human.eyebrow001_export"], do_unlink=True)
bones = rig.data.bones
head_bone = "mixamorig:Head"
spine_bone = "mixamorig:Spine2"
deform = {bone.name for bone in bones if bone.use_deform}
rig_before = {bone.name: [tuple(bone.head_local), tuple(bone.tail_local)] for bone in bones}


def g(x, width):
    return math.exp(-(x / width) ** 2)


def clamp(x, low=0, high=1):
    return min(high, max(low, x))


def front(x, z, y):
    return clamp((-y - .065) / .055) if z > 1.19 else 0


def face_edit(co, eyeball=False):
    x, y, z = co
    near = front(x, z, y)
    eye_x = math.copysign(.0305, x)
    eye_z = 1.307
    orbit = 1 if eyeball else g(x-eye_x, .022) * g(z-eye_z, .022) * near
    x += (x-eye_x) * .21 * orbit
    z += (z-eye_z) * .54 * orbit
    y += (.002 if eyeball else -.0026) * orbit
    cheek = g(abs(x)-.043, .025) * g(z-1.267, .036) * near
    y -= .007 * cheek
    x += math.copysign(.005 * cheek, x)
    nose = g(x, .022) * g(z-1.274, .020) * near
    y += .0065 * nose
    x *= 1 - .11 * nose
    corner = g(abs(x)-.022, .010) * g(z-1.244, .013) * near
    z += .0069 * corner
    y -= .0018 * corner
    chin = g(x, .038) * g(z-1.225, .015) * near
    z += .0035 * chin
    head = clamp((z-1.184) / .065)
    x *= 1 + .10 * head
    z += .026 * clamp((z-1.185) / .22)
    return Vector((x, y, z))


for obj in (body, eyes):
    for vertex in obj.data.vertices:
        vertex.co = face_edit(vertex.co, obj == eyes)
    obj.data.update()

# Preserve the fitted scalp proxy as an underlayer, and resculpt the silhouette.
for vertex in hair.data.vertices:
    x, y, z = vertex.co
    vertex.co = (x*.90, -.045+(y+.045)*.86, 1.288+(z-1.288)*.73+.015)
hair.data.update()

# The two garment halves stay on the existing CC0 skin weights.
for vertex in shirt.data.vertices:
    x, y, z = vertex.co
    waist = g(z-.89, .095) * g(x, .17)
    vertex.co.y *= 1 - .069 * waist
    if z > .80:
        fold = .0044 * math.sin(90*z + 10*x + 6*math.sin(x*16))
        vertex.co.y += math.copysign(fold * g(z-.865,.12)*g(x,.135), y)
    elif z > .44:
        crease = .0032 * math.sin(96*z + 24*abs(x))
        vertex.co.y += math.copysign(crease * g(z-.70,.16)*g(abs(x)-.085,.07), y)
shirt.data.update()
for vertex in shoes.data.vertices:
    x,y,z = vertex.co
    toe = g(y+.158, .047)*g(z-.026,.038)
    vertex.co.y += .008 * toe
    vertex.co.z += .0035 * toe
shoes.data.update()

# All surfaces share one opaque atlas. A separate masks texture contains AO
# in G and smoothness in A so the eyes can remain glossy on the same material.
size = 1024
image = np.zeros((size, size, 4), dtype=np.float32)
masks = np.full((size, size, 4), 1., dtype=np.float32)
masks[:,:,0] = 0
masks[:,:,3] = .23
image[:,:,:3] = (.53,.35,.24)
image[:,:,3] = 1


def fill(rect, rgb, gloss=.22, ao=1):
    left,bottom,w,h = rect
    image[bottom:bottom+h,left:left+w,:3] = np.broadcast_to(rgb,(h,w,3)) / 255.
    masks[bottom:bottom+h,left:left+w,1] = ao
    masks[bottom:bottom+h,left:left+w,3] = gloss


def xy(rect):
    _,_,w,h = rect
    return np.meshgrid(np.linspace(0,1,w),np.linspace(0,1,h))


def coord(rect, u, v):
    left,bottom,w,h = rect
    return ((left+3+clamp(u)*(w-6))/size,(bottom+3+clamp(v)*(h-6))/size)


def tint(base, delta):
    return np.clip(np.array(base)[None,None,:]+delta[:,:,None],0,255)


face = (0,512,512,512)
cotton = (512,512,512,512)
eye = (0,0,224,224)
locks = (256,0,224,224)
denim = (512,0,224,224)
sock = (768,0,224,224)
skin_x = .09
skin_bottom, skin_top = 1.206, 1.457

u,v = xy(face)
x = (u-.5)*2*skin_x
z = skin_bottom + v*(skin_top-skin_bottom)
bell = lambda a,w: np.exp(-(a/w)**2)
blush = bell(abs(x)-.045,.026)*bell(z-1.277,.021)
lid = bell(abs(x)-.038,.027)*bell(z-1.320,.009)
lip_z = 1.248 + .006*np.clip((abs(x)/.029)**1.7,0,1)
lip = bell(x,.026)*bell(z-lip_z,.004)
color = tint((185,121,85), 9*bell(x,.06)+4*bell(z-1.35,.04)-8*lid)
color += blush[:,:,None]*np.array([12,-9,-11])
color += lip[:,:,None]*np.array([-24,-30,-25])
edge = np.clip((v-.01)/.15,0,1)*np.clip((.5-abs(u-.5))/.10,0,1)
color = np.array((181,116,81)) + (color-np.array((181,116,81)))*edge[:,:,None]
fill(face, color, .30, .99-.12*lid*edge)

u,v = xy(cotton)
colors = np.array([[237,220,190],[115,162,188],[193,107,65]])
band = np.mod(v*6.15,1)
index = np.where((.27<band)&(band<.49), 1, np.where((.65<band)&(band<.73),2,0))
grain = 1.35*np.sin(440*u)*np.cos(385*v) + 1.4*np.sin(21*v+14*u)
fade = np.where(v>.975,-11,0)+np.where(v<.022,-14,0)
fill(cotton, colors[index] + (grain+fade)[:,:,None], .19, .94+.04*np.cos(v*9)**2)

u,v=xy(eye)
r=np.sqrt(((u-.5)*2)**2+((v-.5)*2)**2)
theta=np.arctan2(v-.5,u-.5)
tone = 8*np.sin(37*theta+12*r)+7*np.sin(61*theta+15*r)
eye_color = np.zeros((*r.shape,3))
eye_color[:]=[235,224,203]
iris = r < .62
eye_color[iris] = tint((85,49,27),tone)[iris]
eye_color[r<.28]=[23,17,15]
eye_color[(r>.55)&iris]=[51,30,22]
glint = (((u-.43)/.057)**2+((v-.62)/.072)**2)<1
eye_color[glint] = [251,242,227]
eye_color[((u-.61)**2+(v-.39)**2)<.016**2] = [199,172,132]
fill(eye, eye_color, np.where(r<.65,.69,.50))

u,v=xy(locks)
strand = .9*np.sin(105*u + 3*np.sin(v*8)) + 1.7*np.sin(55*u + 3*v)
ribbon = 12*np.exp(-((u-.42)/.26)**2)*np.sin(math.pi*v)**.8
fill(locks, tint((39,25,22),strand+ribbon), .31, .92+.07*np.sin(math.pi*v))
u,v=xy(denim)
seam=(u<.035)|(u>.97)|(v<.035)
rgb=tint((54,76,98),1.7*np.sin(420*u)*np.cos(350*v) + 5*np.sin(v*8))
rgb[seam] -= [9,9,10]
fill(denim, rgb, .21, np.where(seam,.84,.98))

u,v=xy(sock)
sock_color=np.where(((v>.69)&(v<.79)|((v>.87)&(v<.96)))[:,:,None],
                    np.array([106,139,155]), np.array([228,216,192]))
fill(sock, sock_color + (1.8*np.sin(205*u))[:,:,None], .15, .98)
palette = {}
for index,(key, rgb, gloss, ao) in enumerate((
    ("skin",(181,116,81),.27,.99), ("root-hair",(39,26,23),.35,.82),
    ("brow",(50,29,23),.28,.92), ("lace",(228,215,191),.22,.98),
    ("rubber",(227,215,190),.30,.93), ("tread",(93,83,77),.27,.86),
    ("canvas",(43,57,75),.24,.87), ("shoe-cap",(87,100,112),.28,.95),
    ("sock",(226,214,193),.15,.98), ("sock-blue",(97,133,152),.16,.98),
    ("pack",(45,60,86),.25,.90), ("pack-edge",(29,41,61),.28,.90),
    ("trim",(186,113,61),.31,.95), ("pull",(233,171,87),.38,.98),
)):
    rect=(32+index%7*128,268+index//7*106,93,88)
    fill(rect,rgb,gloss,ao)
    palette[key] = coord(rect,.5,.5)


def save_texture(name, array, noncolor=False):
    texture = bpy.data.images.new(name,size,size,alpha=True)
    if noncolor:
        texture.colorspace_settings.name = "Non-Color"
    texture.pixels.foreach_set(array.astype(np.float32).ravel())
    texture.filepath_raw = str(assets / (name+".png"))
    texture.file_format = "PNG"
    texture.save()
    texture.pack()
    return texture


albedo = save_texture("Aarav_Atlas", image)
mask_map = save_texture("Aarav_Surface", masks, True)
mat=bpy.data.materials.new("Aarav_Atlas")
mat.use_nodes=True
nodes=mat.node_tree.nodes
surface=nodes.get("Principled BSDF")
base_node=nodes.new("ShaderNodeTexImage")
base_node.image=albedo
mask_node=nodes.new("ShaderNodeTexImage")
mask_node.image=mask_map
rough=nodes.new("ShaderNodeMath")
rough.operation="SUBTRACT"
rough.inputs[0].default_value=1
links=mat.node_tree.links
links.new(base_node.outputs["Color"],surface.inputs["Base Color"])
links.new(mask_node.outputs["Alpha"],rough.inputs[1])
links.new(rough.outputs[0],surface.inputs["Roughness"])


def set_uv(obj, mapping):
    mesh=obj.data
    old=mesh.uv_layers.active
    original=[l.uv.copy() for l in old.data] if old else None
    for prev in list(mesh.uv_layers):
        mesh.uv_layers.remove(prev)
    uv=mesh.uv_layers.new(name="UVMap")
    for f in mesh.polygons:
        for i in f.loop_indices:
            p=mesh.vertices[mesh.loops[i].vertex_index].co
            uv.data[i].uv=mapping(p,f,original[i] if original else (0,0))
        f.material_index=0
    mesh.materials.clear()
    mesh.materials.append(mat)


def body_uv(p,f,uv):
    return coord(face, .5+p.x/(2*skin_x),(p.z-skin_bottom)/(skin_top-skin_bottom))


def eyes_uv(p,f,uv):
    center=math.copysign(.03355,p.x)
    return coord(eye,.5+(p.x-center)/.043,.5+(p.z-1.3214)/.053)


def clothing_uv(p,f,uv):
    if f.material_index==0:
        return coord(cotton,uv[0],uv[1])
    return coord(denim,(abs(p.x)-.025)/.13,(p.z-.443)/.36)


def shoe_uv(p,f,uv):
    if f.center.z>.105 and f.center.y>-.085:
        return coord(sock,.5+.46*math.atan2(p.y,abs(p.x)-.17)/math.pi,(p.z-.104)/.074)
    if f.center.z<.008:
        return palette["tread" if f.center.z<-.013 else "rubber"]
    return palette["canvas"]


set_uv(body,body_uv)
set_uv(eyes,eyes_uv)
set_uv(shirt,clothing_uv)
set_uv(shoes,shoe_uv)
set_uv(hair,lambda p,f,uv:palette["root-hair"])
mesh_sources=[(body,.461,.218),(eyes,1,1),(shirt,.56,.30),(shoes,.42,.22)]


def mesh_object(name, verts, faces, uvs, bone):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    obj.parent=rig
    arm=obj.modifiers.new("Armature","ARMATURE")
    arm.object=rig
    group=obj.vertex_groups.new(name=bone)
    group.add(list(range(len(verts))),1,"REPLACE")
    texture=mesh.uv_layers.new(name="UVMap")
    mesh.materials.append(mat)
    for f in mesh.polygons:
        f.use_smooth=True
        for li in f.loop_indices:
            texture.data[li].uv=uvs[mesh.loops[li].vertex_index]
    return obj


def spline(points, steps):
    points = [Vector(p) for p in points]
    output=[]
    for j in range(len(points)-1):
        p0,p1,p2,p3=points[max(0,j-1)],points[j],points[j+1],points[min(j+2,len(points)-1)]
        for k in range(steps):
            t=k/steps
            output.append(.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+
                               (-p0+3*p1-3*p2+p3)*t*t*t))
    return output+[points[-1]]


def sweep(name, points, radius, bone, uv_for, steps=4, sides=9, hair_profile=False):
    sections=spline(points,steps)
    verts, faces, uvs=[],[],[]
    for i,p in enumerate(sections):
        t=i/(len(sections)-1)
        tangent=(sections[min(len(sections)-1,i+1)]-sections[max(0,i-1)]).normalized()
        outward=(p-Vector((0,-.045,1.34))).normalized() if hair_profile else Vector((0,1,0))
        across=tangent.cross(outward).normalized()
        up=across.cross(tangent).normalized()
        envelope=(.22+.78*math.sin(math.pi*t)**.63)*(1-.64*t) if hair_profile else (.30+.70*math.sin(math.pi*t)**.48)
        for j in range(sides):
            angle=2*math.pi*j/sides
            verts.append(p + across*(math.cos(angle)*radius[0]*envelope) +
                         up*(math.sin(angle)*radius[1]*envelope))
            uvs.append(uv_for(.5+.5*math.sin(angle),t))
    for i in range(len(sections)-1):
        for j in range(sides):
            n=i*sides+j
            next_j=i*sides+(j+1)%sides
            faces.append((n,next_j,next_j+sides,n+sides))
    faces += [tuple(range(sides-1,-1,-1)),tuple(range(len(verts)-sides,len(verts)))]
    return mesh_object(name,verts,faces,uvs,bone)


# The cap bridges the sculpted clumps with a continuous natural hairline.
surface_tree=BVHTree.FromPolygons([v.co for v in body.data.vertices],[p.vertices[:] for p in body.data.polygons])
cap_verts,cap_uvs,cap_faces=[],[],[]
rings, sides = 10, 40
for ring in range(rings):
    fraction = ring/rings
    for i in range(sides):
        angle=2*math.pi*i/sides
        forward=max(0,math.cos(angle))
        base=1.331+.040*forward**2+.008*math.sin(2*angle)*forward
        z=base+(1.475-base)*fraction
        radius=math.sqrt(max(.015,1-((z-1.336)/.139)**2))
        center=Vector((.005,-.048,z))
        away=Vector((math.sin(angle),-math.cos(angle),0))
        point=Vector((.005+away.x*.097*radius,-.048+away.y*.108*radius,z))
        underlying,*_=surface_tree.ray_cast(center+away*.27,-away,.28)
        if underlying and (point-center).dot(away) < (underlying-center).dot(away)+.004:
            point = underlying + away*.004
        cap_verts.append(point)
        cap_uvs.append(palette["root-hair"])
for ring in range(rings-1):
    for i in range(sides):
        a=ring*sides+i
        b=ring*sides+(i+1)%sides
        cap_faces.append((a,b,b+sides,a+sides))
cap_faces.append(tuple(range((rings-1)*sides,rings*sides)))
cap=mesh_object("Continuous sculpted hairline",cap_verts,cap_faces,cap_uvs,head_bone)
mesh_sources.append((cap,.58,.32))
hair.hide_set(True)
hair.hide_render=True

locks_specs=[
    ((.071,-.074,1.416),(.055,-.122,1.443),(.020,-.152,1.445),(-.028,-.165,1.414),(-.065,-.149,1.375)),
    ((.078,-.058,1.419),(.063,-.095,1.457),(.030,-.133,1.470),(-.020,-.156,1.451),(-.059,-.150,1.416)),
    ((.067,-.025,1.430),(.060,-.049,1.476),(.017,-.075,1.495),(-.044,-.115,1.473),(-.080,-.132,1.423)),
    ((.049,.009,1.434),(.039,-.006,1.478),(-.009,-.039,1.499),(-.065,-.079,1.466),(-.092,-.094,1.410)),
    ((.018,.030,1.430),(.009,.018,1.475),(-.038,-.009,1.480),(-.083,-.052,1.445),(-.098,-.085,1.395)),
    ((.051,-.102,1.420),(.057,-.142,1.411),(.081,-.138,1.382),(.077,-.127,1.354),(.073,-.117,1.334)),
    ((.082,-.071,1.424),(.095,-.092,1.410),(.101,-.103,1.381),(.087,-.102,1.352),(.081,-.087,1.332)),
    ((-.068,-.116,1.427),(-.090,-.118,1.403),(-.097,-.113,1.371),(-.083,-.109,1.348),(-.077,-.105,1.332)),
    ((.030,.015,1.471),(.058,.037,1.445),(.067,.045,1.400),(.049,.055,1.359),(.025,.040,1.332)),
    ((-.010,.020,1.478),(-.012,.050,1.444),(-.004,.057,1.401),(.005,.056,1.365),(.000,.042,1.328)),
    ((-.047,.013,1.466),(-.060,.036,1.432),(-.064,.049,1.390),(-.050,.049,1.353),(-.029,.038,1.330)),
    ((.031,-.126,1.435),(.014,-.152,1.422),(-.012,-.160,1.409),(-.023,-.160,1.385),(-.039,-.151,1.381)),
    ((-.064,-.064,1.436),(-.083,-.081,1.420),(-.101,-.082,1.393),(-.089,-.084,1.364),(-.084,-.085,1.346)),
]
for i,pts in enumerate(locks_specs):
    obj=sweep(f"Swept sculpted lock {i+1:02d}",pts,(.037,.023) if i<5 else (.022,.013) if i>=11 else (.028,.016),
              head_bone,lambda u,v:coord(locks,u,v),hair_profile=True)
    mesh_sources.append((obj,.45,.22))

# Skin-conforming sculpted eyebrow strips replace the alpha cards.
surface_tree=BVHTree.FromPolygons([v.co for v in body.data.vertices],[p.vertices[:] for p in body.data.polygons])
for side in (-1,1):
    verts,uvs,faces=[],[],[]
    for i in range(13):
        t=i/12
        x=side*(.015+.054*t)
        z=1.339+.008*math.sin(math.pi*t)-.0035*t+.0009*math.sin(t*8+side)
        thick=.0010+.0027*math.sin(math.pi*t)**.5
        for offset in (-1,1):
            actual_z=z+thick*offset
            hit,*_=surface_tree.ray_cast(Vector((x,-.35,actual_z)),Vector((0,1,0)))
            y=hit.y-.0025 if hit else -.117
            verts.append((x,y,actual_z))
            uvs.append(palette["brow"])
        if i:
            faces.append((i*2-2,i*2-1,i*2+1,i*2) if side==1 else (i*2,i*2+1,i*2-1,i*2-2))
    mesh_sources.append((mesh_object(f"Sculpted brow {side}",verts,faces,uvs,head_bone),1,1))

# Small rounded canvas backpack with an original two-tone pocket and pull tab.
def pack_shell(name, center, radius, key):
    cx,cy,cz=center
    rx,ry,rz=radius
    verts,uvs,faces=[],[],[]
    levels=[(-1,.25),(-.91,.76),(-.68,.95),(.35,1),(.76,.89),(.96,.51),(1,.13)]
    for i,(z,taper) in enumerate(levels):
        for j in range(16):
            t=2*math.pi*j/16
            shape=lambda a: math.copysign(abs(a)**.72,a)
            verts.append((cx+rx*taper*shape(math.cos(t)),
                          cy+ry*taper*shape(math.sin(t)),cz+z*rz))
            uvs.append(palette[key])
    for i in range(len(levels)-1):
        for j in range(16):
            a=i*16+j
            b=i*16+(j+1)%16
            faces.append((a,b,b+16,a+16))
    faces.extend([tuple(range(15,-1,-1)),tuple(range(96,112))])
    return mesh_object(name,verts,faces,uvs,spine_bone)


mesh_sources.append((pack_shell("Canvas backpack",(0,.113,.994),(.112,.057,.151),"pack"),.65,.28))
mesh_sources.append((pack_shell("Rounded front pocket",(0,.168,.963),(.087,.024,.073),"pack-edge"),.48,.23))
for side in (-1,1):
    straps=[(side*.070,.104,1.104),(side*.079,.027,1.168),(side*.084,-.050,1.160),
            (side*.080,-.106,1.093),(side*.082,-.114,1.018),(side*.104,-.058,.960),
            (side*.110,.074,.930)]
    strap=sweep(f"Canvas strap {side}",straps,(.017,.007),spine_bone,
                lambda u,v: palette["pack-edge"],3,7)
    mesh_sources.append((strap,.55,.28))
mesh_sources.append((sweep("Pocket zipper", [(-.073,.182,.994),(-.038,.194,1.005),
                    (.035,.194,1.005),(.073,.182,.994)],(.0034,.003),spine_bone,
                    lambda u,v:palette["trim"],3,6),.75,.33))
mesh_sources.append((sweep("Brass zipper pull", [(.04,.196,1.006),(.043,.200,.994),(.046,.195,.978)],
                    (.005,.003),spine_bone,lambda u,v:palette["pull"],3,6),.85,.35))

# Two broad crest seams on each shoe, weighted to the original foot bones.
for side,suffix in ((1,"Left"),(-1,"Right")):
    for index in range(3):
        y=-.089-index*.012
        x=side*.172
        lace=sweep(f"{suffix} lace {index}",[(x-.025,y,.044),(x,y-.004,.053),(x+.025,y,.042)],
                   (.003,.003),"mixamorig:"+suffix+"Foot",lambda u,v:palette["lace"],3,6)
        mesh_sources.append((lace,.62,.2))


def select(objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]


def weighted_vertices(obj):
    names={group.index:group.name for group in obj.vertex_groups}
    unweighted=0
    for v in obj.data.vertices:
        source=[(e.group,e.weight) for e in v.groups if names[e.group] in deform]
        ordered=sorted(source,key=lambda e:e[1],reverse=True)[:4]
        if not ordered or sum(w for _,w in ordered)<.000001:
            unweighted+=1
            continue
        total=sum(w for _,w in ordered)
        for i,_ in source:
            obj.vertex_groups[i].remove([v.index])
        for i,w in ordered:
            obj.vertex_groups[i].add([v.index],w/total,"REPLACE")
    return unweighted


def merge_level(level):
    objects=[]
    for source,one,two in mesh_sources:
        obj=source.copy()
        obj.data=source.data.copy()
        bpy.context.collection.objects.link(obj)
        ratio=(1,one,two)[level]
        if ratio<1:
            select([obj])
            mod=obj.modifiers.new("LOD collapse","DECIMATE")
            mod.ratio=ratio
            bpy.ops.object.modifier_apply(modifier=mod.name)
        objects.append(obj)
    select(objects)
    bpy.ops.object.join()
    obj=bpy.context.object
    obj.name=f"Aarav_LOD{level}"
    obj.data.name=obj.name
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.data.calc_loop_triangles()
    return obj,{"lod":level,"triangles":len(obj.data.loop_triangles),"vertices":len(obj.data.vertices),
                "materials":len(obj.data.materials),"unweighted":weighted_vertices(obj)}


lods,stats=zip(*(merge_level(i) for i in range(3)))
assert rig_before == {bone.name:[tuple(bone.head_local),tuple(bone.tail_local)] for bone in bones}
assert all(stat["unweighted"]==0 for stat in stats),stats
select([rig,*lods])
bpy.ops.export_scene.fbx(filepath=str(assets/"Aarav_03.fbx"),use_selection=True,
    add_leaf_bones=False,bake_anim=False,axis_forward="-Z",axis_up="Y",path_mode="STRIP")

for obj,_,_ in mesh_sources:
    obj.hide_set(True)
    obj.hide_render=True
for obj in lods[1:]:
    obj.hide_set(True)
    obj.hide_render=True
select([lods[0]])
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(recordings/"Aarav_03.blend"))
(recordings/"mesh-metrics.json").write_text(json.dumps(
    {"bones":len(deform),"rest_bone_transforms_preserved":True,"meshes":stats},indent=2),encoding="utf-8")


def aim(obj, at):
    obj.rotation_euler=(Vector(at)-obj.location).to_track_quat("-Z","Y").to_euler()


scene=bpy.context.scene
scene.render.engine="CYCLES"
scene.cycles.samples=12
scene.cycles.use_denoising=True
scene.render.resolution_x=800
scene.render.resolution_y=800
scene.render.resolution_percentage=100
scene.world.color=(.23,.23,.23)
for location,energy,size,color in (((-2,-3,3),390,2.5,(1,.88,.73)),
    ((2,-2,2.2),180,2.3,(.75,.87,1)),((.6,2,3),350,2.8,(1,.79,.57))):
    bpy.ops.object.light_add(type="AREA",location=location)
    light=bpy.context.object
    light.data.energy=energy
    light.data.size=size
    light.data.color=color
    aim(light,(0,0,1))
bpy.ops.object.camera_add()
cam=bpy.context.object
cam.data.type="ORTHO"
scene.camera=cam
for name,loc,target,zoom in (
    ("Blender-face",(.20,-2,1.36),(0,-.065,1.344),.39),
    ("Blender-full",(.67,-3,1.06),(0,0,.77),1.70),
    ("Blender-hair",(-.52,-.45,1.68),(0,-.045,1.38),.38),
):
    cam.location=loc
    aim(cam,target)
    cam.data.ortho_scale=zoom
    scene.render.filepath=str(recordings/(name+".png"))
    bpy.ops.render.render(write_still=True)



