using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    // Finishes and CC0 Poly Haven furniture for the hub and the seven rooms. Each room is dressed as
    // the real place would be: a clinic training centre, a domestic kitchen, a workshop, a family
    // restaurant, a living room and a gym. Everything here is visual: models carry no colliders unless
    // they are wall-flush furniture clear of every station, and gameplay boxes keep their colliders and logic.
    public static partial class GameBuilder
    {
        static readonly Color Warm = new(1f, .93f, .84f), Neutral = new(1f, .96f, .90f), Cool = new(.94f, .97f, 1f);

        static void Dress(Transform root, TrainingGame game)
        {
            // Shared timber everywhere in the facility (tables, worktops, frames).
            var wood = Surfacing("oak_veneer_01", 1.0f, null, .7f);
            var ceilingPaint = Bounce(Paint("Ceiling matt white", new Color(.93f, .93f, .92f), .06f), .55f);
            metal.SetFloat("_Metallic", .55f);
            metal.SetFloat("_Glossiness", .58f);
            EditorUtility.SetDirty(metal);

            var hub = root.Find("Training centre");
            var rooms = Enumerable.Range(1, TrainingProgress.RoomCount).Select(i => root.Find("Simulation " + i)).ToArray();
            foreach (var area in rooms.Prepend(hub))
            {
                Remap(area, warmWood, wood);
                Retexture(area, "Ceiling", ceilingPaint);
            }

            DressHub(hub);
            Relight(hub, true, Cool, new Vector3(0, 2.7f, -1.2f));
            HubCeiling(hub);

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

            DressLaundry(rooms[5]);
            Relight(rooms[5], false, Neutral, new Vector3(.2f, 2.7f, 0));

            DressBreakRoom(rooms[6]);
            Relight(rooms[6], false, Neutral, new Vector3(.3f, 2.7f, -.2f));

            foreach (var room in rooms) ResponsePoint(room);
            ApplyWorldUvs(root);
            WriteAssetCredits();
        }

        // The dispatch and handover counter in every room reads as a first-aid response point:
        // white laminate body, stainless top and legs, green first-aid cross, a dark desk phone.
        static void ResponsePoint(Transform room)
        {
            var console = room.Find("Dispatch and handover counter");
            if (!console) return;
            var white = Paint("Response point laminate", new Color(.90f, .91f, .92f), .42f);
            var green = Paint("First aid green", new Color(.0f, .50f, .30f), .35f);
            var top = Paint("Response point stainless", new Color(.74f, .76f, .77f), .62f, .8f);
            var phone = Paint("Desk phone housing", new Color(.13f, .14f, .15f), .45f);
            foreach (var renderer in console.GetComponentsInChildren<MeshRenderer>(true))
            {
                switch (renderer.name)
                {
                    case "Work surface": case "Table leg": renderer.sharedMaterial = top; break;
                    case "Station face": renderer.sharedMaterial = white; break;
                    case "Cross vertical": case "Cross horizontal": renderer.sharedMaterial = green; break;
                    case "Dispatch handset": renderer.sharedMaterial = phone; break;
                }
            }
            var handset = console.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Dispatch handset");
            if (handset)
            {
                Box(handset.parent, "Handset receiver", 0, .105f, .02f, .30f, .045f, .07f, phone);
                Box(handset.parent, "Phone keypad", .04f, .087f, -.06f, .12f, .004f, .07f, Paint("Phone keypad", new Color(.55f, .57f, .58f), .3f));
            }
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

        // Hide direct-child boxes of an area whose centre lies inside a footprint (colliders stay).
        static void HideWithin(Transform area, Vector3 centre, Vector3 half)
        {
            foreach (Transform child in area)
            {
                var renderer = child.GetComponent<MeshRenderer>();
                if (!renderer || child.GetComponent<Station>()) continue;
                var d = child.localPosition - centre;
                if (Mathf.Abs(d.x) <= half.x && Mathf.Abs(d.y) <= half.y && Mathf.Abs(d.z) <= half.z) renderer.enabled = false;
            }
        }

        // A painted line on the floor between two points.
        static void FloorLine(Transform area, Material paint, float x1, float z1, float x2, float z2, float width = .06f)
        {
            var from = new Vector3(x1, 0, z1);
            var to = new Vector3(x2, 0, z2);
            var line = Box(area, "Safety floor marking", (x1 + x2) / 2, .002f, (z1 + z2) / 2, width, .004f, (to - from).magnitude + width, paint);
            line.localRotation = Quaternion.LookRotation(to - from);
        }

        static void FloorRect(Transform area, Material paint, float x1, float z1, float x2, float z2)
        {
            FloorLine(area, paint, x1, z1, x2, z1);
            FloorLine(area, paint, x2, z1, x2, z2);
            FloorLine(area, paint, x2, z2, x1, z2);
            FloorLine(area, paint, x1, z2, x1, z1);
        }

        static void DressHub(Transform hub)
        {
            // Clinical finishes: speckled sheet vinyl with a coved skirting, painted walls with a
            // wall-protection rail and a suspended ceiling with recessed LED panels.
            Floor(hub, HospitalVinyl());
            Walls(hub, Paint("Hub wall paint", new Color(.86f, .87f, .86f), .2f),
                Paint("Hub door wall paint", new Color(.33f, .45f, .52f), .22f));
            Retexture(hub, "Ceiling", CeilingTiles());
            var skirting = Paint("Coved vinyl skirting", new Color(.47f, .49f, .50f), .5f);
            var rail = Paint("Wall protection rail", new Color(.63f, .69f, .72f), .45f);
            foreach (var board in hub.Cast<Transform>().Where(t => t.name == "Baseboard").ToList())
            {
                board.GetComponent<MeshRenderer>().sharedMaterial = skirting;
                var p = board.localPosition;
                var s = board.localScale;
                board.localPosition = new Vector3(p.x, .05f, p.z);
                board.localScale = new Vector3(s.x, .10f, s.z);
                // A 45° fillet where vinyl meets the skirting reads as the welded cove.
                bool alongX = s.x > s.z;
                float inward = (alongX ? -Mathf.Sign(p.z) : -Mathf.Sign(p.x)) * .03f;
                var cove = Box(hub, "Skirting cove", p.x + (alongX ? 0 : inward), 0, p.z + (alongX ? inward : 0),
                    alongX ? s.x : .035f, .035f, alongX ? .035f : s.z, skirting);
                cove.localRotation = alongX ? Quaternion.Euler(45, 0, 0) : Quaternion.Euler(0, 0, 45);
            }
            foreach (var band in hub.Cast<Transform>().Where(t => t.name == "Wall band").ToList())
            {
                band.name = "Wall protection rail";
                band.GetComponent<MeshRenderer>().sharedMaterial = rail;
                var p = band.localPosition;
                band.localPosition = new Vector3(Mathf.Sign(p.x) * (10 - .1f - .025f), .95f, p.z);
                band.localScale = new Vector3(.05f, .14f, band.localScale.z);
            }
            Box(hub, "Wall protection rail", 0, .95f, -(7 - .1f - .025f), 19.6f, .14f, .05f, rail);

            // Waiting area: linked beam seating over the original seat footprints and colliders.
            foreach (var seat in hub.Cast<Transform>().Where(t => t.name == "Waiting seat").ToList()) HideGroup(seat);
            BeamSeating(hub, new Vector3(6.28f, 0, .32f), 3);
            Prop(hub, "side_table_tall_01", new Vector3(7.62f, 0, .45f), 0, .55f);
            Prop(hub, "potted_plant_04", new Vector3(7.62f, .55f, .45f), 20);

            // Reception: laptop, paperwork and first-aid case on the desk; wheelchair parked by the wall.
            Prop(hub, "classic_laptop", new Vector3(-5.05f, 1.04f, -.92f), 180, .25f);
            Prop(hub, "binder_notebook", new Vector3(-4.55f, 1.04f, -1.25f), 12);
            Prop(hub, "medical_box", new Vector3(-7.05f, 1.04f, -1.3f), 8);
            Prop(hub, "wheelchair_01", new Vector3(-8.7f, 0, -4.9f), 35);

            // Corners, safety equipment and the clock.
            Prop(hub, "potted_plant_01", new Vector3(-9.45f, 0, 5.35f), 0);
            Prop(hub, "potted_plant_01", new Vector3(9.45f, 0, 5.35f), 90);
            Prop(hub, "potted_plant_02", new Vector3(-9.1f, 0, -6.1f), 40, 1.0f);
            Prop(hub, "korean_fire_extinguisher_01", new Vector3(9.78f, 0, -1.9f), 90);
            Prop(hub, "fire_alarm", new Vector3(9.97f, 1.45f, -1.9f), 90);
            Prop(hub, "wall_clock", new Vector3(-9.96f, 2.25f, -2.6f), -90);
        }

        // Chrome-framed linked seating with vinyl seats, facing local -Z.
        static void BeamSeating(Transform area, Vector3 centre, int seats)
        {
            var frame = Paint("Beam seating frame", new Color(.70f, .72f, .74f), .75f, .8f);
            var upholstery = Paint("Beam seating vinyl", new Color(.20f, .36f, .40f), .35f);
            var group = Node(area, "Beam seating", centre);
            float pitch = .64f, span = pitch * seats;
            Box(group, "Seating beam", 0, .36f, .02f, span + .12f, .05f, .08f, frame);
            foreach (float x in new[] { -span / 2 + .12f, span / 2 - .12f })
            {
                Box(group, "Seating leg", x, .18f, .02f, .05f, .36f, .05f, frame);
                Box(group, "Seating foot", x, .015f, .02f, .07f, .03f, .52f, frame);
            }
            for (int i = 0; i < seats; i++)
            {
                float x = -span / 2 + pitch * (i + .5f);
                Box(group, "Seat pan", x, .44f, -.03f, .54f, .06f, .48f, upholstery);
                var back = Box(group, "Seat back", x, .73f, .22f, .54f, .44f, .05f, upholstery);
                back.localRotation = Quaternion.Euler(-9, 0, 0);
                Box(group, "Seat bracket", x, .40f, .02f, .06f, .06f, .30f, frame);
            }
            for (int i = 0; i <= seats; i++)
            {
                float x = -span / 2 + pitch * i;
                Box(group, "Armrest", x, .64f, -.02f, .045f, .03f, .42f, frame);
                Box(group, "Armrest post", x, .53f, .0f, .035f, .2f, .035f, frame);
            }
        }

        // 1200 x 600 LED panels recessed into the tile grid, with their lights moved to match.
        static void HubCeiling(Transform hub)
        {
            var trim = Paint("LED panel trim", new Color(.92f, .93f, .93f), .4f);
            var lights = hub.GetComponentsInChildren<Light>(true).Where(l => l.name == "Ceiling light").ToList();
            foreach (var diffuser in hub.Cast<Transform>().Where(t => t.name == "Diffuser").ToList())
            {
                var old = diffuser.localPosition;
                var at = new Vector3(Mathf.Round(old.x / .6f) * .6f, 0, Mathf.Floor(old.z / .6f) * .6f + .3f);
                diffuser.localPosition = new Vector3(at.x, 3.262f, at.z);
                diffuser.localScale = new Vector3(1.17f, .012f, .57f);
                var light = lights.FirstOrDefault(l => Mathf.Abs(l.transform.localPosition.x - old.x) < .05f &&
                                                       Mathf.Abs(l.transform.localPosition.z - old.z) < .05f);
                if (light) light.transform.localPosition = new Vector3(at.x, 3.2f, at.z);
                Box(hub, "LED panel trim", at.x, 3.266f, at.z, 1.21f, .01f, .61f, trim);
            }
            foreach (var well in hub.Cast<Transform>().Where(t => t.name == "Recessed light well").ToList())
                Object.DestroyImmediate(well.gameObject);
        }

        static void DressKitchen(Transform r)
        {
            Floor(r, Surfacing("marble_01", 2.4f, new Color(1.04f, 1.04f, 1.03f), .9f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.05f, 1.03f, .99f), .4f, " kitchen"),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.55f, .72f, .70f), .5f, " kitchen feature"));
            var granite = Surfacing("granite_tile", .9f, new Color(1.15f, 1.15f, 1.15f), 1);
            Retexture(r, "Pale worktop", granite);
            Retexture(r, "Island worktop", granite);
            Retexture(r, "Ceramic tile backsplash", Surfacing("long_white_tiles", .8f, new Color(1.05f, 1.05f, 1.05f), 1));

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
            Hide(r, "Hanging kitchen utensil");
            KitchenIsland(r, granite);
        }

        // The island becomes fitted kitchen joinery with a real recessed stainless sink: the
        // worktop is cut around the bowl, which has walls, a floor and a drain. The original
        // boxes keep their colliders.
        static void KitchenIsland(Transform r, Material worktop)
        {
            Hide(r, "Island front", "Island worktop", "Sink basin", "Basin recess");
            var ivory = Paint("Kitchen island joinery", new Color(.88f, .85f, .78f), .38f);
            var plinth = Paint("Kitchen plinth", new Color(.16f, .16f, .17f), .3f);
            var steel = Paint("Brushed stainless sink", new Color(.80f, .82f, .83f), .66f, .85f);
            var drain = Paint("Sink drain", new Color(.25f, .26f, .27f), .5f, .9f);
            const float left = -1.53f, right = .13f, front = .33f, back = 1.31f;
            const float ox1 = -.58f, ox2 = .07f, oz1 = .52f, oz2 = .98f, bowl = .90f, top = 1.112f;
            // Carcass below the bowl, plinth and two doors on the walk-up face.
            Box(r, "Island carcass", -.70f, .48f, .82f, 1.55f, .80f, .88f, ivory);
            Box(r, "Island plinth", -.70f, .04f, .84f, 1.47f, .08f, .80f, plinth);
            foreach (float x in new[] { -1.09f, -.31f })
            {
                // Doors stop below the sink station plaque mounted on the island face.
                Box(r, "Island door", x, .44f, .372f, .74f, .64f, .018f, ivory);
                Box(r, "Island door pull", x + (x < -.7f ? .30f : -.30f), .62f, .356f, .022f, .18f, .025f, metal);
            }
            // Carcass sides above the bowl and the worktop, both cut around the opening.
            void Ring(string name, float y, float h, Material m, float l, float rr, float f, float b)
            {
                Box(r, name, (l + ox1) / 2, y, (f + b) / 2, ox1 - l, h, b - f, m);
                Box(r, name, (ox2 + rr) / 2, y, (f + b) / 2, rr - ox2, h, b - f, m);
                Box(r, name, (ox1 + ox2) / 2, y, (f + oz1) / 2, ox2 - ox1, h, oz1 - f, m);
                Box(r, name, (ox1 + ox2) / 2, y, (oz2 + b) / 2, ox2 - ox1, h, b - oz2, m);
            }
            Ring("Island carcass", .946f, .132f, ivory, -1.475f, .075f, .38f, 1.26f);
            Ring("Island worktop slab", 1.062f, .10f, worktop, left, right, front, back);
            float w = ox2 - ox1, d = oz2 - oz1, cx = (ox1 + ox2) / 2, cz = (oz1 + oz2) / 2, depth = top - bowl;
            Box(r, "Sink bowl floor", cx, bowl, cz, w, .01f, d, steel);
            Box(r, "Sink bowl wall", ox1 + .005f, bowl + depth / 2, cz, .01f, depth, d, steel);
            Box(r, "Sink bowl wall", ox2 - .005f, bowl + depth / 2, cz, .01f, depth, d, steel);
            Box(r, "Sink bowl wall", cx, bowl + depth / 2, oz1 + .005f, w, depth, .01f, steel);
            Box(r, "Sink bowl wall", cx, bowl + depth / 2, oz2 - .005f, w, depth, .01f, steel);
            Shape(r, "Sink drain", SinkDrain, new Vector3(.075f, .002f, .075f), drain, PrimitiveType.Cylinder);
            Box(r, "Sink rim", ox1 - .012f, top + .002f, cz, .024f, .004f, d + .048f, steel);
            Box(r, "Sink rim", ox2 + .012f, top + .002f, cz, .024f, .004f, d + .048f, steel);
            Box(r, "Sink rim", cx, top + .002f, oz1 - .012f, w, .004f, .024f, steel);
            Box(r, "Sink rim", cx, top + .002f, oz2 + .012f, w, .004f, .024f, steel);
        }

        static void DressWorkshop(Transform r)
        {
            // Sealed grey concrete, painted blockwork and yellow safety markings around the machines.
            Floor(r, Surfacing("painted_concrete_02", 3.0f, new Color(1.45f, 1.47f, 1.50f), 1));
            Walls(r, PaintedBlock("Painted block light grey", new Color(.66f, .67f, .68f)),
                PaintedBlock("Painted block blue grey", new Color(.48f, .55f, .60f)));
            Retexture(r, "Ceiling", CeilingTiles());
            var yellow = Paint("Safety yellow floor paint", new Color(.92f, .72f, .06f), .45f);
            FloorRect(r, yellow, -5.92f, 1.88f, -3.52f, 3.42f);   // motor bay keep-clear zone
            FloorRect(r, yellow, -5.95f, -.62f, -4.95f, .72f);    // drill press keep-clear zone
            FloorLine(r, yellow, -2.30f, -5.45f, -2.30f, 3.95f);  // walkway edge
            FloorLine(r, yellow, -2.30f, 3.95f, 3.60f, 3.95f);    // bench approach line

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
                Fill(r, "Workbench pendant light", new Vector3(x, 2.25f, 4.2f), new Color(1, .88f, .70f), .9f, 3.6f);
            }
            Solid(Prop(r, "metal_tool_chest", new Vector3(5.78f, 0, 2.25f), 90));
            Solid(Prop(r, "steel_frame_shelves_02", new Vector3(5.74f, 0, -3.75f), 90));
            Prop(r, "cardboard_box_01", new Vector3(5.72f, .02f, -3.75f), 90, .30f);
            Prop(r, "plastic_crate_02", new Vector3(5.70f, .82f, -3.75f), 90, .22f);
            Prop(r, "cardboard_box_01", new Vector3(5.72f, 1.55f, -3.70f), 80, .26f);
            Prop(r, "old_drill_press", new Vector3(-5.62f, 0, .05f), -90);
            Prop(r, "industrial_wall_lamp", new Vector3(-5.97f, 2.05f, 2.65f), -90);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(-5.78f, 0, -2.6f), -90);
            FirstAidCabinet(r, new Vector3(6.0f, 1.45f, .35f), 90);

            // Perforated hardboard with real hand tools in place of the box-built pegboard tools.
            Retexture(r, "Tool pegboard", Pegboard());
            foreach (var t in r.Cast<Transform>().Where(t => t.name.StartsWith("Pegboard tool ")).ToList()) HideGroup(t);
            Hide(r, "Steel hook");
            Prop(r, "cross_pein_hammer", new Vector3(-2.4f, 1.62f, 5.34f), 0);
            Prop(r, "adjustable_wrench", new Vector3(-1.6f, 1.66f, 5.35f), 0);
            Prop(r, "pliers", new Vector3(-.9f, 1.70f, 5.35f), 0);
            Prop(r, "measuring_tape_01", new Vector3(-.2f, 1.80f, 5.33f), 0);
            Prop(r, "adjustable_wrench", new Vector3(.5f, 1.66f, 5.35f), 0, .20f);
            Prop(r, "pliers", new Vector3(1.1f, 1.72f, 5.35f), 0, .15f);
            Prop(r, "cross_pein_hammer", new Vector3(1.9f, 1.62f, 5.34f), 0, .26f);
            // Coloured parts bins become a second steel shelving unit with stock on it.
            Hide(r, "Parts bin");
            Solid(Prop(r, "steel_frame_shelves_02", new Vector3(4.32f, 0, 4.95f), 0));
            Prop(r, "plastic_crate_02", new Vector3(4.32f, .05f, 4.95f), 0, .25f);
            Prop(r, "cardboard_box_01", new Vector3(4.25f, .78f, 4.95f), 10, .30f);
            Prop(r, "metal_toolbox", new Vector3(4.35f, 1.52f, 4.95f), 0);
        }

        static void DressRestaurant(Transform r)
        {
            Floor(r, Surfacing("herringbone_parquet", 1.5f, null, .45f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.06f, 1.0f, .92f), .4f, " restaurant"),
                Surfacing("painted_brick", 1.8f, new Color(1f, .97f, .95f), .5f));

            // Painted timber dining chairs over the existing box chairs (colliders kept), including the movable obstruction.
            foreach (var chair in r.Cast<Transform>().Where(t => t.name is "Chair at table" or "Chair facing table" or
                         "Chair obstructing rear access").ToList())
            {
                HideGroup(chair);
                Prop(chair, "painted_wooden_chair_01", Vector3.zero, 0);
            }
            // Plates, pastries and a bottle of water on every table.
            Hide(r, "Plate", "Bread roll");
            foreach (var spot in new[] { new Vector3(-3.72f, 0, .68f), new Vector3(3.74f, 0, .68f), new Vector3(-3.72f, 0, 2.95f), new Vector3(3.74f, 0, 2.95f) })
            {
                Prop(r, "carved_wooden_plate", spot + Vector3.up * .903f, 0, .03f);
                Prop(r, "croissant", spot + new Vector3(0, .93f, 0), 30 + spot.x * 10);
                WaterBottle(r, spot + new Vector3(.46f, .87f, .20f));
                WaterBottle(r, spot + new Vector3(-.46f, .87f, -.20f));
            }
            // Counter: tea service, water, bread and fruit beside the till.
            const float bar = 1.22f;
            Box(r, "Serving tray", -3.25f, bar + .008f, 4.72f, 1.0f, .016f, .56f, Paint("Brass serving tray", new Color(.72f, .56f, .30f), .7f, .9f));
            Prop(r, "tea_set_01", new Vector3(-3.25f, bar + .016f, 4.72f), 0, .17f);
            Prop(r, "carved_wooden_plate", new Vector3(-1.4f, bar, 4.62f), 0);
            Prop(r, "hamburger_buns", new Vector3(-1.4f, bar + .03f, 4.62f), 10);
            Prop(r, "wooden_bowl_01", new Vector3(-.3f, bar, 4.66f), 0);
            Prop(r, "lemon", new Vector3(-.33f, bar + .02f, 4.64f), 0);
            Prop(r, "lemon", new Vector3(-.24f, bar + .02f, 4.70f), 90);
            Prop(r, "jug_01", new Vector3(.75f, bar, 4.70f), -20);
            for (int i = 0; i < 4; i++) WaterBottle(r, new Vector3(1.32f + i * .09f, bar, 4.86f));
            Prop(r, "CashRegister_01", new Vector3(2.55f, bar, 4.72f), 0, .36f);
            Prop(r, "bar_chair_round_01", new Vector3(-1.75f, 0, 3.78f), 0);
            Prop(r, "bar_chair_round_01", new Vector3(-.75f, 0, 3.78f), 25);

            // Pendants become real lamps with a warm glow under each.
            Hide(r, "Pendant cable", "Pendant shade", "Pendant reflector");
            // One pendant over each dining table, clear of the room sign on the back wall.
            foreach (var spot in new[] { new Vector3(-3.72f, 0, .68f), new Vector3(3.74f, 0, .68f), new Vector3(-3.72f, 0, 2.95f), new Vector3(3.74f, 0, 2.95f) })
            {
                Prop(r, "modern_ceiling_lamp_01", new Vector3(spot.x, 3.27f - .95f, spot.z), 0);
                Fill(r, "Pendant glow", new Vector3(spot.x, 2.2f, spot.z), new Color(1, .80f, .58f), .8f, 3.5f);
            }
            Prop(r, "potted_plant_02", new Vector3(5.35f, 0, 5.0f), 0);
            Prop(r, "potted_plant_02", new Vector3(-5.4f, 0, -2.9f), 60);
            Prop(r, "hanging_picture_frame_02", new Vector3(-5.98f, 1.25f, 1.8f), -90, .75f);
            Prop(r, "hanging_picture_frame_02", new Vector3(5.98f, 1.25f, 1.8f), 90, .75f);
            Prop(r, "wall_clock", new Vector3(4.9f, 2.0f, 5.58f), 0);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(5.78f, 0, -2.6f), 90);
        }

        // A 500 ml still-water bottle: clear blue PET body, white cap and a printed label band.
        static void WaterBottle(Transform area, Vector3 at)
        {
            var pet = Paint("Water bottle PET", new Color(.62f, .82f, .95f), .9f);
            Transparent(pet, .45f);
            var cap = Paint("Water bottle cap", new Color(.92f, .94f, .96f), .4f);
            var label = Paint("Water bottle label", new Color(.20f, .50f, .78f), .3f);
            var bottle = Node(area, "Water bottle", at);
            Shape(bottle, "Bottle body", new Vector3(0, .085f, 0), new Vector3(.064f, .085f, .064f), pet, PrimitiveType.Cylinder);
            Shape(bottle, "Bottle shoulder", new Vector3(0, .175f, 0), new Vector3(.064f, .04f, .064f), pet, PrimitiveType.Sphere);
            Shape(bottle, "Bottle neck", new Vector3(0, .197f, 0), new Vector3(.028f, .012f, .028f), pet, PrimitiveType.Cylinder);
            Shape(bottle, "Bottle cap", new Vector3(0, .213f, 0), new Vector3(.032f, .009f, .032f), cap, PrimitiveType.Cylinder);
            Shape(bottle, "Bottle label", new Vector3(0, .09f, 0), new Vector3(.066f, .03f, .066f), label, PrimitiveType.Cylinder);
        }

        // Wall-mounted first-aid cabinet: white body, green door panel with a white cross (ISO 7010 E003). Faces local -Z.
        static void FirstAidCabinet(Transform area, Vector3 at, float yaw)
        {
            var white = Paint("First aid cabinet body", new Color(.90f, .91f, .90f), .45f);
            var green = Paint("First aid green", new Color(.0f, .50f, .30f), .35f);
            var cabinet = Node(area, "Wall-mounted first aid cabinet", at);
            cabinet.localRotation = Quaternion.Euler(0, yaw, 0);
            Box(cabinet, "Cabinet body", 0, 0, -.06f, .40f, .34f, .12f, white);
            Box(cabinet, "Green door panel", 0, 0, -.121f, .32f, .26f, .004f, green);
            Box(cabinet, "Cross vertical", 0, 0, -.124f, .055f, .17f, .004f, white);
            Box(cabinet, "Cross horizontal", 0, 0, -.124f, .17f, .055f, .004f, white);
            Box(cabinet, "Cabinet latch", .17f, 0, -.125f, .015f, .06f, .01f, metal);
        }

        static void DressLiving(Transform r)
        {
            Floor(r, Surfacing("laminate_floor_02", 1.6f, null, .6f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.06f, 1.0f, .92f), .4f, " living"),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.62f, .70f, .60f), .5f, " living feature"));
            Retexture(r, "Woven rug", AreaRug());
            Retexture(r, "Display glass", Paint("Television screen off", new Color(.025f, .03f, .035f), .9f));

            // The box sofa becomes a real sofa; its collider shrinks to the new footprint.
            Hide(r, "Sofa back", "Seat cushion", "Sofa arm", "Woven sofa cushion", "Living-room timber frame", "Textile wall art");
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
            Prop(r, "fancy_picture_frame_01", new Vector3(-.55f, 1.30f, 5.585f), 0, .62f);
            Prop(r, "ceiling_fan", new Vector3(0, 3.27f - .52f, 1.6f), 0);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(5.78f, 0, -2.6f), 90);
        }

        static void DressGym(Transform r)
        {
            // Dark rubber tiles, a mirror wall, a dumbbell rack and the AED/first-aid point on the side wall.
            Floor(r, Surfacing("rubber_tiles", 1.0f, new Color(1.25f, 1.25f, 1.25f), .6f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.0f, 1.03f, 1.06f), .4f, " gym"),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.40f, .55f, .72f), .5f, " gym feature"));
            Retexture(r, "Ceiling", CeilingTiles());

            // Mirror wall in place of the padded panel.
            var mirror = Paint("Gym wall mirror", new Color(.90f, .92f, .93f), .97f, 1);
            var trim = Paint("Mirror aluminium trim", new Color(.72f, .74f, .76f), .6f, .8f);
            foreach (var pad in r.Cast<Transform>().Where(t => t.name == "Padded back wall").ToList())
            {
                pad.GetComponent<MeshRenderer>().sharedMaterial = mirror;
                pad.localScale = new Vector3(pad.localScale.x, pad.localScale.y, .02f);
                pad.localPosition = new Vector3(pad.localPosition.x, pad.localPosition.y, 5.585f);
                float w = pad.localScale.x, h = pad.localScale.y, x = pad.localPosition.x, y = pad.localPosition.y;
                Box(r, "Mirror trim", x, y + h / 2, 5.58f, w + .04f, .025f, .03f, trim);
                Box(r, "Mirror trim", x, y - h / 2, 5.58f, w + .04f, .025f, .03f, trim);
                for (int i = 0; i <= 4; i++)
                    Box(r, "Mirror joint", x - w / 2 + w * i / 4, y, 5.578f, .02f, h, .03f, trim);
            }

            // Dumbbell rack replaces the box shelf (its collider stays as the rack footprint).
            HideWithin(r, new Vector3(4.2f, .6f, 4.42f), new Vector3(1.35f, .7f, .45f));
            DumbbellRack(r, new Vector3(4.2f, 0, 4.42f));

            Prop(r, "painted_wooden_bench", new Vector3(-5.72f, 0, -1.2f), -90);
            Prop(r, "wall_clock", new Vector3(5.0f, 2.1f, 5.58f), 0);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(-5.78f, 0, 3.7f), -90);

            // AED location sign and first-aid cabinet on the side wall nearest the AED.
            var sign = Shape(r, "AED location sign", new Vector3(5.995f, 2.05f, 1.06f), new Vector3(.32f, .32f, 1), AedSign(), PrimitiveType.Quad);
            sign.localRotation = Quaternion.Euler(0, 90, 0);
            FirstAidCabinet(r, new Vector3(6.0f, 1.30f, 1.06f), 90);
        }

        // Two-tier sloped rack with ten pairs of rubber dumbbells, front facing local -Z.
        static void DumbbellRack(Transform area, Vector3 at)
        {
            var steel = Paint("Rack powder coat", new Color(.13f, .14f, .15f), .45f, .3f);
            var chrome = Paint("Dumbbell chrome", new Color(.80f, .81f, .82f), .85f, 1);
            var rubber = Paint("Dumbbell rubber", new Color(.07f, .07f, .075f), .35f);
            var rack = Node(area, "Dumbbell rack", at);
            float width = 2.3f;
            foreach (float x in new[] { -width / 2, width / 2 })
            {
                Box(rack, "Rack end frame", x, .45f, .05f, .06f, .9f, .06f, steel);
                Box(rack, "Rack end frame", x, .30f, -.22f, .06f, .6f, .06f, steel);
                Box(rack, "Rack foot", x, .02f, -.06f, .08f, .04f, .62f, steel);
            }
            (float y, float z)[] tiers = { (.58f, -.18f), (.88f, .08f) };
            for (int t = 0; t < 2; t++)
            {
                var tier = Node(rack, "Rack tier", new Vector3(0, tiers[t].y, tiers[t].z));
                tier.localRotation = Quaternion.Euler(-12, 0, 0);
                Box(tier, "Tier rail front", 0, 0, -.11f, width, .035f, .035f, steel);
                Box(tier, "Tier rail back", 0, 0, .11f, width, .035f, .035f, steel);
                int count = t == 0 ? 8 : 10;
                for (int i = 0; i < count; i++)
                {
                    float x = -width / 2 + .16f + i * (width - .32f) / (count - 1);
                    float weight = t == 0 ? 12 + i * 2 : 2 + i;
                    float radius = .045f + weight * .0016f, head = .045f + weight * .0025f;
                    var bell = Node(tier, "Dumbbell", new Vector3(x, .02f + radius, 0));
                    var grip = Shape(bell, "Dumbbell handle", Vector3.zero, new Vector3(.032f, .075f, .032f), chrome, PrimitiveType.Cylinder);
                    grip.localRotation = Quaternion.Euler(90, 0, 0);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var h = Shape(bell, "Dumbbell head", new Vector3(0, 0, side * (.075f + head / 2)),
                            new Vector3(radius * 2, head / 2, radius * 2), rubber, PrimitiveType.Cylinder);
                        h.localRotation = Quaternion.Euler(90, 0, 0);
                    }
                }
            }
        }
    }
}
