"""Models the objects that cause or treat the injuries, as game-ready FBX files (CC0, made for this project).

Run: blender -b --python injury_props.py -- <output folder> [preview folder]

Every part is written in Unity coordinates (metres, +Y up, the front of each object facing -Z) and mapped
to Blender with MAP, which the FBX export (forward -Z, up Y) and Unity's importer undo exactly. Each
object is named for what it is; GameBuilder finds the indicator lamps by name, and maps every material
slot to one of its own materials.

  RangeCooker      1.30 x 1.14 x 0.90 gas range: six burners on cast-iron grates, knobs and a hot-hob lamp,
                   two oven doors with windows and bar handles. Origin on the floor at its centre.
  FryingPan        28 cm pan with hot oil, handle towards +X. Origin under the centre of its base.
  GauzePack        Two sterile gauze swab pouches and a conforming gauze roll. Origin on the table.
  ToothpasteTube   75 ml tube lying flat: round shoulder and flip cap at -Z, crimped seal at +Z.
  TableSaw         Cabinet table saw: 254 mm blade, riving knife, clear guard, rip fence on rails,
                   mitre gauge, handwheels, and a switch box with a red emergency stop and a running lamp.
  FrontLoader      600 x 850 x 600 front-loading washing machine.
  ExtensionBlock   Three-gang Type G (BS 1363) extension socket with switches; the lead enters at +Z.
  DamagedLead      12 cm of three-core flex along +Z with the sheath split, cores pulled apart and the
                   brown (live) core bared to scorched copper strands.
  SnackPacket      Opened flow-wrapped biscuit packet with crimped seals; the +X end is torn open.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index('--') + 1:]
out = args[0]
preview = args[1] if len(args) > 1 else None
os.makedirs(out, exist_ok=True)

MAP = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))   # Unity (x, y, z) -> Blender (-x, -z, y)
TAU = 2 * math.pi


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


class Part:
    """One mesh object being built in Unity coordinates, with named material slots."""

    def __init__(self, name, slots):
        self.name, self.slots, self.bm = name, list(slots), bmesh.new()
        self.uv = self.bm.loops.layers.uv.verify()

    def slot(self, name):
        return self.slots.index(name)

    def tag(self, faces, slot):
        for f in faces:
            f.material_index = self.slot(slot)
        return faces

    def new_faces(self, before):
        return [f for f in self.bm.faces if f.index == -1 or f not in before]

    def _add(self, build, slot):
        before = set(self.bm.faces)
        build()
        faces = [f for f in self.bm.faces if f not in before]
        return self.tag(faces, slot)

    def box(self, lo, hi, slot, bevel=0.0, segments=2):
        lo, hi = Vector(lo), Vector(hi)

        def build():
            r = bmesh.ops.create_cube(self.bm, size=1)
            verts = r['verts']
            bmesh.ops.scale(self.bm, vec=hi - lo, verts=verts)
            bmesh.ops.translate(self.bm, vec=(lo + hi) / 2, verts=verts)
            if bevel > 0:
                edges = list({e for v in verts for e in v.link_edges})
                bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, segments=segments, profile=.5, affect='EDGES', clamp_overlap=True)
        return self._add(build, slot)

    def cylinder(self, centre, axis, radius, length, slot, segments=32, radius2=None):
        """Axis is 'x', 'y' or 'z'; centre is the middle of the cylinder."""
        rot = {'x': Matrix.Rotation(math.pi / 2, 4, 'Y'), 'y': Matrix.Rotation(-math.pi / 2, 4, 'X'), 'z': Matrix.Identity(4)}[axis]

        def build():
            bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=segments, radius1=radius,
                                  radius2=radius if radius2 is None else radius2, depth=length,
                                  matrix=Matrix.Translation(centre) @ rot)
        return self._add(build, slot)

    def sphere(self, centre, radius, slot, scale=(1, 1, 1), segments=20):
        def build():
            r = bmesh.ops.create_uvsphere(self.bm, u_segments=segments, v_segments=segments // 2, radius=radius)
            bmesh.ops.scale(self.bm, vec=scale, verts=r['verts'])
            bmesh.ops.translate(self.bm, vec=centre, verts=r['verts'])
        return self._add(build, slot)

    def loft(self, sections, slot, close_start=True, close_end=True, uv=None):
        """Joins rings of points (each a list of the same length) into a closed tube."""
        rings = [[self.bm.verts.new(p) for p in ring] for ring in sections]
        n = len(rings[0])
        faces = []
        for i, (a, b) in enumerate(zip(rings, rings[1:])):
            for j in range(n):
                f = self.bm.faces.new((a[j], a[(j + 1) % n], b[(j + 1) % n], b[j]))
                faces.append(f)
                if uv:
                    for loop, (ii, jj) in zip(f.loops, ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))):
                        loop[self.uv].uv = uv(ii, jj)
        if close_start:
            faces.append(self.bm.faces.new(list(reversed(rings[0]))))
        if close_end:
            faces.append(self.bm.faces.new(rings[-1]))
        return self.tag(faces, slot)

    def lathe(self, profile, slot, axis_centre=(0, 0, 0), axis='y', segments=40, close=True):
        """Revolves (radius, height) pairs about an axis through axis_centre."""
        c = Vector(axis_centre)
        rings = []
        for r, h in profile:
            ring = []
            for i in range(segments):
                a = TAU * i / segments
                if axis == 'y':
                    ring.append(c + Vector((math.cos(a) * r, h, math.sin(a) * r)))
                elif axis == 'z':
                    ring.append(c + Vector((math.cos(a) * r, math.sin(a) * r, h)))
                else:
                    ring.append(c + Vector((h, math.cos(a) * r, math.sin(a) * r)))
            rings.append(ring)
        return self.loft(rings, slot, close, close)

    def tube(self, path, radius, slot, sides=12):
        """A round tube along a polyline of points."""
        rings = []
        for i, p in enumerate(path):
            p = Vector(p)
            t = (Vector(path[min(i + 1, len(path) - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
            a = t.cross(Vector((0, 1, 0)) if abs(t.y) < .9 else Vector((1, 0, 0))).normalized()
            b = t.cross(a)
            r = radius(i / (len(path) - 1)) if callable(radius) else radius
            rings.append([p + (a * math.cos(TAU * j / sides) + b * math.sin(TAU * j / sides)) * r for j in range(sides)])
        return self.loft(rings, slot)

    def finish(self, smooth_angle=35, recalc=True):
        """recalc=False keeps the authored winding (for open surfaces), flipped for MAP's mirror."""
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bmesh.ops.transform(bm, matrix=MAP, verts=bm.verts)
        if recalc:
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        else:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        limit = math.radians(smooth_angle)
        for f in bm.faces:
            f.smooth = True
        for e in bm.edges:
            if len(e.link_faces) != 2 or e.calc_face_angle(0) > limit:
                e.smooth = False
        mesh = bpy.data.meshes.new(self.name)
        bm.to_mesh(mesh)
        bm.free()
        for s in self.slots:
            mat = bpy.data.materials.get(s) or bpy.data.materials.new(s)
            mesh.materials.append(mat)
        o = bpy.data.objects.new(self.name, mesh)
        bpy.context.collection.objects.link(o)
        return o


