"""Gathers the clips in Art/Moves into the one file the game reads.

    blender -b --factory-startup --python Art/moves.py

Every .glb in Art/Moves becomes a take with the file's name, all on one skeleton that stands in a T-pose. Unity reads that skeleton as a
Humanoid, so each of the game's characters can play every clip whatever his proportions are. See docs/ANIMATION.md.
"""
import bpy, os, sys

here = os.path.dirname(os.path.abspath(__file__))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
source = args[0] if args else os.path.join(here, 'Moves')
target = args[1] if len(args) > 1 else os.path.join(here, '..', 'Assets', 'RealmRun', 'Resources', 'Moves', 'Moves.fbx')
extras = ('index_', 'middle_', 'pinky_', 'ring_', 'thumb_', 'leaf', 'head_leaf')  # our models have fists, and the clips' fingers would only cost room

skip = ('two-handed-horizontal-swing',)  # its fists sit up to 108 degrees askew on one shaft, with a forearm turned 160. Those who cut with both hands have the recorded cuts (capture.py)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24  # what the clips were made at; anything else would resample them
rig = None
clips = []
for name in sorted(f[:-4] for f in os.listdir(source) if f.endswith('.glb') and f[:-4] not in skip):
    before = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=os.path.join(source, name + '.glb'))
    new = [o for o in bpy.data.objects if o not in before[0]]
    action = next(a for a in bpy.data.actions if a not in before[1])
    arm = next(o for o in new if o.type == 'ARMATURE')
    action.name = name
    action.use_fake_user = True
    if arm.animation_data:
        arm.animation_data.action = None
        for t in list(arm.animation_data.nla_tracks):
            arm.animation_data.nla_tracks.remove(t)
    clips.append((name, action))
    for o in new:
        if o is arm and rig is None:
            rig = arm
        else:
            bpy.data.objects.remove(o)

bpy.context.view_layer.objects.active = rig
rig.select_set(True)
rig.name = 'Rig'
bpy.ops.object.mode_set(mode='EDIT')
for b in list(rig.data.edit_bones):
    if any(e in b.name for e in extras):
        rig.data.edit_bones.remove(b)
bpy.ops.object.mode_set(mode='OBJECT')
for b in rig.pose.bones:
    b.rotation_mode = 'QUATERNION'

# Unity measures every clip against how the skeleton stands on the first frame of the first take. That has to be the T-pose: measured against a
# moment out of a move, everybody's feet point down and float. So the first take is nothing but that pose. ArtImport leaves it out of the game
rig.animation_data.action = still = bpy.data.actions.new('0 T-pose')
for b in rig.pose.bones:
    b.matrix_basis.identity()
    for frame in (0, 1):
        for path in ('location', 'rotation_quaternion', 'scale'):
            b.keyframe_insert(path, frame=frame)
rig.animation_data.action = None
for name, action in [(still.name, still)] + clips:
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    strip = track.strips.new(name, 0, action)
    strip.action_slot = action.slots[0]
    strip.name = name
    strip.extrapolation = 'NOTHING'
scene.frame_set(-100)
for b in rig.pose.bones:
    b.matrix_basis.identity()

os.makedirs(os.path.dirname(target), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=target, object_types={'ARMATURE'}, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True,
                         bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0)
print('MOVES', len(clips), os.path.getsize(target) // 1024, 'KB')
