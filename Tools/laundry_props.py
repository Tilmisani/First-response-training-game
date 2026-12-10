"""Builds the clear water jug and the casualty's backpack as game-ready FBX files.

Run: blender -b --python laundry_props.py -- <output folder>
Both are authored for the game (CC0 with the rest of the project). Unity frame after export:
+Y up, +Z forward. The jug's spout faces +Z and its handle -Z, with the handle grip at (0, .10, -.072)
to match ResponderHands.JugHand. The backpack's front pocket faces -Z and its base sits at y = 0.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

out = sys.argv[sys.argv.index('--') + 1]
os.makedirs(out, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name, colour):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*colour, 1)
    return m


def obj(name, bm, mats):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for m in mats:
        mesh.materials.append(m)
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    for p in mesh.polygons:
        p.use_smooth = True
    return o


def lathe(bm, profile, segments=40, mat=0, cap_top=False, squash=None):
    """Revolves (radius, height) pairs about the vertical axis (Blender Z). Returns ring vertex lists."""
    rings = []
    for r, h in profile:
        ring = []
        for i in range(segments):
            a = 2 * math.pi * i / segments
            x, y = math.cos(a) * r, math.sin(a) * r
            if squash:
                x, y = squash(x, y, h)
            ring.append(bm.verts.new((x, y, h)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(segments):
            f = bm.faces.new((a[i], a[(i + 1) % segments], b[(i + 1) % segments], b[i]))
            f.material_index = mat
    bottom = bm.faces.new(list(reversed(rings[0])))
    bottom.material_index = mat
    if cap_top:
        top = bm.faces.new(rings[-1])
        top.material_index = mat
    return rings


def export(name, objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True,
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)
    print('exported', name, sum(len(o.data.polygons) for o in objects), 'faces')


# Blender frame used below: Z up, -Y is the Unity +Z (forward) direction after export.
def jug():
    reset()
    plastic = material('Plastic', (.86, .92, .95))
    water = material('Water', (.62, .80, .92))
    bm = bmesh.new()

    def spout(x, y, h):
        # Pull the rim forward into a pouring lip on the -Y side (Unity +Z).
        if h > .150:
            t = (h - .150) / .025
            lip = max(0.0, -y / .05) ** 3 * .018 * t
            y -= lip
        return x, y

    outer = [(.040, 0), (.050, .004), (.054, .02), (.055, .09), (.053, .13), (.048, .150), (.050, .165), (.052, .175)]
    lathe(bm, outer, squash=spout)
    # Inner wall (thin plastic) so the rim reads as a lip, not a solid cylinder.
    inner = [(.049, .172), (.047, .160), (.050, .13), (.051, .02)]
    rings = lathe(bm, inner, squash=spout)
    # Loop handle on the +Y side (Unity -Z), centred on the grip height.
    segs, tube = 18, .008
    path = []
    for i in range(segs + 1):
        a = math.pi * i / segs
        path.append(Vector((0, .055 + .032 * math.sin(a), .05 + .10 * (1 - math.cos(a)) / 2 + .0)))
    handle_rings = []
    for i, p in enumerate(path):
        nxt = path[min(i + 1, segs)] - path[max(i - 1, 0)]
        nxt.normalize()
        side = Vector((1, 0, 0))
        up = nxt.cross(side).normalized()
        ring = [bm.verts.new(p + (side * math.cos(t) + up * math.sin(t)) * tube * (1.6 if k % 2 else 1))
                for k, t in enumerate(2 * math.pi * j / 10 for j in range(10))]
        handle_rings.append(ring)
    for a, b in zip(handle_rings, handle_rings[1:]):
        for j in range(10):
            bm.faces.new((a[j], a[(j + 1) % 10], b[(j + 1) % 10], b[j]))
    body = obj('Jug', bm, [plastic])
    # Water volume: a closed lathe inside the body, half full.
    bm = bmesh.new()
    lathe(bm, [(.040, .006), (.049, .012), (.050, .06), (.049, .095)], cap_top=True)
    contents = obj('Jug water', bm, [water])
    export('WaterJug', [body, contents])


def backpack():
    reset()
    fabric = material('Fabric', (.16, .25, .30))
    webbing = material('Webbing', (.08, .09, .10))
    zip_mat = material('Zip', (.55, .56, .58))

    def rounded_box(name, size, centre, bevel, mat_index, segments=3):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
        bmesh.ops.translate(bm, vec=Vector(centre), verts=bm.verts)
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=segments, affect='EDGES', profile=.5)
        for f in bm.faces:
            f.material_index = mat_index
        return bm

    # Main compartment: rounded, slightly fuller at the bottom; front is -Y in Blender (Unity -Z after export
    # is +Y in Blender, so the front pocket sits on +Y here).
    bm = rounded_box('Body', (.32, .17, .38), (0, 0, .19), .05, 0, 4)
    for v in bm.verts:
        bulge = 1 + .10 * math.sin(math.pi * min(max(v.co.z / .38, 0), 1))
        v.co.x *= bulge
        if v.co.z > .30:   # domed top
            v.co.y *= 1 - (v.co.z - .30) * 2.2
    body = obj('Backpack body', bm, [fabric, webbing, zip_mat])
    bm = rounded_box('Pocket', (.26, .05, .19), (0, .095, .11), .022, 0, 3)
    pocket = obj('Backpack front pocket', bm, [fabric, webbing, zip_mat])
    # Zip runs: an arc over the main compartment and a straight run across the pocket.
    bm = bmesh.new()
    for i in range(24):
        a = math.pi * i / 23
        x, z = -.15 * math.cos(a), .21 + .15 * math.sin(a)
        bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation((x, .089, z)) @ Matrix.Diagonal((.012, .004, .012, 1)))
    bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation((0, .121, .19)) @ Matrix.Diagonal((.22, .004, .008, 1)))
    bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation((.09, .124, .19)) @ Matrix.Diagonal((.012, .004, .03, 1)))
    for f in bm.faces:
        f.material_index = 2
    zips = obj('Backpack zips', bm, [fabric, webbing, zip_mat])
    # Webbing: top grab handle and two padded shoulder straps on the back (-Y).
    bm = bmesh.new()

    def strap(points, width, thick):
        rings = []
        for i, p in enumerate(points):
            d = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
            side = Vector((1, 0, 0))
            n = d.cross(side).normalized()
            rings.append([bm.verts.new(p + side * sx * width / 2 + n * sy * thick / 2)
                          for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        for a, b in zip(rings, rings[1:]):
            for j in range(4):
                f = bm.faces.new((a[j], a[(j + 1) % 4], b[(j + 1) % 4], b[j]))
                f.material_index = 1

    strap([Vector((-.05 + .1 * t, -.01, .375 + .04 * math.sin(math.pi * t))) for t in [i / 12 for i in range(13)]], .022, .008)
    for s in (-1, 1):
        pts = []
        for i in range(16):
            t = i / 15
            pts.append(Vector((s * (.07 + .03 * t), -.095 - .035 * math.sin(math.pi * t), .35 - .30 * t)))
        strap(pts, .05, .014)
    for f in bm.faces:
        f.material_index = 1
    straps = obj('Backpack straps', bm, [fabric, webbing, zip_mat])
    export('Backpack', [body, pocket, zips, straps])


jug()
backpack()