def export(name, objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + '.fbx'), use_selection=True,
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)
    faces = sum(len(o.data.polygons) for o in objects)
    print('exported', name, faces, 'faces')
    if preview:
        render_preview(name, objects)


COLOURS = {
    'Steel': (.62, .63, .64), 'CastIron': (.06, .06, .065), 'Burner': (.10, .10, .11), 'Knob': (.12, .12, .13),
    'KnobMark': (.9, .9, .9), 'OvenGlass': (.03, .03, .035), 'Chrome': (.8, .8, .82), 'Indicator': (.9, .1, .05),
    'Display': (.02, .02, .03), 'Plinth': (.05, .05, .05), 'PanSteel': (.18, .18, .19), 'PanCoating': (.05, .05, .055),
    'PanHandle': (.04, .04, .04), 'HotOil': (.75, .55, .12), 'Pouch': (.95, .95, .93), 'PouchLabel': (.85, .95, .9),
    'Gauze': (.97, .96, .93), 'TubeBody': (.95, .96, .96), 'TubeCap': (.98, .98, .98), 'Cabinet': (.22, .24, .27),
    'Table': (.55, .56, .57), 'Blade': (.75, .76, .78), 'Carbide': (.25, .25, .27), 'Guard': (.8, .9, 1.0),
    'Throat': (.85, .62, .10), 'Fence': (.70, .72, .74), 'FenceFace': (.15, .15, .16), 'StopYellow': (.95, .78, .05),
    'StopRed': (.80, .05, .05), 'StartGreen': (.10, .60, .20), 'Lamp': (1.0, .55, .15), 'Slot': (.02, .02, .02),
    'Enamel': (.92, .93, .93), 'Trim': (.56, .58, .60), 'Rim': (.10, .11, .12), 'DoorGlass': (.55, .66, .74),
    'Drum': (.70, .71, .72), 'Gasket': (.30, .31, .32), 'Plastic': (.94, .94, .92), 'Rocker': (.92, .92, .90),
    'Sheath': (.88, .88, .86), 'Brown': (.40, .22, .10), 'Blue': (.10, .25, .65), 'Green': (.10, .55, .20),
    'Yellow': (.90, .80, .10), 'Copper': (.78, .45, .25), 'Scorch': (.06, .05, .04), 'Wrapper': (.78, .16, .12),
    'WrapperInside': (.80, .80, .82),
}


