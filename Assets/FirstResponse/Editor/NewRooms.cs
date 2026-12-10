using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    // Rooms 6 and 7: an electric shock in a home laundry and anaphylaxis in an office break room.
    // Gameplay stations sit on body landmarks; the props around them are built here and dressed in
    // DressLaundry and DressBreakRoom.
    public static partial class GameBuilder
    {
        static void Laundry(Transform r, TrainingGame game)
        {
            var actor = game.casualties[5];
            var enamel = Paint("Appliance white enamel", new Color(.92f, .93f, .93f), .62f);
            var trim = Paint("Appliance trim grey", new Color(.56f, .58f, .60f), .5f, .3f);
            var rim = Paint("Appliance door rim", new Color(.10f, .11f, .12f), .7f);
            var porthole = Paint("Appliance door glass", new Color(.55f, .66f, .74f), .95f);
            Transparent(porthole, .42f);
            var led = Mat("Appliance indicator lit", 0x48ff7a, 0, "Unlit/Color");
            var warning = Mat("Appliance fault indicator", 0xff4a32, 0, "Unlit/Color");

            // Faulty front-loading washer beside a tumble dryer on the back wall, with a leak in front.
            var washer = Appliance(r, "Faulty washing machine", Spot(.15f, 0, 5.26f), enamel, trim, rim, porthole);
            var indicators = new List<Renderer>
            {
                Box(washer, "Power indicator", -.20f, .80f, -.305f, .014f, .014f, .006f, led).GetComponent<Renderer>(),
                Box(washer, "Fault indicator", -.17f, .80f, -.305f, .014f, .014f, .006f, warning).GetComponent<Renderer>()
            };
            Appliance(r, "Tumble dryer", Spot(.80f, 0, 5.26f), enamel, trim, rim, porthole);
            var spill = Paint("Leaked water", new Color(.18f, .20f, .22f), 1f);
            Transparent(spill, .16f);
            Shape(r, "Water leak on floor", Spot(.2f, .003f, 4.55f), Size(1.05f, .003f, .62f), spill, PrimitiveType.Sphere);

            // Damaged extension lead between the wall socket and the washer, running past the casualty's hand.
            var cable = Paint("Extension lead insulation", new Color(.88f, .88f, .86f), .35f);
            var copper = Paint("Exposed copper conductor", new Color(.78f, .45f, .25f), .75f, 1);
            var scorch = Paint("Scorch mark", new Color(.07f, .06f, .05f), .1f);
            Vector3 hand = r.InverseTransformPoint(actor.injuryContact.position);
            Vector3 body = r.InverseTransformPoint(actor.transform.position);
            float side = Mathf.Sign(hand.x - body.x);
            var block = new Vector3(hand.x + side * .30f, .025f, hand.z + .05f);
            Box(r, "Socket plate", -1.05f, .32f, 5.585f, .15f, .09f, .015f, enamel);
            Box(r, "Socket plug", -1.05f, .32f, 5.56f, .05f, .06f, .04f, enamel);
            TubeMesh(r, "Laundry extension lead", new[]
            {
                Spot(-1.05f, .32f, 5.53f), Spot(-1.05f, .02f, 5.45f), Spot(-.8f, .012f, 4.9f), Spot(block.x - side * .05f, .012f, 4.1f),
                Spot(block.x + side * .02f, .012f, block.z + .55f), block + Spot(0, -.01f, .09f)
            }, .0045f, cable);
            TubeMesh(r, "Laundry appliance lead", new[]
            {
                block + Spot(-side * .02f, -.01f, .09f), Spot(block.x - side * .2f, .012f, block.z + .7f), Spot(.45f, .012f, 4.75f),
                Spot(.45f, .02f, 5.5f), Spot(.30f, .35f, 5.58f)
            }, .0045f, cable);
            Box(r, "Extension socket block", block.x, block.y, block.z, .26f, .04f, .08f, enamel);
            for (int i = 0; i < 3; i++) Box(r, "Socket outlet", block.x - .08f + i * .08f, block.y + .021f, block.z, .045f, .004f, .045f, trim);
            // Where the outer sheath is split the conductors show, with a scorch mark on the floor.
            Vector3 damage = new(block.x + side * .02f, .014f, block.z + .30f);
            Shape(r, "Split cable sheath", damage, Size(.03f, .012f, .05f), scorch, PrimitiveType.Sphere);
            for (int i = -1; i <= 1; i += 2)
                Box(r, "Exposed conductor", damage.x + i * .006f, .02f, damage.z, .004f, .004f, .045f, copper);
            Shape(r, "Floor scorch", Spot(damage.x, .002f, damage.z), Size(.16f, .002f, .12f), scorch, PrimitiveType.Sphere);

            // Consumer unit on the side wall, by the entrance: the main switch isolates the supply.
            var unit = StationAt(r, "isolate", Spot(-5.92f, 1.72f, -1.05f), StationKind.Action, Size(.52f, .44f, .18f));
            unit.transform.localRotation = Quaternion.Euler(0, -90, 0);
            Box(unit.transform, "Consumer unit enclosure", 0, 0, .02f, .48f, .32f, .11f, enamel);
            Box(unit.transform, "Breaker rail cover", 0, -.01f, -.04f, .42f, .12f, .012f, trim);
            for (int i = 0; i < 8; i++)
                Box(unit.transform, "Circuit breaker", -.17f + i * .036f, -.01f, -.05f, .026f, .07f, .02f, enamel);
            var main = Node(unit.transform, "Main switch", Spot(.17f, -.01f, -.055f));
            Box(main, "Main switch lever", 0, .022f, -.012f, .05f, .045f, .016f, Paint("Main switch red", new Color(.75f, .10f, .08f), .5f));
            Box(unit.transform, "Main switch housing", .17f, -.01f, -.048f, .07f, .09f, .02f, enamel);
            Box(unit.transform, "Electrical hazard label", -.12f, .11f, -.04f, .09f, .06f, .004f, Paint("Hazard yellow", new Color(.95f, .78f, .05f), .4f));
            Box(unit.transform, "Isolation instruction plaque", 0, .31f, -.01f, .66f, .14f, .012f, navy);
            Sign(unit.transform, "isolate", Spot(0, .31f, -.022f), .0085f);

            var supply = Node(r, "Mains supply", Vector3.zero).gameObject.AddComponent<PowerIsolation>();
            supply.mainSwitch = main;
            supply.indicators = indicators.ToArray();
            supply.hum = Spatial(washer, 6, .42f);
            var arcNode = Node(r, "Arc at damaged lead", damage + Vector3.up * .01f);
            supply.arc = arcNode.gameObject.AddComponent<ParticleSystem>();
            var arcMain = supply.arc.main;
            arcMain.playOnAwake = false;
            arcMain.startLifetime = .22f;
            arcMain.startSpeed = 1.4f;
            arcMain.startSize = .010f;
            arcMain.gravityModifier = 1.1f;
            arcMain.startColor = new Color(1, .92f, .62f);
            var arcEmission = supply.arc.emission;
            arcEmission.rateOverTime = 0;
            var arcShape = supply.arc.shape;
            arcShape.shapeType = ParticleSystemShapeType.Hemisphere;
            arcShape.radius = .01f;
            var arcRenderer = supply.arc.GetComponent<ParticleSystemRenderer>();
            arcRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            arcRenderer.lengthScale = 3;
            arcRenderer.sharedMaterial = Mat("Electrical spark", 0xfff0c0, 0, "Unlit/Color");
            supply.crackle = Spatial(arcNode, 7, .6f);

            // Casualty landmarks: shoulder (response), chest (breathing, later monitoring) and the burnt hand.
            AnatomyStation(r, "response", actor.shoulderContact, StationKind.Action, Size(.15f, .17f, .16f));
            AnatomyStation(r, "breathing", actor.breathingContact, StationKind.Choice, Size(.21f, .19f, .16f));
            AnatomyStation(r, "monitor", actor.breathingContact, StationKind.Action, Size(.21f, .19f, .16f)).gameObject.SetActive(false);
            AnatomyStation(r, "inspect", actor.injuryContact, StationKind.Choice, Size(.17f, .15f, .17f));
            var rinse = AnatomyStation(r, "rinse", actor.injuryContact, StationKind.Hold, Size(.17f, .15f, .17f));
            rinse.seconds = 10;
            rinse.gameObject.SetActive(false);
            AnatomyStation(r, "cover", actor.injuryContact, StationKind.Action, Size(.17f, .15f, .17f)).gameObject.SetActive(false);

            // First-aid table with the non-adherent covering.
            Table(r, Spot(-2.05f, 0, .35f), .9f, .55f, warmWood, .78f);
            var pack = StationAt(r, "coverpack", Spot(-2.15f, .87f, .30f), StationKind.Supply, Size(.32f, .11f, .22f));
            Equipment(pack, paper, teal);

            // A jug of clean, cool water is poured over the hand while the rinse is held.
            var jug = actor.pourJug = Node(r, "Water jug pour", Vector3.zero);
            var clear = Paint("Jug clear plastic", new Color(.86f, .92f, .95f), .92f);
            Transparent(clear, .38f);
            var water = Paint("Jug water", new Color(.62f, .80f, .92f), .95f);
            Transparent(water, .45f);
            Shape(jug, "Jug body", Spot(0, .085f, 0), Size(.11f, .085f, .11f), clear, PrimitiveType.Cylinder);
            Shape(jug, "Jug water", Spot(0, .06f, 0), Size(.10f, .055f, .10f), water, PrimitiveType.Cylinder);
            Box(jug, "Jug spout", 0, .165f, .055f, .04f, .02f, .03f, clear);
            Box(jug, "Jug handle", 0, .10f, -.07f, .016f, .11f, .02f, clear);
            JugHand(jug, Spot(0, .10f, -.072f));
            var stream = Node(jug, "Poured water", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            stream.useWorldSpace = true;
            stream.positionCount = 3;
            stream.startWidth = .014f;
            stream.endWidth = .009f;
            stream.sharedMaterial = Fluid("Tap water", 0xb0ecff, .62f, false);
            actor.pourStream = stream;
            jug.gameObject.SetActive(false);
        }

        // A 600 mm front-loading appliance: enamel cabinet, control fascia with a dial and a round door. Faces -Z.
        static Transform Appliance(Transform r, string name, Vector3 at, Material enamel, Material trim, Material rim, Material glass)
        {
            var unit = Node(r, name, at);
            Box(unit, "Appliance cabinet", 0, .425f, 0, .60f, .85f, .60f, enamel, true);
            Box(unit, "Appliance worktop", 0, .855f, 0, .60f, .012f, .60f, trim);
            Box(unit, "Control fascia", 0, .79f, -.303f, .58f, .10f, .008f, enamel);
            Box(unit, "Detergent drawer", -.19f, .79f, -.31f, .17f, .07f, .01f, enamel);
            var dial = Shape(unit, "Programme dial", Spot(.14f, .79f, -.312f), Size(.06f, .012f, .06f), trim, PrimitiveType.Cylinder);
            dial.localEulerAngles = Spot(90, 0, 0);
            var ring = Shape(unit, "Door rim", Spot(0, .42f, -.31f), Size(.44f, .018f, .44f), rim, PrimitiveType.Cylinder);
            ring.localEulerAngles = Spot(90, 0, 0);
            var pane = Shape(unit, "Door glass", Spot(0, .42f, -.322f), Size(.32f, .01f, .32f), glass, PrimitiveType.Cylinder);
            pane.localEulerAngles = Spot(90, 0, 0);
            var drum = Shape(unit, "Drum interior", Spot(0, .42f, -.27f), Size(.34f, .01f, .34f), trim, PrimitiveType.Cylinder);
            drum.localEulerAngles = Spot(90, 0, 0);
            Box(unit, "Door handle", .20f, .42f, -.325f, .03f, .09f, .02f, trim);
            Box(unit, "Kick plate", 0, .04f, -.302f, .58f, .07f, .006f, trim);
            return unit;
        }

        static void BreakRoom(Transform r, TrainingGame game)
        {
            var actor = game.casualties[6];
            var fabric = Paint("Backpack fabric", new Color(.16f, .25f, .30f), .25f);
            var strap = Paint("Backpack webbing", new Color(.08f, .09f, .10f), .3f);

            // The table where the casualty ate a snack, with their bag on the next chair.
            Table(r, Spot(.95f, 0, 2.35f), 1.5f, .85f, warmWood, .76f);
            var bagChair = Node(r, "Chair with casualty's bag", Spot(-.25f, 0, 1.95f));
            bagChair.localEulerAngles = Spot(0, 70, 0);
            Seat(bagChair, Vector3.zero, navy);
            var bag = Node(r, "Casualty's backpack", Spot(-.25f, .50f, 1.95f));
            bag.localEulerAngles = Spot(0, 70, 0);
            Box(bag, "Backpack body", 0, .19f, 0, .32f, .38f, .17f, fabric, true);
            Box(bag, "Backpack front pocket", 0, .12f, -.095f, .26f, .18f, .04f, fabric);
            Box(bag, "Backpack top handle", 0, .40f, 0, .10f, .02f, .02f, strap);
            Box(bag, "Backpack zip", 0, .21f, -.117f, .22f, .008f, .004f, strap);
            foreach (int s in new[] { -1, 1 }) Box(bag, "Shoulder strap", s * .09f, .2f, .095f, .045f, .34f, .02f, strap);

            // The casualty's own adrenaline auto-injector, lying on top of the bag.
            var pen = StationAt(r, "injector", r.InverseTransformPoint(bag.TransformPoint(0, .405f, -.02f)), StationKind.Supply, Size(.19f, .05f, .06f));
            pen.transform.localRotation = bag.localRotation;
            pen.pickup = pen.gameObject.AddComponent<Rigidbody>();
            pen.pickup.mass = .05f;
            pen.pickup.interpolation = RigidbodyInterpolation.Interpolate;
            pen.pickup.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            AutoInjector(pen.transform, true, false, Quaternion.Euler(0, 0, 90));
            Sign(r, "injectorLabel", r.InverseTransformPoint(bag.TransformPoint(0, .60f, 0)), .011f).transform.localRotation = Quaternion.Euler(0, 160, 0);

            // Body landmarks: talk and look at the face, position, the thigh injection steps, then monitoring.
            StationAt(r, "inspect", ChairCasualty + Spot(0, 1.62f, -.24f), StationKind.Choice, Size(.30f, .22f, .20f));
            AnatomyStation(r, "position", actor.shoulderContact, StationKind.Action, Size(.15f, .17f, .16f));
            foreach (string key in new[] { "autoCap", "autoThigh", "autoHold", "autoTime" })
            {
                var step = AnatomyStation(r, key, actor.thighContact, key == "autoHold" ? StationKind.Hold : StationKind.Action, Size(.17f, .17f, .17f));
                if (key == "autoHold") step.seconds = 3;
                step.gameObject.SetActive(key == "autoCap");
            }
            AnatomyStation(r, "monitor", actor.breathingContact, StationKind.Action, Size(.21f, .19f, .16f));

            // The pen pressed against the outer thigh, then the used pen with its needle cover extended.
            var pressed = Node(actor.thighContact, "Auto-injector against the thigh", Vector3.zero);
            // The rig bones carry import scale: keep the pen at real size.
            pressed.localScale = Vector3.one / actor.thighContact.lossyScale.x;
            AutoInjector(pressed, false, false, Quaternion.identity);
            PenGripHand(pressed, .085f);
            actor.injectorAtThigh = pressed.gameObject;
            pressed.gameObject.SetActive(false);
            var used = Node(r, "Used auto-injector", ChairCasualty + Spot(-.42f, .02f, -.55f));
            AutoInjector(used, false, true, Quaternion.Euler(0, 30, 90));
            actor.usedInjector = used.gameObject;
            used.gameObject.SetActive(false);
        }

        // Adrenaline auto-injector trainer: grey-white barrel with a label window, orange needle end and blue safety cap.
        // The pen's axis runs along local +Y from the orange tip (y = 0) to the cap end.
        static void AutoInjector(Transform parent, bool capped, bool used, Quaternion turn)
        {
            var pen = Node(parent, "Auto-injector pen", Vector3.zero);
            pen.localRotation = turn;
            var barrel = Paint("Auto-injector barrel", new Color(.86f, .87f, .84f), .55f);
            var orange = Paint("Auto-injector orange tip", new Color(.96f, .45f, .08f), .45f);
            var blue = Paint("Auto-injector blue cap", new Color(.10f, .35f, .78f), .45f);
            var label = Paint("Auto-injector label", new Color(.95f, .74f, .12f), .35f);
            if (turn != Quaternion.identity) pen.localPosition = turn * Spot(0, -.075f, 0);
            Shape(pen, "Barrel", Spot(0, .075f, 0), Size(.024f, .055f, .024f), barrel, PrimitiveType.Cylinder);
            Shape(pen, "Label window", Spot(0, .085f, 0), Size(.0245f, .022f, .0245f), label, PrimitiveType.Cylinder);
            Shape(pen, "Orange needle end", Spot(0, used ? -.006f : .012f, 0), Size(.022f, used ? .026f : .012f, .022f), orange, PrimitiveType.Cylinder);
            var cap = Shape(pen, "Blue safety cap", Spot(0, .142f, 0), Size(.022f, .016f, .022f), blue, PrimitiveType.Cylinder);
            // The supply station toggles the cap by name on its own children.
            if (parent.GetComponent<Station>()) cap.SetParent(parent, true);
            cap.gameObject.SetActive(capped);
        }

        static void DressLaundry(Transform r)
        {
            // Practical speckled floor tiles, pale painted walls and a tiled splashback behind the machines.
            Floor(r, Surfacing("granite_tile", 1.1f, new Color(1.35f, 1.35f, 1.35f), .8f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.0f, 1.03f, 1.06f), .4f, " laundry"),
                Surfacing("plastered_wall", 2.2f, new Color(.80f, .88f, .95f), .4f, " laundry feature"));
            Retexture(r, "Ceiling", CeilingTiles());
            var tiles = Surfacing("long_white_tiles", .8f, new Color(1.05f, 1.05f, 1.05f), 1);
            Box(r, "Laundry splashback", -.30f, 1.20f, 5.585f, 3.6f, .70f, .02f, tiles);

            // Utility sink cabinet and wall shelf beside the machines.
            var white = Paint("Utility cabinet white", new Color(.90f, .90f, .88f), .4f);
            Cabinet(r, Spot(-1.55f, 0, 5.30f), 1.10f, .86f, white);
            Box(r, "Utility worktop", -1.55f, .885f, 5.27f, 1.16f, .04f, .62f, Paint("Laminate worktop grey", new Color(.42f, .44f, .45f), .45f), true);
            var steel = Paint("Utility sink steel", new Color(.74f, .76f, .77f), .7f, .9f);
            Box(r, "Utility sink bowl", -1.55f, .898f, 5.22f, .50f, .012f, .40f, Paint("Sink bowl shadow", new Color(.30f, .31f, .32f), .6f, .5f));
            Box(r, "Utility sink rim", -1.55f, .905f, 5.22f, .56f, .008f, .46f, steel);
            Shape(r, "Utility tap", Spot(-1.55f, 1.0f, 5.48f), Size(.03f, .10f, .03f), steel, PrimitiveType.Cylinder);
            Box(r, "Utility tap spout", -1.55f, 1.09f, 5.40f, .025f, .025f, .16f, steel);
            Prop(r, "multi_cleaner_bottle", new Vector3(-1.95f, .905f, 5.35f), 20);
            Prop(r, "spray_paint_bottles", new Vector3(-1.15f, .905f, 5.38f), -10, .18f, false, "detergent bottles");
            Box(r, "Wall shelf", -.30f, 1.82f, 5.47f, 2.6f, .03f, .26f, white);
            Prop(r, "cardboard_box_01", new Vector3(-1.0f, 1.835f, 5.47f), 0, .22f);
            Prop(r, "multi_cleaner_bottle", new Vector3(.20f, 1.835f, 5.47f), 0);
            Prop(r, "plastic_crate_02", new Vector3(.75f, 1.835f, 5.47f), 0, .20f);

            // Laundry basket with folded towels on the floor and a clothes airer with towels drying.
            Prop(r, "plastic_crate_02", new Vector3(2.05f, 0, 5.05f), 15, .30f, false, "laundry basket");
            var towels = new[] { new Color(.82f, .35f, .30f), new Color(.92f, .90f, .84f), new Color(.30f, .52f, .66f) };
            for (int i = 0; i < 3; i++)
                Box(r, "Folded towel", 2.05f, .31f + i * .045f, 5.05f, .34f, .04f, .24f, Paint("Towel " + i, towels[i], .1f)).localEulerAngles = Spot(0, 15 + i * 6, 0);
            var frame = Paint("Clothes airer frame", new Color(.85f, .86f, .87f), .55f, .6f);
            var airer = Node(r, "Clothes airer", Spot(-3.6f, 0, 3.2f));
            airer.localEulerAngles = Spot(0, 20, 0);
            foreach (int s in new[] { -1, 1 })
            {
                var leg = Box(airer, "Airer leg", 0, .52f, s * .28f, 1.3f, .02f, .02f, frame);
                leg.localEulerAngles = Spot(0, 0, 0);
                foreach (int e in new[] { -1, 1 })
                    Box(airer, "Airer upright", e * .62f, .50f, s * .30f, .02f, 1.0f, .02f, frame).localEulerAngles = Spot(s * 14, 0, 0);
            }
            for (int i = 0; i < 6; i++) Box(airer, "Airer rail", -.5f + i * .2f, 1.0f, 0, .012f, .012f, .62f, frame);
            Box(airer, "Drying towel", -.3f, .85f, 0, .02f, .30f, .55f, Paint("Towel 1", towels[1], .1f));
            Box(airer, "Drying towel", .1f, .82f, 0, .02f, .36f, .5f, Paint("Towel 2", towels[2], .1f));
            Box(airer, "Drying shirt", .45f, .86f, 0, .02f, .28f, .45f, Paint("Towel 0", towels[0], .1f));

            Prop(r, "medical_box", new Vector3(-1.75f, .83f, .40f), 15);
            Prop(r, "wall_clock", new Vector3(5.98f, 2.2f, 1.6f), 90);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(5.78f, 0, -2.6f), 90);
            FirstAidCabinet(r, new Vector3(6.0f, 1.45f, -.6f), 90);
            Prop(r, "potted_plant_04", new Vector3(-5.6f, 0, 5.1f), 0, .5f);
        }

        static void DressBreakRoom(Transform r)
        {
            // Office break room: large light floor tiles, warm white walls with a sage feature wall, a kitchenette.
            Floor(r, Surfacing("marble_01", 2.0f, new Color(1.0f, 1.0f, .98f), .8f));
            Walls(r, Surfacing("plastered_wall", 2.2f, new Color(1.06f, 1.03f, .98f), .4f, " break"),
                Surfacing("painted_plaster_wall", 2.2f, new Color(.66f, .74f, .64f), .5f, " break feature"));
            Retexture(r, "Ceiling", CeilingTiles());

            var laminate = Paint("Kitchenette laminate", new Color(.93f, .93f, .91f), .45f);
            var worktop = Surfacing("granite_tile", .9f, new Color(1.15f, 1.15f, 1.15f), 1);
            Cabinet(r, Spot(-3.30f, 0, 5.30f), 3.0f, .88f, laminate);
            Box(r, "Kitchenette worktop", -3.30f, .90f, 5.27f, 3.06f, .04f, .62f, worktop, true);
            Cabinet(r, Spot(-3.30f, 1.55f, 5.42f), 3.0f, .66f, laminate);
            Box(r, "Kitchenette splashback", -3.30f, 1.21f, 5.585f, 3.06f, .58f, .02f, Surfacing("long_white_tiles", .8f, new Color(1.05f, 1.05f, 1.05f), 1));
            var steel = Paint("Kitchenette sink steel", new Color(.74f, .76f, .77f), .7f, .9f);
            Box(r, "Kitchenette sink", -2.3f, .917f, 5.22f, .50f, .006f, .38f, steel);
            Shape(r, "Kitchenette tap", Spot(-2.3f, 1.02f, 5.46f), Size(.03f, .10f, .03f), steel, PrimitiveType.Cylinder);
            Box(r, "Kitchenette tap spout", -2.3f, 1.11f, 5.38f, .025f, .025f, .16f, steel);
            const float top = .92f;
            Prop(r, "vintage_microwave", new Vector3(-4.3f, top, 5.30f), 0, .31f);
            Prop(r, "vintage_electric_kettle", new Vector3(-3.4f, top, 5.25f), 20);
            Prop(r, "tea_set_01", new Vector3(-1.6f, top, 5.22f), 0, .17f);
            for (int i = 0; i < 3; i++) WaterBottle(r, new Vector3(-2.85f + i * .08f, top, 5.40f));
            // Refrigerator at the end of the run.
            var fridgeWhite = Paint("Refrigerator white", new Color(.91f, .92f, .92f), .55f);
            Box(r, "Refrigerator", -5.45f, .91f, 5.22f, .66f, 1.82f, .66f, fridgeWhite, true);
            Box(r, "Refrigerator door seam", -5.45f, 1.18f, 4.886f, .64f, .008f, .006f, Paint("Seam grey", new Color(.6f, .62f, .63f), .3f));
            foreach (float y in new[] { 1.45f, .80f })
                Box(r, "Refrigerator handle", -5.20f, y, 4.865f, .025f, .30f, .03f, steel);

            // Dining furniture: painted chairs replace the box chairs; the bag chair keeps its collider.
            foreach (var chair in r.Cast<Transform>().Where(t => t.name == "Chair with casualty's bag").ToList())
            {
                HideGroup(chair);
                Prop(chair, "painted_wooden_chair_01", Vector3.zero, 180);
            }
            foreach (var (x, z, yaw) in new[] { (1.95f, 2.35f, -90f), (.55f, 3.10f, 0f), (1.35f, 3.10f, 10f) })
                Prop(r, "painted_wooden_chair_01", new Vector3(x, 0, z), yaw);
            // The casualty's own chair, pushed back where they stood up.
            Prop(r, "painted_wooden_chair_01", new Vector3(1.45f, 0, 1.55f), 200);
            Table(r, Spot(-3.0f, 0, 1.1f), 1.3f, .8f, warmWood, .76f);
            foreach (var (x, z, yaw) in new[] { (-3.35f, .35f, 180f), (-2.65f, .35f, 170f), (-3.35f, 1.85f, 0f), (-2.65f, 1.85f, 5f) })
                Prop(r, "painted_wooden_chair_01", new Vector3(x, 0, z), yaw);

            // On the casualty's table: an opened snack packet with crumbs, a plate and a cup of tea.
            const float table = .81f;
            var packet = Node(r, "Opened biscuit packet", new Vector3(.75f, table, 2.15f));
            packet.localEulerAngles = Spot(0, 25, 0);
            Box(packet, "Packet wrapper", 0, .012f, 0, .20f, .024f, .07f, Paint("Biscuit wrapper", new Color(.78f, .22f, .16f), .55f));
            Box(packet, "Packet label", 0, .025f, 0, .09f, .002f, .05f, Paint("Wrapper label", new Color(.96f, .86f, .40f), .4f));
            Box(packet, "Torn end", .11f, .012f, 0, .02f, .02f, .068f, Paint("Wrapper inside", new Color(.85f, .82f, .78f), .6f));
            var biscuit = Paint("Biscuit", new Color(.78f, .58f, .34f), .2f);
            foreach (var (x, z) in new[] { (.94f, 2.18f), (.99f, 2.10f) })
                Shape(r, "Peanut biscuit", Spot(x, table + .006f, z), Size(.055f, .006f, .055f), biscuit, PrimitiveType.Cylinder);
            Prop(r, "carved_wooden_plate", new Vector3(1.25f, table, 2.45f), 0, .03f);
            Prop(r, "croissant", new Vector3(1.25f, table + .025f, 2.45f), 40);
            WaterBottle(r, new Vector3(.45f, table, 2.55f));

            // Notice board with an allergy-awareness poster, first-aid cabinet, clock and plants.
            Box(r, "Notice board", 5.985f, 1.55f, 2.2f, .03f, .9f, 1.3f, Paint("Cork board", new Color(.62f, .45f, .28f), .15f));
            var sheet = Paint("Notice paper", new Color(.95f, .95f, .92f), .2f);
            Box(r, "Notice", 5.965f, 1.70f, 1.85f, .006f, .30f, .21f, sheet);
            Box(r, "Notice", 5.965f, 1.40f, 2.55f, .006f, .21f, .30f, sheet);
            Box(r, "Allergy poster", 5.965f, 1.62f, 2.40f, .006f, .30f, .22f, sheet);
            Box(r, "Allergy poster header", 5.962f, 1.73f, 2.40f, .006f, .07f, .22f, Paint("Poster red", new Color(.80f, .16f, .14f), .3f));
            FirstAidCabinet(r, new Vector3(6.0f, 1.45f, -.8f), 90);
            Prop(r, "wall_clock", new Vector3(-5.98f, 2.2f, 1.6f), -90);
            Prop(r, "potted_plant_01", new Vector3(5.4f, 0, 5.05f), 0);
            Prop(r, "potted_plant_02", new Vector3(-5.4f, 0, -2.6f), 40);
            Prop(r, "korean_fire_extinguisher_01", new Vector3(5.78f, 0, -2.6f), 90);
        }
    }
}
