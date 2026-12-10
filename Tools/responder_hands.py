# Builds posed responder hands (right hand, forearm, navy cuff) from the CC0 MakeHuman casualty mesh.
# Usage: blender -b --python hands.py -- <casualty.fbx> <out folder> <preview folder>
import bpy, bmesh, sys, os, math
from mathutils import Vector, Matrix, Quaternion

src, out, preview = sys.argv[-3:]
os.makedirs(out, exist_ok=True); os.makedirs(preview, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body = bpy.data.objects['Human']
for o in list(bpy.data.objects):
    if o not in (rig, body): bpy.data.objects.remove(o)

S = '_r'
HAND = ['hand'] + [f'{f}_0{i}' for f in ('index', 'middle', 'ring', 'pinky', 'thumb') for i in (1, 2, 3)]
HAND = [b + S for b in HAND]
mw = body.matrix_world
bones = rig.data.bones
def head(name, posed=False):
    if posed:
        return rig.matrix_world @ rig.pose.bones[name].head
    return rig.matrix_world @ bones[name].head_local
wrist = head('hand' + S); elbow = head('lowerarm' + S)
forearm_dir = (wrist - elbow).normalized()

# Keep the hand and the distal 17 cm of the forearm.
gi = {g.name: g.index for g in body.vertex_groups}
keep = set()
for v in body.data.vertices:
    w = {body.vertex_groups[g.group].name: g.weight for g in v.groups}
    handw = sum(w.get(b, 0) for b in HAND)
    p = mw @ v.co
    along = (wrist - p).dot(forearm_dir)  # >0 means toward the elbow
    if handw > .02 or (w.get('lowerarm' + S, 0) > .02 and along < .17 and (handw + w.get('lowerarm' + S, 0)) > .5):
        keep.add(v.index)
bm = bmesh.new(); bm.from_mesh(body.data)
bm.verts.ensure_lookup_table()
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in keep], context='VERTS')
arm_mesh = bpy.data.meshes.new('ResponderArm'); bm.to_mesh(arm_mesh); bm.free()
arm = bpy.data.objects.new('ResponderArm', arm_mesh); bpy.context.collection.objects.link(arm)
arm.matrix_world = body.matrix_world
for g in body.vertex_groups: arm.vertex_groups.new(name=g.name)
# vertex groups survive bmesh round trip through deform layer
mod = arm.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
bpy.data.objects.remove(body)

# Navy uniform cuff: a slightly flared tube from 9 to 17 cm up the forearm, bound to the forearm bone.
def radius_at(dist):
    r = 0; c = wrist - forearm_dir * dist
    for v in arm.data.vertices:
        p = arm.matrix_world @ v.co
        d = p - c
        if abs(d.dot(forearm_dir)) < .012:
            r = max(r, (d - forearm_dir * d.dot(forearm_dir)).length)
    return r
side = forearm_dir.orthogonal().normalized(); other = forearm_dir.cross(side)
def make_cuff(name, dists):
    cuff = bmesh.new()
    rings = []
    for k, dist in enumerate(dists):
        rad = max(radius_at(min(dist, .16)), .03) + (.004 if k == 0 else .009) + min(max(0, dist - .16), .2) * .05
        c = wrist - forearm_dir * dist
        rings.append([cuff.verts.new(c + rad * (side * math.cos(j / 24 * 2 * math.pi) + other * math.sin(j / 24 * 2 * math.pi)))
                      for j in range(24)])
    for r0, r1 in zip(rings, rings[1:]):
        for j in range(24):
            cuff.faces.new((r0[j], r0[(j + 1) % 24], r1[(j + 1) % 24], r1[j]))
    # inner wall so the opening reads as fabric with thickness, not a see-through tube
    inner = []
    for ring in rings:
        c = sum((v.co for v in ring), Vector()) / len(ring)
        inner.append([cuff.verts.new(c + (v.co - c) * .90) for v in ring])
    for r0, r1 in zip(inner, inner[1:]):
        for j in range(24):
            cuff.faces.new((r1[j], r1[(j + 1) % 24], r0[(j + 1) % 24], r0[j]))
    cuff.faces.new(list(reversed(inner[-1])))
    for j in range(24):   # close the band between the outer and inner walls at the far end too
        cuff.faces.new((rings[-1][j], rings[-1][(j + 1) % 24], inner[-1][(j + 1) % 24], inner[-1][j]))
    for j in range(24):
        cuff.faces.new((rings[0][j], inner[0][j], inner[0][(j + 1) % 24], rings[0][(j + 1) % 24]))
    cuff.normal_update()
    mesh = bpy.data.meshes.new(name); cuff.to_mesh(mesh); cuff.free()
    for f in mesh.polygons: f.use_smooth = True
    obj = bpy.data.objects.new(name, mesh); bpy.context.collection.objects.link(obj)
    vg = obj.vertex_groups.new(name='lowerarm' + S); vg.add(list(range(len(mesh.vertices))), 1, 'REPLACE')
    mod = obj.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
    return obj