def render_preview(name, objects):
    """A quick workbench render, three-quarter view from the front, for checking the shape."""
    for m in bpy.data.materials:
        if m.name in COLOURS:
            m.diffuse_color = (*COLOURS[m.name], 1)
    scene = bpy.context.scene
    lo = Vector((1e9,) * 3)
    hi = Vector((-1e9,) * 3)
    for o in objects:
        for v in o.data.vertices:
            lo = Vector(map(min, lo, v.co))
            hi = Vector(map(max, hi, v.co))
    centre, size = (lo + hi) / 2, (hi - lo).length
    cam_data = bpy.data.cameras.new('Preview camera')
    cam_data.lens = 50
    cam = bpy.data.objects.new('Preview camera', cam_data)
    scene.collection.objects.link(cam)
    # Unity front is -Z = Blender +Y; look from front-right-above.
    eye = centre + Vector((-.55, 1.0, .55)).normalized() * size * 1.6
    cam.location = eye
    cam.rotation_euler = (centre - eye).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.color_type = 'MATERIAL'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.show_cavity = True
    scene.render.resolution_x, scene.render.resolution_y = 900, 700
    scene.render.filepath = os.path.join(preview, name + '.png')
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


# ------------------------------------------------------------------ kitchen
BURNERS = [(x, z) for z in (-.17, .20) for x in (-.40, 0, .40)]
COOKTOP = 1.14
GRATE_TOP = 1.162


def range_cooker():
    reset()
    S = ['Steel', 'CastIron', 'Burner', 'Knob', 'KnobMark', 'OvenGlass', 'Chrome', 'Display', 'Plinth']
    body = Part('Range body', S)
    body.box((-.65, .055, -.42), (.65, 1.10, .45), 'Steel', .004)
    body.box((-.63, 0, -.38), (.63, .055, .43), 'Plinth')
    body.box((-.655, 1.10, -.455), (.655, COOKTOP, .455), 'Steel', .006)             # hob top with rounded edges
    body.box((-.655, COOKTOP, .43), (.655, 1.24, .455), 'Steel', .004)              # low backguard
    # Control fascia across the front, under the hob.
    body.box((-.65, .955, -.452), (.65, 1.10, -.42), 'Steel', .003)
    # Storage drawer at the bottom.
    body.box((-.62, .065, -.452), (.62, .145, -.42), 'Steel', .003)
    body.box((-.20, .095, -.462), (.20, .112, -.452), 'Chrome', .002)
    # Two oven doors: windowed, with a bar handle on stand-offs.
    for x0, x1 in ((-.62, .17), (.21, .62)):
        body.box((x0, .16, -.47), (x1, .94, -.42), 'Steel', .004)
        body.box((x0 + .06, .30, -.4715), (x1 - .06, .80, -.468), 'OvenGlass', .002)
        y = .885
        body.cylinder(((x0 + x1) / 2, y, -.505), 'x', .011, (x1 - x0) - .10, 'Chrome', 20)
        for x in (x0 + .07, x1 - .07):
            body.cylinder((x, y, -.487), 'z', .008, .036, 'Chrome', 14)
    # Clock display and burner knobs on the fascia.
    body.box((.27, 1.005, -.456), (.40, 1.050, -.452), 'Display', .001)
    for i in range(6):
        x = -.56 + i * .145
        body.cylinder((x, 1.027, -.458), 'z', .028, .010, 'Chrome', 28)            # escutcheon ring
        body.cylinder((x, 1.027, -.476), 'z', .024, .028, 'Knob', 28, .021)
        body.box((x - .0025, 1.031, -.4915), (x + .0025, 1.050, -.4895), 'KnobMark')
        body.box((x - .006, 1.008, -.4925), (x + .006, 1.046, -.488), 'Knob', .002)  # grip ridge
    # Burners: spreader ring, cap and the jet beneath, on a recessed enamel well.
    for x, z in BURNERS:
        big = x == 0 and z < 0
        r = .052 if big else .042
        body.cylinder((x, COOKTOP + .001, z), 'y', r + .028, .002, 'Burner', 40)
        body.cylinder((x, COOKTOP + .008, z), 'y', r, .014, 'Burner', 32)
        body.cylinder((x, COOKTOP + .0175, z), 'y', r * .72, .006, 'CastIron', 32)
    # Cast-iron grates in three sections, each over two burners: a frame and fingers to each burner.
    bar = .0065
    for gx in (-.40, 0, .40):
        x0, x1, z0, z1 = gx - .19, gx + .19, -.40, .41
        top = GRATE_TOP
        for (a, b) in (((x0, z0), (x1, z0)), ((x0, z1), (x1, z1)), ((x0, z0), (x0, z1)), ((x1, z0), (x1, z1))):
            lo = (min(a[0], b[0]) - bar, top - .012, min(a[1], b[1]) - bar)
            hi = (max(a[0], b[0]) + bar, top, max(a[1], b[1]) + bar)
            body.box(lo, hi, 'CastIron', .002)
        for zb in (-.17, .20):
            for dx, dz in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                inner = .05
                if dx:
                    end = gx + dx * .19
                    lo, hi = sorted((gx + dx * inner, end))
                    body.box((lo, top - .012, zb - bar), (hi, top, zb + bar), 'CastIron', .002)
                else:
                    end = zb + dz * .185
                    lo, hi = sorted((zb + dz * inner, end))
                    body.box((gx - bar, top - .012, lo), (gx + bar, top, hi), 'CastIron', .002)
        for x in (x0, x1):
            for z in (z0, z1):
                body.box((x - bar, COOKTOP, z - bar), (x + bar, top - .01, z + bar), 'CastIron')
    lamp = Part('Hot burner indicator', ['Indicator'])
    lamp.sphere((.50, 1.027, -.455), .0085, 'Indicator', (1, 1, .6), 16)
    bezel = Part('Indicator bezel', ['Chrome'])
    bezel.cylinder((.50, 1.027, -.4535), 'z', .0125, .004, 'Chrome', 24)
    export('RangeCooker', [body.finish(), lamp.finish(), bezel.finish()])


