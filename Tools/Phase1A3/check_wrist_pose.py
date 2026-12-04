"""Compare the original Blender stress pose against the shaped mesh."""
import bpy
import json
import math
import sys
from pathlib import Path
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

label=sys.argv[-1]
out=Path.cwd()/"Recordings"/"Phase1A3"
rig=bpy.data.objects["Aarav_Rig"]
skin=bpy.data.objects["Human_export"]
wear=bpy.data.objects["Human.male_casualsuit02_export"]
for obj in (skin,wear):
    obj.hide_set(False)
    obj.hide_viewport=False

angles={"LeftForeArm":(0,0,-75),"RightForeArm":(0,0,65),
        "LeftUpLeg":(50,0,0),"LeftLeg":(-82,0,0),"RightUpLeg":(-18,0,0),
        "RightLeg":(-24,0,0)}
for bone in rig.pose.bones:
    name=bone.name.split(":")[-1]
    if name in angles:
        bone.rotation_mode="XYZ"
        bone.rotation_euler=[math.radians(a) for a in angles[name]]
bpy.context.view_layer.update()

def mesh_tree(obj, region):
    graph=bpy.context.evaluated_depsgraph_get()
    posed=obj.evaluated_get(graph).data
    original=obj.data
    original.calc_loop_triangles()
    faces=[t.vertices[:] for t in original.loop_triangles
           if all(region(original.vertices[i].co) for i in t.vertices)]
    return BVHTree.FromPolygons([obj.matrix_world@v.co for v in posed.vertices], faces, all_triangles=True)

tee=mesh_tree(wear,lambda p:p.z>.720)
def inside_wrist(sign):
    posed = skin.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    inside=0
    for rest,vertex in zip(skin.data.vertices,posed.vertices):
        if sign*rest.co.x<.318 or rest.co.z>.96:
            continue
        point=skin.matrix_world@vertex.co
        front,*_=tee.ray_cast(Vector((point.x,-.46,point.z)),Vector((0,1,0)),.90)
        back,*_=tee.ray_cast(Vector((point.x,.46,point.z)),Vector((0,-1,0)),.90)
        if front and back and back.y-front.y>.045 and front.y+.001<point.y<back.y-.001:
            inside+=1
    return inside

def possible_inside():
    return {label_side:inside_wrist(sign) for label_side,sign in (("left",1),("right",-1))}

unadjusted=possible_inside()
if label=="After":
    for side,sign in (("Left",1),("Right",-1)):
        if unadjusted[side.lower()]==0:
            continue
        forearm=rig.pose.bones["mixamorig:"+side+"ForeArm"]
        hand=rig.pose.bones["mixamorig:"+side+"Hand"]
        current=hand.head.copy()
        dest=Vector((sign*max(.205,abs(current.x)),min(-.121,current.y),current.z))
        pivot=forearm.head.copy()
        correction=(current-pivot).rotation_difference(dest-pivot)
        forearm.matrix=Matrix.Translation(pivot) @ correction.to_matrix().to_4x4() @ Matrix.Translation(-pivot) @ forearm.matrix
    bpy.context.view_layer.update()

review={"pose":"Phase 1A.2 review elbow and knee bend",
        "wrist_vertices_inside_tee_uncorrected":unadjusted,
        "wrist_vertices_inside_tee_rendered":possible_inside(),
        "adjusted_pose":label=="After"}
(out/f"{label}-wrist-intersections.json").write_text(json.dumps(review,indent=2),encoding="utf-8")

def aim(obj, at):
    obj.rotation_euler=(Vector(at)-obj.location).to_track_quat("-Z","Y").to_euler()

scene=bpy.context.scene
scene.render.engine="CYCLES"
scene.cycles.samples=12
scene.cycles.use_denoising=True
scene.render.resolution_x=700
scene.render.resolution_y=750
scene.render.resolution_percentage=100
scene.world.color=(.28,.28,.28)
for xyz, watts in (((-2,-3,3),490),((2,-2,3),270),((.6,2,3),400)):
    bpy.ops.object.light_add(type="AREA",location=xyz)
    light=bpy.context.object
    light.data.energy=watts
    light.data.size=2.7
    aim(light,(0,0,1))
bpy.ops.object.camera_add(location=(.69,-2.8,1.08))
cam=bpy.context.object
cam.data.type="ORTHO"
cam.data.ortho_scale=1.62
aim(cam,(0,0,.76))
scene.camera=cam
scene.render.filepath=str(out/f"{label}-Blender-stress.png")
bpy.ops.render.render(write_still=True)


