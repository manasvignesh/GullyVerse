"""Bake GullyVerse's greeting on the CC0 Quaternius humanoid skeleton with Blender 5.2."""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector


def aim(bone, direction, weight):
    matrix = bone.matrix.copy()
    current = (bone.tail - bone.head).normalized()
    rotation = current.rotation_difference(Vector(direction).normalized())
    weighted = Quaternion().slerp(rotation, weight)
    posed = weighted.to_matrix().to_4x4() @ matrix
    posed.translation = matrix.translation
    bone.matrix = posed
    bpy.context.view_layer.update()


def smoothstep(value):
    value = min(1.0, max(0.0, value))
    return value * value * (3.0 - 2.0 * value)


def main(source, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    scene = bpy.context.scene
    rig = next(obj for obj in scene.objects if obj.type == "ARMATURE")
    idle = next(action for action in bpy.data.actions if action.name.endswith("|Idle_Loop"))
    rig.animation_data.action = idle
    scene.frame_set(round(idle.frame_range[0]))
    idle_pose = {bone.name: bone.matrix_basis.copy() for bone in rig.pose.bones}
    rig.animation_data_clear()
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)

    scene.render.fps = 30
    scene.frame_start = 1
    scene.frame_end = 55
    arm = rig.pose.bones["upperarm_r"]
    forearm = rig.pose.bones["lowerarm_r"]
    hand = rig.pose.bones["hand_r"]
    finger_bones = [bone for bone in hand.children_recursive if bone.name.endswith("_r")]

    for frame in range(scene.frame_start, scene.frame_end + 1):
        scene.frame_set(frame)
        for bone in rig.pose.bones:
            bone.rotation_mode = "QUATERNION"
            bone.matrix_basis = idle_pose[bone.name]
        bpy.context.view_layer.update()

        amount = smoothstep((frame - 3) / 13) * smoothstep((55 - frame) / 14)
        wrist_sway = math.sin((frame - 15) * math.tau / 13) * 0.26
        aim(arm, (-0.84, -0.17, -0.51), amount)
        aim(forearm, (-0.14 + wrist_sway * 0.45, -0.28, 0.95), amount)
        aim(hand, (-0.14 + wrist_sway, -0.30, 0.95), amount)
        for finger in finger_bones:
            finger.rotation_quaternion = finger.rotation_quaternion.slerp(Quaternion(), amount * 0.60)
        for bone in rig.pose.bones:
            bone.keyframe_insert(data_path="location", frame=frame, group=bone.name)
            bone.keyframe_insert(data_path="rotation_quaternion", frame=frame, group=bone.name)
            bone.keyframe_insert(data_path="scale", frame=frame, group=bone.name)

    rig.animation_data.action.name = "GullyVerse_Wave"
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(output),
        use_selection=True,
        object_types={"ARMATURE"},
        add_leaf_bones=False,
        axis_forward="-Z",
        axis_up="Y",
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.35,
    )


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1:]
    if len(arguments) != 2:
        raise SystemExit("Pass the Quaternius source FBX and destination FBX after --.")
    main(*(Path(argument).resolve() for argument in arguments))
