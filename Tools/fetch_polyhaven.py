"""Download the CC0 Poly Haven models and textures used by the First Response scene.

Standard library only. Re-running skips files that already exist with the expected size.
Writes Assets/FirstResponse/Art/PolyHaven/credits.json (read by the Unity builder for real-world
dimensions) and refreshes the "Poly Haven (CC0 1.0)" table in ASSET_CREDITS.md.

Usage: python Tools/fetch_polyhaven.py
"""
import json
import os
import sys
import time
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "FirstResponse", "Art", "PolyHaven")
API = "https://api.polyhaven.com"
AGENT = {"User-Agent": "FirstResponse-asset-fetch/1.0"}

MODELS = """
vintage_electric_kettle pot_enamel_01 wooden_cutting_board wooden_bowl_01 lemon food_apple_01 vintage_microwave
jug_01 multi_cleaner_bottle potted_plant_04 wall_clock korean_fire_extinguisher_01
metal_tool_chest metal_toolbox old_drill_press bench_vice_01 steel_frame_shelves_02 cardboard_box_01 plastic_crate_02
cross_pein_hammer pliers adjustable_wrench Drill_01 measuring_tape_01 hanging_industrial_lamp WetFloorSign_01
spray_paint_bottles industrial_wall_lamp
dining_chair_02 CashRegister_01 wine_bottles_01 carved_wooden_plate croissant hamburger_buns potted_plant_02
modern_ceiling_lamp_01 bar_chair_round_01 hanging_picture_frame_02
sofa_02 modern_arm_chair_01 modern_coffee_table_01 potted_plant_01 throw_pillows_01 wooden_display_shelves_01
hanging_picture_frame_01 ceiling_fan side_table_tall_01 book_encyclopedia_set_01 ceramic_vase_01
painted_wooden_bench football plastic_crate_01 medical_box mounted_fluorescent_lights metal_stool_02
classic_laptop wheelchair_01 fire_alarm standing_chalkboard_01 binder_notebook
""".split()

FLOORS = {"large_grey_tiles", "floor_tiles_06", "garage_floor", "herringbone_parquet", "laminate_floor_02", "rubber_tiles"}
TEXTURES = """
large_grey_tiles floor_tiles_06 interior_tiles granite_tile garage_floor concrete_block_wall herringbone_parquet painted_brick
laminate_floor_02 fabric_pattern_05 rubber_tiles plastered_wall painted_plaster_wall oak_veneer_01
""".split()


def get_json(path):
    for attempt in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(API + path, headers=AGENT), timeout=60) as r:
                return json.loads(r.read().decode("utf-8"))
        except Exception as error:  # network hiccup: back off and retry
            if attempt == 3:
                raise
            print("  retry", path, error)
            time.sleep(2 ** attempt)


def download(url, target, size):
    if os.path.exists(target) and (not size or os.path.getsize(target) == size):
        return 0
    os.makedirs(os.path.dirname(target), exist_ok=True)
    for attempt in range(4):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=180) as r:
                data = r.read()
            with open(target + ".part", "wb") as f:
                f.write(data)
            os.replace(target + ".part", target)
            return len(data)
        except Exception as error:
            if attempt == 3:
                raise
            print("  retry", url, error)
            time.sleep(2 ** attempt)


def wanted_map(name):
    return name.endswith(".jpg") and any(tag in name for tag in ("_diff_", "_arm_", "_nor_gl_"))


def main():
    credits, total, failures = [], 0, []
    for asset in MODELS:
        try:
            info, files = get_json("/info/" + asset), get_json("/files/" + asset)
            folder = os.path.join(OUT, "Models", asset)
            fbx = files["fbx"]["1k"]["fbx"]
            total += download(fbx["url"], os.path.join(folder, asset + ".fbx"), fbx.get("size"))
            for path, item in files["gltf"]["1k"]["gltf"]["include"].items():
                name = os.path.basename(path)
                if wanted_map(name):
                    total += download(item["url"], os.path.join(folder, name), item.get("size"))
            credits.append(record(asset, info, "model"))
            print("model", asset)
        except Exception as error:
            failures.append(asset)
            print("FAILED model", asset, error)
    for asset in TEXTURES:
        try:
            info, files = get_json("/info/" + asset), get_json("/files/" + asset)
            res = "2k" if asset in FLOORS else "1k"
            folder = os.path.join(OUT, "Textures", asset)
            for kind in ("Diffuse", "nor_gl", "arm"):
                name = None
                if kind == "Diffuse" and kind not in files:
                    # Some fabrics ship colour variants (col_01, col_02...) instead of one Diffuse map.
                    kind, name = "col_01", "%s_diff_%s.jpg" % (asset, res)
                item = files[kind][res]["jpg"]
                name = name or os.path.basename(item["url"])
                total += download(item["url"], os.path.join(folder, name), item.get("size"))
            credits.append(record(asset, info, "texture"))
            print("texture", asset, res)
        except Exception as error:
            failures.append(asset)
            print("FAILED texture", asset, error)
    os.makedirs(OUT, exist_ok=True)
    with open(os.path.join(OUT, "credits.json"), "w", encoding="utf-8") as f:
        json.dump({"license": "CC0 1.0", "assets": credits}, f, indent=1, ensure_ascii=False)
    write_credits_table(credits)
    size = sum(os.path.getsize(os.path.join(d, n)) for d, _, ns in os.walk(OUT) for n in ns if not n.endswith(".meta"))
    print("downloaded this run: %.1f MB; library on disk: %d assets, %.1f MB" % (total / 1e6, len(credits), size / 1e6))
    if failures:
        print("failures:", " ".join(failures))
    return 1 if failures else 0


def record(asset, info, kind):
    return {
        "id": asset,
        "name": info.get("name", asset),
        "type": kind,
        "authors": ", ".join(info.get("authors", {}).keys()),
        "url": "https://polyhaven.com/a/" + asset,
        # Poly Haven dimensions are millimetres with z as height.
        "dimensions": [float(x) for x in info.get("dimensions", [])],
    }


def write_credits_table(credits):
    path = os.path.join(ROOT, "ASSET_CREDITS.md")
    text = open(path, encoding="utf-8").read() if os.path.exists(path) else "# Asset credits\n"
    marker = "## Poly Haven (CC0 1.0)"
    if marker in text:
        start = text.index(marker)
        rest = text[start + len(marker):]
        nxt = rest.find("\n## ")
        text = text[:start] + (rest[nxt + 1:] if nxt >= 0 else "")
        text = text.rstrip() + "\n"
    lines = [marker, "",
             "Models and textures downloaded by `Tools/fetch_polyhaven.py` into `Assets/FirstResponse/Art/PolyHaven`. "
             "All Poly Haven assets are released under CC0 1.0 (public domain); credit is given as a courtesy.", "",
             "| Asset | Type | Authors | Source |", "| --- | --- | --- | --- |"]
    for c in credits:
        lines.append("| %s | %s | %s | %s |" % (c["name"], c["type"], c["authors"], c["url"]))
    text = text.rstrip() + "\n\n" + "\n".join(lines) + "\n"
    with open(path, "w", encoding="utf-8") as f:
        f.write(text)


if __name__ == "__main__":
    sys.exit(main())