def frying_pan():
    reset()
    pan = Part('Frying pan', ['PanSteel', 'PanCoating'])
    # Outer shell and inner non-stick surface as one solid with a 4 mm wall.
    outer = [(.0, .0), (.098, .0), (.108, .004), (.118, .018), (.128, .036), (.140, .052)]
    inner = [(.136, .052), (.124, .037), (.114, .020), (.104, .009), (.094, .006), (.0, .006)]
    rings = []
    for r, h in outer + inner:
        rings.append([Vector((math.cos(TAU * i / 48) * r, h, math.sin(TAU * i / 48) * r)) for i in range(48)])
    pan.loft(rings, 'PanSteel', False, False)
    # Mark the inner surface with the coating (rings after the rim).
    for f in pan.bm.faces:
        c = f.calc_center_median()
        if (c.x * c.x + c.z * c.z) ** .5 < .135 and c.y > .0055:
            f.material_index = pan.slot('PanCoating')
    handle = Part('Pan handle', ['PanHandle', 'PanSteel'])
    # Riveted steel bracket on the rim, then a tapered bakelite handle rising gently towards +X.
    handle.box((.128, .028, -.012), (.162, .046, .012), 'PanSteel', .003)
    for z in (-.006, .006):
        handle.sphere((.136, .037, z * 1.0 - .0), .004, 'PanSteel', (1, 1, 1), 10)
    path = [(.155 + t * .19, .040 + t * .045, 0) for t in [i / 10 for i in range(11)]]
    handle.tube(path, lambda t: .0125 - .003 * t + .002 * math.sin(t * math.pi), 'PanHandle', 16)
    handle.cylinder((.352, .085, 0), 'y', .006, .028, 'PanSteel', 12)              # hanging hole ring
    oil = Part('Hot oil', ['HotOil'])
    oil.lathe([(.0, .0068), (.100, .0068), (.112, .0125), (.0, .0125)], 'HotOil', segments=48, close=False)
    # A few small bubbles in the shimmering oil.
    for i in range(9):
        a, r = i * 2.4, .02 + (i % 4) * .022
        oil.sphere((math.cos(a) * r, .0128, math.sin(a) * r), .0028 + (i % 3) * .0008, 'HotOil', (1, .5, 1), 10)
    export('FryingPan', [pan.finish(), handle.finish(), oil.finish()])


def gauze_pack():
    reset()
    S = ['Pouch', 'PouchLabel', 'Gauze']
    pouch = Part('Gauze swab pouches', S)
    for k, (cx, cz, yaw) in enumerate(((-.065, -.01, .0), (-.050, .02, .22))):
        y0 = k * .0095
        rot = Matrix.Rotation(yaw, 3, 'Y')

        def P(x, y, z):
            v = rot @ Vector((x, y, z))
            return Vector((cx + v.x, y0 + v.y, cz + v.z))
        # Peel pouch: a thin square pillow with a sealed flange all round.
        # A square pillow: squash a superellipse.
        def square(s, y):
            pts = []
            for j in range(32):
                a = TAU * j / 32
                c, si = math.cos(a), math.sin(a)
                k_ = (abs(c) ** 6 + abs(si) ** 6) ** (-1 / 6)
                pts.append(P(c * k_ * s, y, si * k_ * s))
            return pts
        sections = [square(.062, .0002), square(.062, .0012), square(.054, .0022), square(.050, .0060),
                    square(.040, .0082), square(.0, .0086)]
        pouch.loft(sections, 'Pouch', True, False)
        # Printed label on top, as a separate, slightly raised square with its own UVs.
        lbl = []
        for (u, v) in ((0, 0), (1, 0), (1, 1), (0, 1)):
            lbl.append(pouch.bm.verts.new(P((u - .5) * .074, .0089, (v - .5) * .074)))
        f = pouch.bm.faces.new(lbl)
        f.material_index = pouch.slot('PouchLabel')
        for loop, uv in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))):
            loop[pouch.uv].uv = uv
    roll = Part('Gauze roll', ['Gauze'])
    # Conforming gauze bandage, 7.5 cm wide, rolled; the free end lies flat on the table.
    rc, rr = Vector((.085, .029, .0)), .029
    roll.lathe([(.0, -.0375), (rr * .96, -.0375), (rr, -.0355), (rr, .0355), (rr * .96, .0375), (.0, .0375)], 'Gauze',
               axis_centre=rc, axis='z', segments=36, close=False)
    tail = [(rc.x + i * .012, .0012, 0) for i in range(8)]
    for z0, z1 in ((-.0365, .0365),):   # the free end, 1.2 mm thick
        verts = []
        for x, y, _ in tail:
            verts.append((roll.bm.verts.new((x, y, z0)), roll.bm.verts.new((x, y, z1)),
                          roll.bm.verts.new((x, y + .0012, z1)), roll.bm.verts.new((x, y + .0012, z0))))
        for a, b in zip(verts, verts[1:]):
            for j in range(4):
                roll.bm.faces.new((a[j], a[(j + 1) % 4], b[(j + 1) % 4], b[j]))
        roll.bm.faces.new(verts[0][::-1])
        roll.bm.faces.new(verts[-1])
    for f in roll.bm.faces:
        f.material_index = 0
    export('GauzePack', [pouch.finish(), roll.finish()])


