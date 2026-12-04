"""Build the experimental GullyVerse humanoid, model evidence and Unity FBX."""
import addon_utils
import bpy
import bmesh
import importlib
import json
import math
import shutil
from pathlib import Path
from mathutils import Vector

root = Path.cwd()
scratch = root / "Logs" / "Phase1A2"
assets = scratch / "mpfb-assets"
out = root / "Recordings" / "Phase1A2"
unity = root / "Assets" / "GullyVerse" / "Experiments" / "Phase1A2"
module = addon_utils.enable("bl_ext.user_default.mpfb", default_set=True)
assert module is not None, "Install the MPFB 2.0.18 Blender extension before running"
services = importlib.import_module(module.__name__ + ".services")
Human = services.HumanService
Targets = services.TargetService
Objects = services.ObjectService
Export = services.ExportService
target_root = Path(module.__file__).parent / "data" / "targets"


def color(rgb):
    return tuple((value / 255 + 0.055) ** 2.4 / 1.055 ** 2.4 if value > 10
                 else value / 255 / 12.92 for value in rgb) + (1,)


def material(name, rgb, image=None):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = color(rgb)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Roughness"].default_value = 0.8
    if image is not None:
        node = mat.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = image
        mat.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])
    return mat


def parts(mesh):
    adjacent = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacent[a].add(b)
        adjacent[b].add(a)
    remaining = set(range(len(adjacent)))
    while remaining:
        start = remaining.pop()
        stack = [start]
        group = {start}
        while stack:
            linked = adjacent[stack.pop()] & remaining
            remaining.difference_update(linked)
            group.update(linked)
            stack.extend(linked)
        yield group


def asset(category, name, kind):
    return Human.add_mhclo_asset(str(assets / category / name / (name + ".mhclo")),
                                 body, asset_type=kind, subdiv_levels=0, material_type="GAMEENGINE")


def bounds(obj, indices):
    points = [obj.data.vertices[i].co for i in indices]
    return [min(v.z for v in points), max(v.z for v in points)]


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete()
macro = Targets.get_default_macro_info_dict()
macro.update(gender=0.92, age=0.235, muscle=0.30, weight=0.48)
body = Human.create_human(macro_detail_dict=macro)
for target, weight in (
    ("head/head-scale-horiz-incr", .72), ("head/head-scale-vert-incr", .32),
    ("head/head-scale-depth-incr", .43), ("eyes/l-eye-scale-incr", .68),
    ("eyes/r-eye-scale-incr", .68), ("cheek/l-cheek-volume-incr", .57),
    ("cheek/r-cheek-volume-incr", .57), ("chin/chin-height-decr", .42),
    ("nose/nose-width1-incr", .22),
):
    Targets.load_target(body, str(target_root / (target + ".target.gz")), weight=weight)
bpy.context.view_layer.update()
Human.add_builtin_rig(body, "mixamo_unity")
wear = asset("clothes", "male_casualsuit02", "Clothes")
sneakers = asset("clothes", "shoes03", "Clothes")
hair = asset("hair", "short02", "Hair")
eyes = asset("eyes", "low-poly", "Eyes")
brows = asset("eyebrows", "eyebrow001", "Eyebrows")
brows.data.materials[0].name = "Aarav_Brows"
shutil.copyfile(assets / "eyebrows" / "eyebrow001" / "eyebrow001.png", unity / "Aarav_Brows.png")
skin = material("Aarav_Skin", (174, 108, 74))
ink = material("Aarav_Hair", (40, 27, 24))
denim = material("Aarav_Denim", (55, 72, 93))
shoe = material("Aarav_Canvas", (43, 52, 70))
rubber = material("Aarav_Rubber", (231, 219, 199))
body.data.materials.clear()
body.data.materials.append(skin)

# Bake the mixed character proportions into bind geometry before FBX export.
for obj in (body, wear, sneakers, hair, eyes, brows):
    if obj.data.shape_keys is not None:
        mixed = obj.shape_key_add(name="ResolvedBind", from_mix=True)
        coords = [point.co.copy() for point in mixed.data]
        obj.shape_key_clear()
        for vertex, point in zip(obj.data.vertices, coords):
            vertex.co = point
# Keep the existing fitted quad loops and skin weights. Cut the native
# trouser geometry at knee height to create shorts without squeezing the legs.
bpy.context.view_layer.update()
groups = sorted(parts(wear.data), key=len, reverse=True)
top, pants = groups[:2]
top_low, top_high = bounds(wear, top)
pants_low, pants_high = bounds(wear, pants)
hem = pants_low + (pants_high - pants_low) * .53

# Keep the calf and shin portions of the body visible after shortening trousers.
for modifier in body.modifiers:
    if modifier.type != "MASK" or not modifier.vertex_group or "Delete" not in modifier.vertex_group:
        continue
    if "casual" not in (modifier.name + modifier.vertex_group).lower():
        continue
    group = body.vertex_groups.get(modifier.vertex_group)
    if group:
        group.remove([v.index for v in body.data.vertices if v.co.z < hem + .045 or (abs(v.co.x) > .183 and v.co.z > top_low)])