# Short sleeve for hands seen side-on; a full-length sleeve (forearm and straight upper arm) where the
# responder looks down their own arms, so the sleeve runs out of view instead of ending in mid-air.
short_cuff = make_cuff('Cuff', [.10, .11, .15, .22, .29])
long_cuff = make_cuff('Long cuff', [.10, .11, .15, .22, .30, .45, .60, .75])
LONG = {'Press', 'CprLower', 'CprUpper'}
skin = bpy.data.materials.new('Skin'); sleeve = bpy.data.materials.new('Sleeve')
arm.data.materials.clear(); arm.data.materials.append(skin)
short_cuff.data.materials.append(sleeve); long_cuff.data.materials.append(sleeve)

# Rest-pose hand frame (armature space).
def frame(posed):
    w = head('hand' + S, posed); m = head('middle_01' + S, posed)
    f = (m - w).normalized()
    a = (head('index_01' + S, posed) - head('pinky_01' + S, posed)).normalized()
    d = f.cross(a).normalized()
    a = (-f).cross(d).normalized()
    return w, m, f, a, d
_, _, F0, A0, D0 = frame(False)

def rotate_world(pb, axis_world, angle):
    """Rotate pose bone pb about a world axis (applied after the current pose)."""
    bpy.context.view_layer.update()
    M = rig.matrix_world @ pb.matrix
    local_axis = (M.to_3x3().inverted() @ axis_world).normalized()
    q = Quaternion(local_axis, math.radians(angle))
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = pb.rotation_quaternion @ q

def curl(finger, angles, spread=0):
    # Every joint flexes about the hand's own across-palm axis, so deep flexion never degenerates.
    _, _, f, a, d = frame(True)
    for i, ang in enumerate(angles):
        pb = rig.pose.bones[f'{finger}_0{i+1}{S}']
        if i == 0 and spread:
            rotate_world(pb, d, spread)
        rotate_world(pb, a, ang)

def aim(pb, target, weight=1.0):
    bpy.context.view_layer.update()
    M = rig.matrix_world @ pb.matrix
    y = (M.to_3x3() @ Vector((0, 1, 0))).normalized()
    want = (target - M.translation).normalized()
    q = y.rotation_difference(want)
    axis, ang = q.to_axis_angle()
    rotate_world(pb, axis, math.degrees(ang) * weight)

def thumb_to(goal, weights=(1, 1, 1)):
    """goal(f, a, d, posed_head) -> world point the thumb tip should reach."""
    for i, wgt in enumerate(weights):
        bpy.context.view_layer.update()
        _, _, f, a, d = frame(True)
        aim(rig.pose.bones[f'thumb_0{i+1}{S}'], goal(f, a, d), wgt)

def tip(name):
    bpy.context.view_layer.update()
    return rig.matrix_world @ rig.pose.bones[name].tail

def wrist(extend=0, deviate=0):
    pb = rig.pose.bones['hand' + S]
    _, _, f, a, d = frame(True)
    if extend: rotate_world(pb, a, extend)   # positive tips the back of the hand up toward the forearm
    if deviate: rotate_world(pb, d, deviate)

def reset():
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'; pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0)
    bpy.context.view_layer.update()

FINGERS = ['index', 'middle', 'ring', 'pinky']
POSES = {}
def pose(name):
    def reg(fn): POSES[name] = fn; return fn
    return reg

@pose('Flat')          # direct pressure, back blows, steadying
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (-12, -10, -6), spread=(k - 1.5) * -1.5)
    thumb_to(lambda f, a, d: head('hand'+S, True) + f * .13 + a * .075, (.6, .5, .5)); wrist(0)

@pose('Press')         # flat hand on a dressing, wrist extended so the forearm rises toward the responder
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (-12, -10, -6), spread=(k - 1.5) * -1.5)
    thumb_to(lambda f, a, d: head('hand'+S, True) + f * .13 + a * .075, (.6, .5, .5)); wrist(-38)

@pose('Relaxed')       # first-person idle with gloves on
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (14 + k * 3, 22 + k * 3, 14))
    thumb_to(lambda f, a, d: tip('index_02'+S) - d * .02 + a * .01, (.5, .5, .5)); wrist(-8)

@pose('CprLower')      # heel of the hand on the sternum, fingers lifted
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (-26, -8, -4), spread=(k - 1.5) * -2)
    thumb_to(lambda f, a, d: head('hand'+S, True) + f * .12 + a * .07, (.6, .4, .4)); wrist(-86)

@pose('CprUpper')      # on top, fingers interlaced down between the lower hand's fingers
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (58, 48, 22), spread=(k - 1.5) * -3)
    thumb_to(lambda f, a, d: head('hand'+S, True) + f * .08 - d * .05 + a * .03, (.8, .7, .7)); wrist(-78)