def toothpaste_tube():
    reset()
    tube = Part('Toothpaste tube', ['TubeBody', 'TubeCap'])
    z0, z1 = -.066, .074
    sections = []
    for i in range(25):
        t = i / 24
        z = z0 + (z1 - z0) * t
        # Round (r = 24 mm) at the shoulder, flattening to a 56 mm x 2 mm seal; slightly bulged mid-way.
        width = .024 + (.028 - .024) * t ** .7
        flat = .024 * (1 - t ** 1.6) + .0012
        bulge = 1 + .08 * math.sin(math.pi * t)
        ring = []
        for j in range(32):
            a = TAU * j / 32
            ring.append(Vector((math.cos(a) * width * bulge, .024 + math.sin(a) * flat * bulge, z)))
        sections.append(ring)
    # Shoulder dome to the neck, closed.
    for r, dz in ((.020, -.008), (.013, -.012), (.0085, -.013)):
        sections.insert(0, [Vector((math.cos(TAU * j / 32) * r, .024 + math.sin(TAU * j / 32) * r, z0 + dz)) for j in range(32)])
    count = len(sections)
    tube.loft(sections, 'TubeBody', True, True,
              uv=lambda i, j: (max(0, (i - 3)) / (count - 4), .5 + ((j / 32 + .25) % 1 - .5) * .9))   # print centred on top
    # Crimped seal with ridges.
    tube.box((-.0295, .0225, z1), (.0295, .0255, z1 + .016), 'TubeBody', .0008)
    for k in range(7):
        z = z1 + .002 + k * .002
        tube.box((-.029, .0217, z), (.029, .0263, z + .0008), 'TubeBody')
    # Flip cap with its hinge line and lid lip.
    cap = tube.cylinder((0, .024, z0 - .026), 'z', .0165, .024, 'TubeCap', 32)
    tube.cylinder((0, .024, z0 - .0145), 'z', .0172, .002, 'TubeCap', 32)
    tube.box((-.006, .040, z0 - .022), (.006, .0415, z0 - .010), 'TubeCap', .0005)
    export('ToothpasteTube', [tube.finish()])


# ------------------------------------------------------------------ workshop
TABLE_TOP = 1.035


