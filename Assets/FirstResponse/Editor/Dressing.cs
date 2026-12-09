using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    // Textured finishes and CC0 Poly Haven furniture for the hub and the five rooms.
    // Everything here is visual: models carry no colliders unless they are wall-flush furniture
    // that is clear of every station, and gameplay boxes keep their colliders and logic.
    public static partial class GameBuilder
    {
        static readonly Color Warm = new(1f, .91f, .80f), Neutral = new(1f, .94f, .86f), Cool = new(.93f, .97f, 1f);

        static void Dress(Transform root, TrainingGame game)
        {
            // Shared timber everywhere in the facility (tables, worktops, frames).
            var wood = Surfacing("oak_veneer_01", 1.0f, null, .7f);
            var ceiling = Surfacing("plastered_wall", 2.0f, new Color(1.0f, 1.0f, .98f), .25f, " ceiling");
            metal.SetFloat("_Metallic", .55f);
            metal.SetFloat("_Glossiness", .58f);
            EditorUtility.SetDirty(metal);

            var hub = root.Find("Training centre");
            var rooms = Enumerable.Range(1, 5).Select(i => root.Find("Simulation " + i)).ToArray();
            foreach (var area in rooms.Prepend(hub))
            {
                Remap(area, warmWood, wood);
                Retexture(area, "Ceiling", ceiling);
            }

            DressHub(hub);
            Relight(hub, true, Cool, new Vector3(0, 2.7f, -1.2f));

            DressKitchen(rooms[0]);
            Relight(rooms[0], false, Neutral, new Vector3(.3f, 2.7f, -.2f));

            DressWorkshop(rooms[1]);
            Relight(rooms[1], false, Neutral, new Vector3(.3f, 2.7f, -.2f));

            DressRestaurant(rooms[2]);
            Relight(rooms[2], false, Warm, new Vector3(.3f, 2.7f, -.2f));

            DressLiving(rooms[3]);
            Relight(rooms[3], false, Warm, new Vector3(.2f, 2.7f, -.6f));

            DressGym(rooms[4]);
            Relight(rooms[4], false, Cool, new Vector3(.2f, 2.7f, .2f));

            ApplyWorldUvs(root);
        }

        // Swap one shared material for another on scene geometry only (prefab assets and casualties keep theirs).
        static void Remap(Transform area, Material from, Material to)
        {
            foreach (var renderer in area.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponentInParent<CasualtyActor>(true) || PrefabUtility.IsPartOfPrefabInstance(renderer)) continue;
                var slots = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] == from) { slots[i] = to; changed = true; }
                if (changed) renderer.sharedMaterials = slots;
            }
        }

        static void Walls(Transform area, Material sides, Material feature, Material front = null)
        {
            foreach (var renderer in area.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform.parent != area) continue;
                if (renderer.name == "Side wall") renderer.sharedMaterial = sides;
                else if (renderer.name == "End wall")
                    renderer.sharedMaterial = renderer.transform.localPosition.z > 0 ? feature : front ?? sides;
            }
        }

        static void Floor(Transform area, Material floor) => Retexture(area, "Floor slab", floor);

        // Hide a box-built prop group, keeping colliders and logic, and dress it with a model.
        static void HideGroup(Transform group)
        {
            foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>(true))
                if (!renderer.GetComponent<Station>() && renderer.name != "Localized sign face") renderer.enabled = false;
        }

        static void DressHub(Transform hub)
        {
            Floor(hub, Surfacing("large_grey_tiles", 3.0f, new Color(1.12f, 1.12f, 1.1f), .8f));
            Walls(hub, Surfacing("plastered_wall", 2.2f, new Color(1.08f, 1.08f, 1.06f), .4f),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.42f, .55f, .63f), .5f, " door wall"));

            // Waiting seats become two lounge armchairs over the same footprint and colliders.
            var seats = hub.Cast<Transform>().Where(t => t.name == "Waiting seat").ToList();
            foreach (var seat in seats) HideGroup(seat);
            Prop(hub, "modern_arm_chair_01", new Vector3(5.80f, 0, .36f), 0);
            Prop(hub, "modern_arm_chair_01", new Vector3(6.86f, 0, .36f), 0);
            Prop(hub, "side_table_tall_01", new Vector3(7.62f, 0, .45f), 0, .55f);
            Prop(hub, "potted_plant_04", new Vector3(7.62f, .55f, .45f), 20);

            // Reception: laptop, lamp and paperwork on the desk; wheelchair parked by the wall.
            Prop(hub, "classic_laptop", new Vector3(-5.05f, 1.04f, -.92f), 180, .25f);
            Prop(hub, "binder_notebook", new Vector3(-4.55f, 1.04f, -1.25f), 12);
            Prop(hub, "wheelchair_01", new Vector3(-8.7f, 0, -4.9f), 35);
            Prop(hub, "standing_chalkboard_01", new Vector3(8.7f, 0, -4.6f), -125);

            // Corners and doors.
            Prop(hub, "potted_plant_01", new Vector3(-9.25f, 0, 6.25f), 0);
            Prop(hub, "potted_plant_01", new Vector3(9.25f, 0, 6.25f), 90);
            Prop(hub, "potted_plant_02", new Vector3(-9.1f, 0, -6.1f), 40, 1.0f);
            Prop(hub, "korean_fire_extinguisher_01", new Vector3(9.78f, 0, -1.9f), 90);
            Prop(hub, "fire_alarm", new Vector3(9.97f, 1.45f, -1.9f), 90);
            Prop(hub, "wall_clock", new Vector3(-9.96f, 2.25f, -2.6f), -90);
            Prop(hub, "medical_box", new Vector3(-7.05f, 1.04f, -1.3f), 8);
        }

        static void DressKitchen(Transform r)
        {
            Floor(r, Surfacing("floor_tiles_06", 1.6f, new Color(1.1f, 1.1f, 1.1f), .9f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.05f, 1.02f, .96f), .4f, " kitchen"),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.55f, .76f, .74f), .5f, " kitchen feature"));
            var marble = Surfacing("granite_tile", .9f, new Color(1.2f, 1.2f, 1.2f), 1);
            Retexture(r, "Pale worktop", marble);
            Retexture(r, "Island worktop", marble);
            Retexture(r, "Ceramic tile backsplash", Surfacing("interior_tiles", .9f, null, 1));

            const float top = 1.08f;
            Prop(r, "vintage_electric_kettle", new Vector3(-2.85f, top, 4.62f), 25);
            Prop(r, "wooden_cutting_board", new Vector3(-1.75f, top, 4.60f), 8);
            Prop(r, "lemon", new Vector3(-1.62f, top + .041f, 4.58f), 30);
            Prop(r, "lemon", new Vector3(-1.86f, top + .041f, 4.64f), 120);
            Prop(r, "potted_plant_04", new Vector3(-.95f, top, 4.86f), 0);
            Prop(r, "wooden_bowl_01", new Vector3(.25f, top, 4.62f), 0);
            Prop(r, "food_apple_01", new Vector3(.20f, top + .025f, 4.60f), 0);
            Prop(r, "food_apple_01", new Vector3(.31f, top + .025f, 4.66f), 70);
            Prop(r, "jug_01", new Vector3(1.35f, top, 4.66f), -30);
            Prop(r, "vintage_microwave", new Vector3(2.45f, top, 4.80f), 0, .31f);
            Prop(r, "multi_cleaner_bottle", new Vector3(-1.38f, 1.112f, 1.16f), 200);
            Prop(r, "pot_enamel_01", new Vector3(-3.58f, 1.14f, 2.92f), 15);
            Prop(r, "wall_clock", new Vector3(-5.98f, 2.2f, .9f), -90);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(-5.78f, 0, -2.4f), -90);
            Prop(r, "potted_plant_02", new Vector3(5.45f, 0, 5.1f), 0, .9f);
        }

        static void DressWorkshop(Transform r)
        {
            Floor(r, Surfacing("garage_floor", 2.6f, new Color(.86f, .94f, 1.08f), .8f));
            var block = Surfacing("concrete_block_wall", 2.4f, new Color(1.7f, 1.8f, 1.95f), .6f);
            Walls(r, block, Surfacing("concrete_block_wall", 2.4f, new Color(1.35f, 1.6f, 1.75f), .6f, " feature"));

            const float top = 1.08f;
            Prop(r, "bench_vice_01", new Vector3(-2.85f, top, 4.52f), 0);
            Prop(r, "cross_pein_hammer", new Vector3(-1.85f, top, 4.45f), 18, 0, true);
            Prop(r, "pliers", new Vector3(-1.30f, top, 4.50f), -25, 0, true);
            Prop(r, "adjustable_wrench", new Vector3(-.75f, top, 4.62f), 40, 0, true);
            Prop(r, "measuring_tape_01", new Vector3(-.15f, top, 4.48f), 15);
            Prop(r, "Drill_01", new Vector3(.75f, top, 4.52f), 70);
            Prop(r, "metal_toolbox", new Vector3(1.85f, top, 4.72f), 0);
            Prop(r, "spray_paint_bottles", new Vector3(2.85f, top, 4.62f), -10);
            foreach (float x in new[] { -1.8f, 1.8f })
            {
                Prop(r, "hanging_industrial_lamp", new Vector3(x, 2.27f, 4.25f), 0, 1.0f);
                Fill(r, "Workbench pendant light", new Vector3(x, 2.25f, 4.2f), new Color(1, .84f, .62f), 1.1f, 3.6f);
            }
            Solid(Prop(r, "metal_tool_chest", new Vector3(5.78f, 0, 2.25f), 90));
            Solid(Prop(r, "steel_frame_shelves_02", new Vector3(5.74f, 0, -3.75f), 90));
            Prop(r, "cardboard_box_01", new Vector3(5.72f, .02f, -3.75f), 90, .30f);
            Prop(r, "plastic_crate_02", new Vector3(5.70f, .82f, -3.75f), 90, .22f);
            Prop(r, "cardboard_box_01", new Vector3(5.72f, 1.55f, -3.70f), 80, .26f);
            Prop(r, "cardboard_box_01", new Vector3(4.95f, 0, -4.85f), 20);
            Prop(r, "plastic_crate_02", new Vector3(5.55f, 0, -.35f), 95);
            Prop(r, "old_drill_press", new Vector3(-5.62f, 0, .05f), -90);
            Prop(r, "industrial_wall_lamp", new Vector3(-5.97f, 2.05f, 2.65f), -90);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(-5.78f, 0, -2.6f), -90);
            Prop(r, "WetFloorSign_01", new Vector3(-5.2f, 0, -3.5f), 140);
        }

        static void DressRestaurant(Transform r)
        {
            Floor(r, Surfacing("herringbone_parquet", 1.5f, null, .45f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.06f, .98f, .88f), .4f, " restaurant"),
                Surfacing("painted_brick", 1.8f, new Color(1f, .97f, .95f), .5f));

            // Dining chairs over the existing box chairs (colliders kept), including the movable obstruction.
            foreach (var chair in r.Cast<Transform>().Where(t => t.name is "Chair at table" or "Chair facing table" or
                         "Chair obstructing rear access").ToList())
            {
                HideGroup(chair);
                Prop(chair, "dining_chair_02", Vector3.zero, 0);
            }
            // Plates and food on the tables.
            Hide(r, "Plate", "Bread roll");
            foreach (var spot in new[] { new Vector3(-3.72f, 0, .68f), new Vector3(3.74f, 0, .68f), new Vector3(-3.72f, 0, 2.95f), new Vector3(3.74f, 0, 2.95f) })
            {
                Prop(r, "carved_wooden_plate", spot + Vector3.up * .903f, 0, .03f);
                Prop(r, "croissant", spot + new Vector3(0, .93f, 0), 30 + spot.x * 10);
            }
            // Counter.
            const float bar = 1.22f;
            Prop(r, "CashRegister_01", new Vector3(2.55f, bar, 4.72f), 0, .36f);
            Prop(r, "wine_bottles_01", new Vector3(-3.55f, bar, 4.95f), 0);
            Prop(r, "carved_wooden_plate", new Vector3(-1.4f, bar, 4.62f), 0);
            Prop(r, "hamburger_buns", new Vector3(-1.4f, bar + .03f, 4.62f), 10);
            Prop(r, "wooden_bowl_01", new Vector3(-.3f, bar, 4.66f), 0);
            Prop(r, "lemon", new Vector3(-.33f, bar + .02f, 4.64f), 0);
            Prop(r, "lemon", new Vector3(-.24f, bar + .02f, 4.70f), 90);
            Prop(r, "bar_chair_round_01", new Vector3(-1.75f, 0, 3.78f), 0);
            Prop(r, "bar_chair_round_01", new Vector3(-.75f, 0, 3.78f), 25);

            // Pendants become real lamps with a warm glow under each.
            Hide(r, "Pendant cable", "Pendant shade", "Pendant reflector");
            for (int i = 0; i < 3; i++)
            {
                float x = -2.8f + i * 2.8f;
                Prop(r, "modern_ceiling_lamp_01", new Vector3(x, 3.27f - .95f, 3.45f), 0);
                Fill(r, "Pendant glow", new Vector3(x, 2.25f, 3.45f), new Color(1, .78f, .52f), 1.2f, 4.5f);
            }
            Prop(r, "potted_plant_02", new Vector3(5.35f, 0, 5.0f), 0);
            Prop(r, "potted_plant_02", new Vector3(-5.4f, 0, -2.9f), 60);
            Prop(r, "hanging_picture_frame_02", new Vector3(-5.98f, 1.35f, 1.8f), -90);
            Prop(r, "hanging_picture_frame_02", new Vector3(5.98f, 1.35f, 1.8f), 90);
            Prop(r, "wall_clock", new Vector3(4.9f, 2.0f, 5.58f), 0);
        }

        static void DressLiving(Transform r)
        {
            Floor(r, Surfacing("laminate_floor_02", 1.6f, null, .6f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.06f, 1.0f, .92f), .4f, " living"),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.62f, .70f, .60f), .5f, " living feature"));
            Retexture(r, "Woven rug", Surfacing("fabric_pattern_05", .55f, new Color(.95f, .92f, .9f), .3f));

            // The box sofa becomes a real sofa; its collider shrinks to the new footprint.
            Hide(r, "Sofa back", "Seat cushion", "Sofa arm", "Woven sofa cushion");
            var sofaBase = r.Cast<Transform>().First(t => t.name == "Sofa base");
            sofaBase.GetComponent<MeshRenderer>().enabled = false;
            sofaBase.localPosition = new Vector3(-.55f, .36f, 4.95f);
            sofaBase.localScale = new Vector3(1.8f, .72f, .82f);
            Prop(r, "sofa_02", new Vector3(-.55f, 0, 4.95f), 0);
            Prop(r, "throw_pillows_01", new Vector3(-.55f, .40f, 5.05f), 0, .38f);
            Prop(r, "modern_arm_chair_01", new Vector3(-2.75f, 0, 4.15f), 35);
            Prop(r, "side_table_tall_01", new Vector3(.75f, 0, 5.15f), 0, .6f);
            Prop(r, "ceramic_vase_01", new Vector3(.75f, .6f, 5.15f), 0, .3f);
            Prop(r, "modern_coffee_table_01", new Vector3(-.55f, 0, 3.75f), 0);
            Prop(r, "book_encyclopedia_set_01", new Vector3(-.75f, .39f, 3.75f), 90, .2f);
            Prop(r, "wooden_display_shelves_01", new Vector3(5.80f, 0, 2.4f), 90);
            Prop(r, "book_encyclopedia_set_01", new Vector3(5.82f, 1.556f, 2.4f), 90);
            Prop(r, "potted_plant_01", new Vector3(5.35f, 0, 5.05f), 0);
            Prop(r, "potted_plant_04", new Vector3(-4.72f, .58f, -.95f), 0);
            Prop(r, "hanging_picture_frame_02", new Vector3(2.55f, 1.45f, 5.585f), 0);
            Prop(r, "ceiling_fan", new Vector3(0, 3.27f - .52f, 1.6f), 0);
        }

        static void DressGym(Transform r)
        {
            Floor(r, Surfacing("rubber_tiles", 1.0f, new Color(2.3f, 2.3f, 2.25f), .6f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.0f, 1.03f, 1.06f), .4f, " gym"),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.40f, .55f, .72f), .5f, " gym feature"));

            Prop(r, "painted_wooden_bench", new Vector3(-5.72f, 0, -1.2f), -90);
            Prop(r, "plastic_crate_01", new Vector3(-5.62f, 0, 1.0f), -90);
            Prop(r, "plastic_crate_01", new Vector3(-5.62f, .264f, 1.0f), -80);
            Prop(r, "medical_box", new Vector3(-5.62f, .528f, 1.0f), -90);
            Prop(r, "football", new Vector3(-5.2f, 0, .35f), 0, .22f);
            Prop(r, "metal_stool_02", new Vector3(5.35f, 0, -3.7f), 20);
            Prop(r, "wall_clock", new Vector3(5.0f, 2.1f, 5.58f), 0);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(-5.78f, 0, 3.7f), -90);
            foreach (float x in new[] { -2.4f, 2.4f })
                Prop(r, "mounted_fluorescent_lights", new Vector3(x, 3.27f - .035f, 2.2f), 90);
        }
    }
}