@pose('Pinch')         # holding an electrode pad by its edge
def _():
    curl('index', (36, 38, 20)); curl('middle', (46, 50, 30))
    curl('ring', (60, 64, 40)); curl('pinky', (66, 66, 42))
    thumb_to(lambda f, a, d: tip('index_03'+S) - d * .004, (.9, 1, 1)); wrist(-12)

@pose('PenGrip')       # fist around an auto-injector, thumb wrapped
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (64 + k * 3, 78, 58))
    thumb_to(lambda f, a, d: head('index_03'+S, True) - d * .012 - a * .01, (.9, 1, 1)); wrist(4)

@pose('Fist')          # abdominal thrusts
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (86, 96, 70))
    thumb_to(lambda f, a, d: head('middle_03'+S, True) - d * .012, (.9, 1, 1)); wrist(0)

@pose('Handle')        # holding a jug handle
def _():
    for k, fi in enumerate(FINGERS): curl(fi, (56 + k * 2, 62, 40))
    thumb_to(lambda f, a, d: head('index_03'+S, True) - d * .02, (.8, .9, .9)); wrist(-10)

# Camera and light for previews.
scene = bpy.context.scene
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'; scene.display.shading.color_type = 'MATERIAL'
skin.diffuse_color = (.78, .58, .45, 1); sleeve.diffuse_color = (.06, .09, .17, 1)
scene.render.resolution_x = scene.render.resolution_y = 300
cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); scene.collection.objects.link(cam); scene.camera = cam
cam.data.lens = 50

report = []
for name, fn in POSES.items():
    reset(); fn(); bpy.context.view_layer.update()
    deps = bpy.context.evaluated_depsgraph_get()
    w, m, f, a, d = frame(True)
    origin = w + (m - w) * .55
    # canonical frame: fingers -Y, back of hand +Z, thumb side +X (FBX import turns this into Unity +Z, +Y, -X).
    R = Matrix((a, -f, d)).to_4x4()  # rows map world -> canonical
    T = R @ Matrix.Translation(-origin)
    parts = []
    for o, mat in ((arm, skin), (long_cuff if name in LONG else short_cuff, sleeve)):
        me = bpy.data.meshes.new_from_object(o.evaluated_get(deps))
        me.transform(T @ o.matrix_world)
        parts.append(me)
    bm = bmesh.new()
    for me in parts: bm.from_mesh(me)
    final = bpy.data.meshes.new('Hand' + name); bm.to_mesh(final); bm.free()
    final.materials.append(skin); final.materials.append(sleeve)
    # second part's faces carry material index 0 from its own mesh; mark the cuff by vertex count
    n_arm = len(parts[0].polygons)
    for p in final.polygons: p.material_index = 0 if p.index < n_arm else 1
    for p in final.polygons: p.use_smooth = True
    ob = bpy.data.objects.new('Hand' + name, final); scene.collection.objects.link(ob)
    # contact metrics in canonical frame
    zs = [v.co.z for v in final.vertices]
    loop = [rig.matrix_world @ rig.pose.bones[f'{fi}_0{k}{S}'].head for fi in ('index','middle','ring') for k in (1,2,3)]
    loop += [rig.matrix_world @ rig.pose.bones[f'{fi}_03{S}'].tail for fi in ('index','middle','ring')]
    gc = T @ (sum(loop, Vector()) / len(loop))
    palm = [v.co.z for v in final.vertices if abs(v.co.x) < .025 and abs(v.co.y) < .025]
    heel = [v.co.z for v in final.vertices if abs(v.co.x) < .025 and .02 < v.co.y < .05]
    pt = T @ ((tip('index_03'+S) + tip('thumb_03'+S)) / 2)
    report.append(f'UNITY {name}: pinch ({-pt.x:.4f}, {pt.z:.4f}, {-pt.y:.4f})')
    report.append(f'UNITY {name}: grip ({-gc.x:.4f}, {gc.z:.4f}, {-gc.y:.4f}) palmY {min(palm) if palm else 0:.4f} heelY {min(heel) if heel else 0:.4f}')
    report.append(f'{name}: verts {len(final.vertices)} minZ {min(zs):.3f} maxZ {max(zs):.3f}')
    for o in scene.objects: o.hide_render = o not in (ob, cam)
    for o in scene.objects: o.select_set(o == ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, f'Hand{name}.fbx'), use_selection=True, object_types={'MESH'},
                             mesh_smooth_type='FACE', add_leaf_bones=False, bake_space_transform=True, use_mesh_modifiers=False)
    for view, (loc, tgt) in {'side': ((.42, .02, .03), (0, .02, 0)), 'top': ((.05, .16, .40), (0, .0, 0)), 'below': ((.2, -.25, -.22), (0, 0, 0))}.items():
        cam.location = Vector(loc); cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(preview, f'{name}-{view}.png')
        bpy.ops.render.render(write_still=True)
    ob.hide_render = True
print('\n'.join(report))