def table_saw():
    reset()
    S = ['Cabinet', 'Table', 'Steel', 'Throat', 'Slot', 'Knob', 'Plinth']
    base = Part('Saw cabinet and table', S)
    base.box((-.30, .04, -.28), (.30, .975, .28), 'Cabinet', .006)
    base.box((-.32, 0, -.30), (.32, .045, .30), 'Plinth', .004)
    base.cylinder((0, .25, .30), 'z', .05, .06, 'Plinth', 28)                      # dust port
    # Cast-iron table with pressed-steel extension wings.
    base.box((-.40, .995, -.375), (.40, TABLE_TOP, .375), 'Table', .003)
    for s in (-1, 1):
        x0, x1 = sorted((s * .40, s * .52))
        base.box((x0, 1.005, -.375), (x1, TABLE_TOP, .375), 'Steel', .002)
        for k in range(5):
            x = s * (.415 + k * .022)
            base.box((x - .0035, TABLE_TOP - .0002, -.36), (x + .0035, TABLE_TOP + .0002, .36), 'Slot')
    # Throat plate round the blade and the two mitre slots.
    base.box((-.05, TABLE_TOP - .0005, -.20), (.05, TABLE_TOP + .0012, .13), 'Throat', .002)
    base.box((-.0025, TABLE_TOP + .0012, -.19), (.0025, TABLE_TOP + .0014, .12), 'Slot')
    for x in (-.20, .18):
        base.box((x - .0095, TABLE_TOP - .0004, -.375), (x + .0095, TABLE_TOP + .0004, .375), 'Slot')
    # Fence rails front and rear.
    for z in (-.40, .39):
        base.cylinder((0, .985, z), 'x', .018, 1.10, 'Steel', 24)
        for x in (-.30, .30):
            base.box((x - .02, .975, min(z, -.375) if z < 0 else .375), (x + .02, 1.0, z), 'Steel')
    # Blade-height handwheel on the front, bevel wheel on the right side.
    for centre, axis, normal in (((0, .64, -.28), 'z', Vector((0, 0, -1))), ((.30, .52, 0), 'x', Vector((1, 0, 0)))):
        c = Vector(centre)
        base.cylinder(c + normal * .02, axis, .012, .04, 'Steel', 16)
        base.cylinder(c + normal * .042, axis, .078, .012, 'Steel', 40)
        base.cylinder(c + normal * .049, axis, .060, .004, 'Cabinet', 40)
        side = Vector((1, 0, 0)) if axis == 'z' else Vector((0, 0, -1))
        base.cylinder(c + normal * .065 + side * .055 + Vector((0, .0, 0)), axis, .011, .035, 'Knob', 14)
    blade = Part('Saw blade', ['Blade', 'Carbide', 'Steel'])
    centre_y, centre_z, radius = TABLE_TOP + .085 - .127, -.02, .127
    blade.cylinder((0, centre_y, centre_z), 'x', radius - .006, .0026, 'Blade', 64)
    blade.cylinder((0, centre_y, centre_z), 'x', .03, .012, 'Steel', 24)        # arbor flange and nut
    for k in range(40):
        a = TAU * k / 40
        # Teeth lean so the cutting faces meet the wood at the front (-Z) on the way down.
        p = Vector((0, centre_y + math.cos(a) * radius, centre_z + math.sin(a) * radius))
        t = Vector((0, -math.sin(a), math.cos(a)))
        n = Vector((0, math.cos(a), math.sin(a)))
        v = [blade.bm.verts.new(p + n * -.008 + t * .006 + Vector((x, 0, 0))) for x in (-.0017, .0017)]
        v += [blade.bm.verts.new(p + n * .002 + t * -.003 + Vector((x, 0, 0))) for x in (.0017, -.0017)]
        v += [blade.bm.verts.new(p + n * -.008 + t * -.006 + Vector((x, 0, 0))) for x in (-.0017, .0017)]
        faces = [(v[0], v[1], v[2], v[3]), (v[3], v[2], v[5], v[4]), (v[4], v[5], v[1], v[0]), (v[0], v[3], v[4]), (v[1], v[5], v[2])]
        for fv in faces:
            blade.bm.faces.new(fv).material_index = 1
    knife = Part('Riving knife', ['Steel'])
    knife.box((-.0011, TABLE_TOP - .02, .015), (.0011, TABLE_TOP + .095, .17), 'Steel', .0004)
    guard = Part('Clear blade guard', ['Guard', 'Steel', 'Knob'])
    # Polycarbonate hood: two side shields and a top, open beneath, hinged on the riving knife.
    gy0, gy1, gz0, gz1 = TABLE_TOP + .008, TABLE_TOP + .115, -.19, .16
    for x in (-.035, .035):
        guard.box((x - .002, gy0, gz0 + .02), (x + .002, gy1, gz1), 'Guard', .0015)
    guard.box((-.037, gy1 - .004, gz0 + .02), (.037, gy1, gz1), 'Guard', .0015)
    guard.box((-.037, gy0 + .03, gz0), (.037, gy1, gz0 + .022), 'Guard', .0015)
    guard.box((-.008, gy1, .02), (.008, gy1 + .022, .15), 'Steel', .002)
    for x in (-.02, .02):                                                           # anti-kickback pawls
        guard.box((x - .003, TABLE_TOP + .01, .15), (x + .003, TABLE_TOP + .06, .19), 'Knob', .001)
    fence = Part('Rip fence', ['Fence', 'FenceFace', 'Knob', 'Steel'])
    fx = .22
    fence.box((fx - .025, TABLE_TOP + .001, -.37), (fx + .025, TABLE_TOP + .070, .37), 'Fence', .004)
    fence.box((fx - .0275, TABLE_TOP + .004, -.365), (fx - .0245, TABLE_TOP + .066, .365), 'FenceFace')
    fence.box((fx - .045, .965, -.44), (fx + .045, TABLE_TOP + .07, -.37), 'Fence', .006)
    fence.tube([(fx, 1.06, -.42), (fx, 1.09, -.47), (fx, 1.10, -.53)], .0085, 'Knob', 14)
    fence.sphere((fx, 1.102, -.535), .016, 'Knob', (1, 1, 1), 16)
    mitre = Part('Mitre gauge', ['Steel', 'Knob', 'Slot'])
    mx = -.20
    mitre.box((mx - .009, TABLE_TOP - .006, -.33), (mx + .009, TABLE_TOP + .002, .08), 'Steel')
    mitre.lathe([(.0, .0), (.085, .0), (.085, .014), (.0, .014)], 'Steel', axis_centre=(mx, TABLE_TOP + .002, -.27), axis='y', segments=40)
    mitre.box((mx - .11, TABLE_TOP + .002, -.272), (mx + .11, TABLE_TOP + .05, -.262), 'Steel', .002)
    mitre.tube([(mx + .03, TABLE_TOP + .016, -.30), (mx + .03, TABLE_TOP + .06, -.31), (mx + .03, TABLE_TOP + .09, -.31)], .008, 'Knob', 12)
    mitre.sphere((mx + .03, TABLE_TOP + .098, -.31), .015, 'Knob', (1, 1, 1), 14)
    box = Part('Switch box with emergency stop', ['StopYellow', 'StopRed', 'StartGreen', 'Steel'])
    sx, sy0, sy1, sz = .40, .855, 1.005, -.425
    box.box((sx - .065, sy0, sz - .075), (sx + .065, sy1, sz), 'StopYellow', .008)
    box.box((sx - .02, sy1 - .01, sz - .02), (sx + .02, .97, sz + .02), 'Steel')
    # Red mushroom-head emergency stop: collar, stem and domed head standing out from the box.
    box.cylinder((sx, .945, sz - .081), 'z', .024, .012, 'StopYellow', 32)
    box.cylinder((sx, .945, sz - .092), 'z', .014, .014, 'StopRed', 24)
    box.lathe([(.0, -.118), (.034, -.105), (.036, -.100), (.033, -.098), (.0, -.098)][::-1], 'StopRed',
              axis_centre=(sx, .945, sz), axis='z', segments=40)
    box.cylinder((sx - .038, .885, sz - .081), 'z', .011, .008, 'StartGreen', 20)
    lamp = Part('Running indicator', ['Lamp'])
    lamp.sphere((sx + .038, .885, sz - .082), .011, 'Lamp', (1, 1, .7), 16)
    export('TableSaw', [base.finish(), blade.finish(), knife.finish(), guard.finish(), fence.finish(),
                        mitre.finish(), box.finish(), lamp.finish()])