# Single stripe atlas. Rows align to torso height independently of seam UVs.
atlas = bpy.data.images.new("Aarav_Stripes", width=32, height=256, alpha=False)
stripe = [(238, 219, 187), (118, 166, 192), (195, 116, 78)]
rgba = []
for row in range(256):
    band = row % 43
    tone = stripe[1 if 13 <= band < 24 else 2 if 30 <= band < 34 else 0]
    rgba.extend([channel / 255 for channel in tone] + [1] for _ in range(32))
atlas.pixels.foreach_set([channel for pixel in rgba for channel in pixel])
atlas.filepath_raw = str(unity / "Aarav_Stripes.png")
atlas.file_format = "PNG"
atlas.save()
atlas.pack()
shirt = material("Aarav_StripedCotton", (238, 219, 187), atlas)
wear.data.materials.clear()
wear.data.materials.append(shirt)
wear.data.materials.append(denim)
uv = wear.data.uv_layers.active or wear.data.uv_layers.new()
for face in wear.data.polygons:
    if not all(i in top for i in face.vertices):
        face.material_index = 1
        continue
    for index in face.loop_indices:
        co = wear.data.vertices[wear.data.loops[index].vertex_index].co
        uv.data[index].uv = (.5 + math.atan2(co.x, -co.y) / (2 * math.pi),
                             (co.z - top_low) / (top_high - top_low))

# Slice the fitted long-sleeve proxy into short sleeves at the upper arms.
# BMesh carries the original weights and UV layer through both cuts.
bm = bmesh.new()
bm.from_mesh(wear.data)
for direction in (-1, 1):
    axis = Vector((direction, 0, 0))
    center = Vector((.211 * direction, 0, top_low + .64 * (top_high - top_low)))
    faces = [face for face in bm.faces if face.material_index == 0]
    edges = {edge for face in faces for edge in face.edges}
    vertices = {vert for face in faces for vert in face.verts}
    geo = list(vertices) + list(edges) + faces
    bmesh.ops.bisect_plane(bm, geom=geo, dist=.00004, plane_co=center,
                           plane_no=axis, clear_outer=True)
faces = [face for face in bm.faces if face.material_index == 1]
edges = {edge for face in faces for edge in face.edges}
vertices = {vert for face in faces for vert in face.verts}
bmesh.ops.bisect_plane(bm, geom=list(vertices) + list(edges) + faces,
                       dist=.00004, plane_co=(0, 0, hem), plane_no=(0, 0, 1),
                       clear_inner=True)
bm.to_mesh(wear.data)
bm.free()
for vertex in wear.data.vertices:
    co = vertex.co
    if top_low <= co.z <= top_low + .065 and abs(co.x) < .17:
        co.x *= 1.045
        co.y *= 1.10

hair.data.materials.clear()
hair.data.materials.append(ink)
low, high = bounds(hair, range(len(hair.data.vertices)))
for vertex in hair.data.vertices:
    fraction = (vertex.co.z - low) / (high - low)
    vertex.co.z += .040 * fraction ** 1.5 + .008 * math.sin(58 * vertex.co.x + 28 * vertex.co.y) * fraction
    vertex.co.x = vertex.co.x * 1.10 + .041 * fraction ** 2
    vertex.co.y *= 1.10

shoe_low, shoe_high = bounds(sneakers, range(len(sneakers.data.vertices)))
sneakers.data.materials.clear()
sneakers.data.materials.append(shoe)
sneakers.data.materials.append(rubber)
for face in sneakers.data.polygons:
    face.material_index = int(face.center.z < shoe_low + .23 * (shoe_high - shoe_low))

eyes.data.materials.clear()
sclera = material("Aarav_Sclera", (225, 218, 202))
iris = material("Aarav_Iris", (65, 39, 26))
pupil = material("Aarav_Pupil", (20, 13, 12))
for mat in (sclera, iris, pupil):
    eyes.data.materials.append(mat)
for eye in parts(eyes.data):
    if len(eye) < 10:
        continue
    vertices = [eyes.data.vertices[i].co for i in eye]
    center = sum(vertices, Vector()) / len(vertices)
    front = min(c.y for c in vertices)
    for face in eyes.data.polygons:
        if face.vertices[0] in eye:
            depth = (center.y - face.center.y) / max(center.y - front, .0001)
            face.material_index = 2 if depth > .95 else 1 if depth > .70 else 0

source_root = body.parent
copy = Export.create_character_copy(body, name_suffix="_export")
copy_body = Objects.find_object_of_type_amongst_nearest_relatives(copy, "Basemesh")
Export.bake_modifiers_remove_helpers(copy_body, bake_masks=True, bake_subdiv=False,
                                     remove_helpers=True, also_proxy=True)
source = [source_root] + Objects.get_list_of_children(source_root)
for obj in reversed(source):
    bpy.data.objects.remove(obj, do_unlink=True)
