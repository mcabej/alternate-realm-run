"""Packs the models in a .blend into the one file the game reads.

    blender -b --factory-startup --python Art/model.py -- Forest

Art/Forest.blend becomes Models/Parts/Forest.fbx. A creature has a skeleton, so Art/Wolf.blend becomes Models/Wolf.fbx. It brings its clips: every .glb in Art/Wolf is a take in Wolf.fbx,
with the file's name.
"""
import bpy, os, sys

here = os.path.dirname(os.path.abspath(__file__))
name = sys.argv[sys.argv.index('--') + 1]

bpy.ops.wm.open_mainfile(filepath=os.path.join(here, name + '.blend'))
scene = bpy.context.scene
scene.render.fps = 24  # what the clips were made at; anything else would resample them
body = set(bpy.data.objects)
models = os.path.join(here, '..', 'Assets', 'RealmRun', 'Resources', 'Models')
target = os.path.join(models, '' if any(o.type == 'ARMATURE' for o in body) else 'Parts', name + '.fbx')
folder = os.path.join(here, name)
clips = sorted(f[:-4] for f in os.listdir(folder) if f.endswith('.glb')) if os.path.isdir(folder) else []
if clips:
    rig = next(o for o in body if o.type == 'ARMATURE')
    for b in rig.pose.bones:
        b.rotation_mode = 'QUATERNION'
    rig.animation_data_create()
for clip in clips:
    before = set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=os.path.join(folder, clip + '.glb'))
    action = next(a for a in bpy.data.actions if a not in before)
    for o in set(bpy.data.objects) - body:
        bpy.data.objects.remove(o)
    track = rig.animation_data.nla_tracks.new()
    track.name = clip
    strip = track.strips.new(clip, 0, action)
    strip.action_slot = action.slots[0]
    strip.name = clip
    strip.extrapolation = 'NOTHING'
if clips:
    scene.frame_set(-100)
    for b in rig.pose.bones:
        b.matrix_basis.identity()

# side by side, or Unity takes the only object at the top for the model itself, and where the game puts it is lost
for o in (o for o in body if o.parent):
    at = o.matrix_world.copy()
    o.parent = None
    o.matrix_world = at

bpy.ops.export_scene.fbx(filepath=target, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=bool(clips), bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True,
                         bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0)
print('MODEL', name, len(clips), 'clips', os.path.getsize(target) // 1024, 'KB')