# ------------------------------------------------------------------ laundry
def front_loader():
    reset()
    S = ['Enamel', 'Trim', 'Rim', 'DoorGlass', 'Drum', 'Gasket']
    cab = Part('Washer cabinet', S)
    cab.box((-.298, .065, -.29), (.298, .85, .30), 'Enamel', .012)
    cab.box((-.30, .842, -.30), (.30, .855, .30), 'Enamel', .004)                  # worktop panel
    cab.box((-.285, .0, -.27), (.285, .07, .28), 'Trim', .004)                      # kick plate
    for x in (-.25, .25):
        for z in (-.24, .25):
            cab.cylinder((x, .006, z), 'y', .018, .012, 'Rim', 14)
    # Control fascia: detergent drawer, display and programme dial.
    cab.box((-.296, .735, -.303), (.296, .842, -.288), 'Enamel', .004)
    cab.box((-.285, .748, -.309), (-.105, .830, -.300), 'Enamel', .006)
    cab.box((-.255, .775, -.3105), (-.135, .790, -.308), 'Trim', .003)             # drawer pull recess
    cab.box((-.055, .770, -.3065), (.115, .815, -.302), 'Rim', .003)
    cab.cylinder((.19, .789, -.309), 'z', .034, .012, 'Trim', 40)
    cab.cylinder((.19, .789, -.320), 'z', .028, .016, 'Enamel', 40)
    cab.box((.187, .796, -.3285), (.193, .815, -.326), 'Trim')
    cab.box((-.296, .728, -.302), (.296, .733, -.296), 'Trim')
    # Door: chrome-grey ring, convex glass bowl and the gasket and drum seen through it.
    dc = (0, .43, -.29)
    cab.lathe([(.0, -.0005), (.215, -.0005), (.225, -.012), (.222, -.030), (.205, -.040), (.17, -.042), (.165, -.032), (.0, -.032)],
              'Rim', axis_centre=dc, axis='z', segments=56)
    cab.lathe([(.0, -.06), (.08, -.058), (.13, -.050), (.165, -.040), (.165, -.020), (.0, -.020)], 'DoorGlass',
              axis_centre=dc, axis='z', segments=48)
    cab.lathe([(.0, .02), (.175, .02), (.19, .004), (.205, -.001), (.205, .006), (.0, .006)], 'Gasket',
              axis_centre=dc, axis='z', segments=48)
    cab.lathe([(.0, .22), (.165, .22), (.165, .03), (.0, .03)], 'Drum', axis_centre=dc, axis='z', segments=48)
    # Door handle recess on the right of the ring.
    cab.box((.17, .38, -.338), (.215, .48, -.325), 'Rim', .006)
    export('FrontLoader', [cab.finish()])


def extension_block():
    reset()
    block = Part('Extension socket block', ['Plastic', 'Slot', 'Rocker'])
    block.box((-.155, 0, -.042), (.155, .042, .042), 'Plastic', .008)
    block.cylinder((0, .021, .052), 'z', .009, .022, 'Plastic', 20, .006)      # cable grommet at +Z
    for i in range(3):
        x = -.098 + i * .098
        block.box((x - .035, .0415, -.034), (x + .035, .0435, .022), 'Plastic', .003)
        # BS 1363: earth slot at the top (rear), live and neutral below it.
        block.box((x - .0025, .0412, -.002), (x + .0025, .0437, .0068), 'Slot')
        for sx in (-.011, .011):
            block.box((x + sx - .0035, .0412, -.022), (x + sx + .0035, .0437, -.0175), 'Slot')
        block.box((x - .012, .0415, .026), (x + .012, .049, .038), 'Rocker', .002)
    export('ExtensionBlock', [block.finish()])