export_objects = [copy] + Objects.get_list_of_children(copy)
rig = next(obj for obj in export_objects if obj.type == "ARMATURE")
rig.name = "Aarav_Rig"
deform = {bone.name for bone in rig.data.bones if bone.use_deform}
mesh_objects = [obj for obj in export_objects if obj.type == "MESH"]
# Reduce the sole and the skin after masks are baked. Keep the shirt and face
# landmarks intact enough for the deformation test, then re-normalize weights.
for obj in mesh_objects:
    if obj == copy_body or "shoes03" in obj.name:
        Objects.activate_blender_object(obj, deselect_all=True)
        reduce = obj.modifiers.new(name="Android triangle budget", type="DECIMATE")
        reduce.ratio = .76 if obj == copy_body else .52
        bpy.ops.object.modifier_apply(modifier=reduce.name)
report = []
for obj in mesh_objects:
    mesh = obj.data
    mesh.calc_loop_triangles()
    names = {group.index: group.name for group in obj.vertex_groups}
    weights = [[entry for entry in vertex.groups
                if names[entry.group] in deform and entry.weight > 0.0001] for vertex in mesh.vertices]
    # Match the Android skinning limit and normalize its surviving influences.
    for vertex, influences in zip(mesh.vertices, weights):
        strongest = sorted(influences, key=lambda group: group.weight, reverse=True)[:4]
        values = [(g.group, g.weight) for g in strongest]
        total = sum(value for _, value in values)
        for g in [g.group for g in vertex.groups if names[g.group] in deform]:
            obj.vertex_groups[g].remove([vertex.index])
        for g, value in values:
            obj.vertex_groups[g].add([vertex.index], value / total, "REPLACE")
    edge_uses = {tuple(sorted(e.vertices)): 0 for e in mesh.edges}
    for face in mesh.polygons:
        for edge in face.edge_keys:
            edge_uses[tuple(sorted(edge))] += 1
    report.append(dict(name=obj.name, vertices=len(mesh.vertices), triangles=len(mesh.loop_triangles),
                       materials=[m.name for m in mesh.materials], unweighted=sum(not w for w in weights),
                       trimmed_to_four=sum(len(w) > 4 for w in weights),
                       boundary_edges=sum(n == 1 for n in edge_uses.values()),
                       nonmanifold_junctions=sum(n > 2 for n in edge_uses.values())))

bpy.ops.object.select_all(action="DESELECT")
for obj in export_objects:
    obj.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(unity / "Aarav_01.fbx"), use_selection=True,
                        add_leaf_bones=False, bake_anim=False, axis_forward="-Z", axis_up="Y",
                        path_mode="STRIP")
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(out / "Aarav_01.blend"))

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 12
scene.cycles.use_denoising = True
scene.render.resolution_x = 660
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.world.color = (.34, .34, .34)
all_coords = [obj.matrix_world @ v.co for obj in mesh_objects for v in obj.data.vertices]
height = max(v.z for v in all_coords)
for position, energy, size in (((-2,-4,4), 320, 3), ((2,-1,3), 170, 2), ((0,2,3.2), 260, 2.4)):
    bpy.ops.object.light_add(type="AREA", location=position)
    light = bpy.context.object
    light.data.energy = energy
    light.data.size = size
    aim(light, (0,0,height*.55))
bpy.ops.object.camera_add()
cam = bpy.context.object
scene.camera = cam
cam.data.type = "ORTHO"


def render(label, location, point, scale):
    cam.location = location
    aim(cam, point)
    cam.data.ortho_scale = scale
    scene.render.filepath = str(out / (label + ".png"))
    bpy.ops.render.render(write_still=True)


def snapshot():
    dg = bpy.context.evaluated_depsgraph_get()
    return {obj.name: [v.co.copy() for v in obj.evaluated_get(dg).data.vertices] for obj in mesh_objects}


bind = snapshot()
pose = {"LeftForeArm": (0, 0, -75), "RightForeArm": (0, 0, 65),
        "LeftUpLeg": (50, 0, 0), "LeftLeg": (-82, 0, 0),
        "RightUpLeg": (-18, 0, 0), "RightLeg": (-24, 0, 0)}
for bone in rig.pose.bones:
    for name, rotation in pose.items():
        if bone.name.endswith(name):
            bone.rotation_mode = "XYZ"
            bone.rotation_euler = [math.radians(v) for v in rotation]
bpy.context.view_layer.update()
moved = snapshot()
for entry in report:
    entry["stress_pose_peak_displacement_m"] = round(max(
        ((a-b).length for a,b in zip(bind[entry["name"]], moved[entry["name"]])), default=0), 4)
(out / "blender-mesh-metrics.json").write_text(json.dumps(dict(meshes=report, total_triangles=sum(
    obj["triangles"] for obj in report), deform_bones=len(deform), bones=len(rig.data.bones),
    posed_bones=[b.name for b in rig.pose.bones if any(b.name.endswith(n) for n in pose)],
    bind_height_m=round(height, 3)), indent=2), encoding="utf-8")
render("Blender-stress-pose", (.95,-3,height*.78), (0,0,height*.53), height*1.20)
for bone in rig.pose.bones:
    bone.rotation_euler = (0,0,0)
bpy.context.view_layer.update()
render("Blender-face", (.20,-2,height*.89), (0,0,height*.87), .46)
render("Blender-front-bind", (0,-3,height*.52), (0,0,height*.52), height*1.16)




