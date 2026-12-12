"""Run in Blender 4.5 with the MPFB extension enabled and args CC0 system assets, output."""
import sys
from pathlib import Path

import bpy

assets, output = (Path(arg).resolve() for arg in sys.argv[sys.argv.index("--") + 1:])
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService

output.mkdir(parents=True, exist_ok=True)
profiles = [
    (0.88, 0.48, 0.42, "male_casualsuit04", "short02", "young_asian_male"),
    (0.97, 0.55, 0.57, "male_worksuit01", "short03", "middleage_african_male"),
    (0.66, 0.36, 0.37, "male_casualsuit01", "short04", "young_caucasian_male"),
    (0.08, 0.57, 0.45, "female_casualsuit01", "bob01", "middleage_asian_female"),
    (0.92, 0.38, 0.36, "male_casualsuit06", "short01", "young_caucasian_male"),
]

def mhclo(folder, name):
    return str(next((assets / folder / name).glob("*.mhclo")))

def make_skin(body, name):
    skin_file = next((assets / "skins" / name).glob("*.mhmat"))
    folder = skin_file.parent
    path = next(folder / row.split(maxsplit=1)[1] for row in skin_file.read_text(encoding="utf-8").splitlines()
        if row.startswith("diffuseTexture "))
    material = bpy.data.materials.new("Skin " + name)
    material.use_nodes = True
    shader = material.node_tree.nodes.get("Principled BSDF")
    diffuse = material.node_tree.nodes.new("ShaderNodeTexImage")
    diffuse.image = bpy.data.images.load(str(path), check_existing=True)
    material.node_tree.links.new(diffuse.outputs["Color"], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = .61
    body.data.materials.clear()
    body.data.materials.append(material)

for number, (gender, age, weight, outfit, hair, skin) in enumerate(profiles):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    macro = TargetService.get_default_macro_info_dict()
    macro.update(gender=gender, age=age, weight=weight, height=0.45 + number / 36)
    body = HumanService.create_human(macro_detail_dict=macro)
    rig = HumanService.add_builtin_rig(body, "game_engine")
    make_skin(body, skin)
    for folder, name, kind in [
        ("clothes", outfit, "Clothes"),
        ("clothes", "shoes01", "Clothes"),
        ("hair", hair, "Hair"),
        ("eyes", "low-poly", "Eyes")
    ]:
        try:
            HumanService.add_mhclo_asset(mhclo(folder, name), body,
                asset_type=kind, subdiv_levels=0, material_type="gameengine")
        except StopIteration:
            print("Asset absent", folder, name)
    if number == 4:
        group = body.vertex_groups.get("Delete." + outfit)
        if group is not None:
            chest_vertices = [vertex.index for vertex in body.data.vertices if (body.matrix_world @ vertex.co).z > .81]
            group.remove(chest_vertices)
    bpy.ops.object.select_all(action="SELECT")
    for obj in bpy.context.selected_objects:
        if obj.type == "MESH":
            for face in obj.data.polygons:
                face.use_smooth = True
    bpy.ops.export_scene.fbx(filepath=str(output / ("Casualty" + str(number + 1) + ".fbx")),
        use_selection=True, bake_anim=False, use_mesh_modifiers=True, add_leaf_bones=False,
        path_mode="COPY", embed_textures=True, axis_forward="-Z", axis_up="Y")
    print("EXPORTED", number + 1, flush=True)