def damaged_lead():
    reset()
    lead = Part('Damaged lead section', ['Sheath', 'Brown', 'Blue', 'Green', 'Yellow', 'Copper', 'Scorch'])
    R = .0045
    # Intact sheath both sides of the damage; the torn ends flare open with ragged edges.
    for z0, z1, s in ((-.060, -.022, -1), (.024, .060, 1)):
        rings = []
        for i in range(9):
            t = i / 8
            z = z0 + (z1 - z0) * t
            torn = t if s < 0 else 1 - t
            flare = 1 + .45 * torn ** 4
            ring = []
            for j in range(16):
                a = TAU * j / 16
                rag = .0035 * math.sin(j * 2.3) * math.sin(j * .9) * torn ** 6
                ring.append(Vector((math.cos(a) * R * flare, R + math.sin(a) * R * flare, z - s * rag)))
            rings.append(ring)
        lead.loft(rings, 'Sheath')
    # Three cores pulled apart in the gap: brown (live), blue (neutral), green/yellow (earth).
    def core(xoff, yoff, slot_a, slot_b=None, bare=False):
        pts = [Vector((0, R, -.024)), Vector((xoff * .6, R + yoff * .6, -.012)), Vector((xoff, R + yoff, 0)),
               Vector((xoff * .6, R + yoff * .6, .012)), Vector((0, R, .026))]
        dense = []
        for a, b in zip(pts, pts[1:]):
            for k in range(4):
                dense.append(a.lerp(b, k / 4))
        dense.append(pts[-1])
        for i, (a, b) in enumerate(zip(dense, dense[1:])):
            mid = (a + b) / 2
            if bare and abs(mid.z) < .007:
                for w in range(7):
                    ang = w * TAU / 7
                    off = Vector((math.cos(ang) * .0009, math.sin(ang) * .0009, 0))
                    lead.tube([a + off, b + off * (1.4 if w % 2 else .8)], .00035, 'Copper', 6)
                continue
            slot = slot_a if not slot_b or (i // 2) % 2 == 0 else slot_b
            if bare and abs(mid.z) < .011:
                slot = 'Scorch'
            lead.tube([a, b], .0017, slot, 10)
    core(-.0055, .0015, 'Brown', bare=True)
    core(.0050, .0010, 'Blue')
    core(.0003, .0048, 'Green', 'Yellow')
    export('DamagedLead', [lead.finish(smooth_angle=60)])


def snack_packet():
    reset()
    pack = Part('Biscuit packet', ['Wrapper', 'WrapperInside'])
    L, W, H = .19, .068, .026
    nx, nz = 24, 12

    def surface(top, inset=0.0):
        grid = []
        for i in range(nx + 1):
            u = i / nx
            x = -L / 2 + L * u
            row = []
            for j in range(nz + 1):
                v = j / nz
                z = -W / 2 + W * v
                ex = 1 - abs(2 * u - 1) ** 6
                ez = max(0.0, 1 - abs(2 * v - 1) ** 2) ** .5
                h = H * ex * ez
                if u > .82:                                    # torn end: the mouth is pulled open
                    open_ = (u - .82) / .18
                    h = max(h, H * .9 * ez * open_ ** .7)
                    x += (.004 * math.sin(j * 2.7) * open_) if j % 2 else 0
                y = .001 + max(h - inset, 0) if top else .001 + inset
                row.append(Vector((x, y, z)))
            grid.append(row)
        return grid

    def sheet(grid, outward_up, slot, label):
        verts = [[pack.bm.verts.new(p) for p in row] for row in grid]
        for i in range(nx):
            for j in range(nz):
                q = (verts[i][j], verts[i][j + 1], verts[i + 1][j + 1], verts[i + 1][j])   # normal +y
                f = pack.bm.faces.new(q if outward_up else q[::-1])
                f.material_index = pack.slot(slot)
                corners = ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)) if outward_up else ((i + 1, j), (i + 1, j + 1), (i, j + 1), (i, j))
                for loop, (a, b) in zip(f.loops, corners):
                    loop[pack.uv].uv = (a / nx, b / nz) if label else (.02, .02)
    sheet(surface(True), True, 'Wrapper', True)
    sheet(surface(True, .0004), False, 'WrapperInside', False)
    sheet(surface(False), False, 'Wrapper', False)
    sheet(surface(False, .0004), True, 'WrapperInside', False)
    # Crimped fin seal at the closed (-X) end.
    for k in range(6):
        x = -L / 2 - .002 - k * .0028
        pack.box((x - .0014, .0006, -W / 2 - .002), (x, .0040, W / 2 + .002), 'Wrapper')
    export('SnackPacket', [pack.finish(recalc=False)])


range_cooker()
frying_pan()
gauze_pack()
toothpaste_tube()
table_saw()
front_loader()
extension_block()
damaged_lead()
snack_packet()
