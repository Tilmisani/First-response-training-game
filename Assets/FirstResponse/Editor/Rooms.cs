using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        static void CreatePrefabs()
        {
            var door = Node(null, "Training door", Vector3.zero);
            var swing = Node(door, "Hinge", new Vector3(-.64f, 0, 0));
            Box(swing, "Door leaf", .64f, 1.09f, 0, 1.27f, 2.11f, .11f, navy, true);
            Box(swing, "Inlaid frosted panel", .58f, 1.31f, -.063f, .67f, .7f, .018f, glass);
            Box(swing, "Door handle", 1.06f, 1.10f, -.118f, .21f, .062f, .11f, metal);
            Box(door, "Left jamb", -.72f, 1.14f, 0, .11f, 2.29f, .26f, metal);
            Box(door, "Right jamb", .72f, 1.14f, 0, .11f, 2.29f, .26f, metal);
            Box(door, "Lintel", 0, 2.25f, 0, 1.55f, .14f, .26f, metal);
            var zone = door.gameObject.AddComponent<BoxCollider>();
            zone.size = new Vector3(1.26f, 2, .24f);
            zone.center = new Vector3(0, 1, .38f);
            zone.isTrigger = true;
            var body = door.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var component = door.gameObject.AddComponent<Station>();
            component.key = "available";
            component.kind = StationKind.Door;
            component.movingDoor = swing;
            component.marker = Marker(swing, new Vector3(1.08f, 1.21f, -.13f));
            component.cue = Spatial(door);
            doorPrefab = SavePrefab(door, "TrainingDoor");

            var dressing = StationAt(null, "dressing", Vector3.zero, StationKind.Supply, new Vector3(.32f, .11f, .22f));
            Equipment(dressing, paper, teal);
            dressingPrefab = SavePrefab(dressing.transform, "SterileDressing");

            var aed = StationAt(null, "aed", Vector3.zero, StationKind.Aed, new Vector3(.48f, .36f, .36f));
            Box(aed.transform, "AED impact case", 0, 0, 0, .46f, .32f, .32f, ruby);
            Box(aed.transform, "AED handle", 0, .18f, .03f, .25f, .065f, .085f, dark);
            Box(aed.transform, "Screen surround", -.08f, .036f, -.164f, .19f, .128f, .024f, dark);
            var indicator = Box(aed.transform, "AED screen", -.08f, .036f, -.18f, .15f, .092f, .011f, glass).GetComponent<Renderer>();
            var power = StationAt(aed.transform, "aedPowerButton", Spot(.09f, .065f, -.185f), StationKind.AedControl, Size(.074f, .074f, .065f));
            var shock = StationAt(aed.transform, "aedShockButton", Spot(.155f, -.032f, -.185f), StationKind.AedControl, Size(.075f, .075f, .065f));
            Shape(power.transform, "Power key", Vector3.zero, Size(.060f, .061f, .025f), teal, PrimitiveType.Sphere);
            var shockKey = Shape(shock.transform, "Shock key", Vector3.zero, Size(.061f, .063f, .026f), gold, PrimitiveType.Sphere);
            var trainer = aed.gameObject.AddComponent<AedTrainer>();
            trainer.indicator = indicator;
            trainer.shockKey = shockKey.GetComponent<Renderer>();
            aedPrefab = SavePrefab(aed.transform, "AedTrainer");
        }

        static GameObject SavePrefab(Transform obj, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(obj.gameObject, Generated + "/" + name + ".prefab");
            Object.DestroyImmediate(obj.gameObject);
            return prefab;
        }

        static Station Instance(GameObject prefab, Transform parent, Vector3 position)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            obj.transform.localPosition = position;
            return obj.GetComponent<Station>();
        }

        static void Equipment(Station station, Material finish, Material accent)
        {
            station.pickup = station.gameObject.AddComponent<Rigidbody>();
            station.pickup.mass = .14f;
            station.pickup.interpolation = RigidbodyInterpolation.Interpolate;
            station.pickup.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            station.pickup.isKinematic = false;
            Box(station.transform, "Equipment pack", 0, 0, 0, .30f, .087f, .19f, finish);
            Box(station.transform, "Label band", 0, .046f, 0, .11f, .007f, .19f, accent);
            Cross(station.transform, new Vector3(0, .015f, -.1f), .061f, accent);
        }

        static void Hub(Transform root, TrainingGame game)
        {
            var hub = Node(root, "Training centre", Vector3.zero);
            Shell(hub, 20, 14, Mat("Pale terrazzo", 0xa9b5b0), navy, new Color(.87f, .96f, 1));
            game.hub = Node(hub, "Hub arrival", new Vector3(0, .035f, -4.95f));
            game.ambience[0] = Ambience(hub);
            Box(hub, "Reception desk body", -5.9f, .47f, -1f, 3.75f, .93f, 1.09f, teal, true);
            Box(hub, "Reception surface", -5.9f, .98f, -1f, 3.96f, .12f, 1.21f, warmWood);
            Box(hub, "Reception inlay", -5.9f, .50f, -1.57f, 3.38f, .58f, .02f, navy);
            Cross(hub, new Vector3(-5.9f, .5f, -1.594f), .34f, chalk);
            Box(hub, "Reception monitor", -6.4f, 1.26f, -.97f, .53f, .33f, .09f, dark);
            Box(hub, "Monitor leg", -6.4f, 1.07f, -.97f, .07f, .17f, .12f, metal);
            Sign(hub, "facility", new Vector3(0, 2.91f, 6.86f), .060f);
            Box(hub, "Wall dashboard", 6.3f, 2.1f, 1.65f, 3.65f, 1.33f, .11f, navy);
            var dashboard = StationAt(hub, "results", Spot(6.3f, 2.07f, 1.51f), StationKind.Report, Size(3.56f, 1.27f, .18f));
            dashboard.marker.transform.localPosition = Spot(-1.55f, -.45f, -.13f);
            Sign(hub, "results", Spot(6.3f, 2.12f, 1.43f), .035f).showCount = true;
            for (int i = 0; i < 3; i++) Seat(hub, new Vector3(5.6f + i * .68f, 0, .32f), navy);
            Cabinet(hub, new Vector3(-7.7f, 0, 3.75f), 1.26f, 1.84f, chalk);
            Cabinet(hub, new Vector3(8.1f, 0, 4.01f), 1.24f, 1.8f, teal);
            Box(hub, "Wayfinding runner", 0, .005f, 2.25f, 15.5f, .012f, .94f, teal);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 3.22f;
                for (int side = -1; side <= 1; side += 2)
                    Box(hub, "Room door surround", x + side * 1.12f, 1.36f, 6.55f, .64f, 2.68f, .065f, i % 2 == 0 ? teal : metal);
                var station = Instance(doorPrefab, hub, new Vector3(x, 0, 6.17f));
                station.key = "room" + i;
                station.destination = i;
                Box(hub, "Room directory panel", x, 2.51f, 6.19f, 2.91f, .47f, .13f, navy);
                station.sign = Sign(hub, "room" + i, new Vector3(x, 2.51f, 6.11f), .021f, true, i);
                game.doors[i] = station;
                Box(hub, "Colour wayfinding tile", x, .008f, 4.45f, 1.32f, .016f, 2.96f, i % 2 == 0 ? teal : metal);
            }
        }

        static readonly Vector3 ChairCasualty = new(.86f, 0, 1.05f);
        static readonly Vector3 FloorCasualty = new(.65f, .15f, 2.15f);
        static Vector3 Spot(float x, float y, float z) => new(x, y, z);
        static Vector3 Size(float x = .37f, float y = .30f, float z = .26f) => new(x, y, z);

        static void SetRoom(Transform room, int index, TrainingGame game)
        {
            var floor = Mat("Surface " + index, new[] { 0x9fa6a0, 0x727884, 0x8d6350, 0xaa8b74, 0x3f525d }[index]);
            var accent = Mat("Feature wall " + index, new[] { 0x306365, 0x4c5660, 0x644f41, 0x516867, 0x294b66 }[index]);
            Shell(room, 12.2f, 11.4f, floor, accent, index is 2 or 3 ? new Color(1, .88f, .70f) : new Color(.87f, .97f, 1));
            game.roomSpawns[index] = Node(room, "Scenario arrival", Spot(0, .035f, -4.2f));
            game.ambience[index + 1] = Ambience(room);
            Sign(room, "room" + index, Spot(0, 2.75f, 5.57f), .05f);
            Box(room, "Room identifier background", 0, 2.74f, 5.59f, 8.2f, .50f, .068f, navy);
            var exit = StationAt(room, "exitRoom", Spot(-4.95f, 1.42f, -4.9f), StationKind.Exit, Size(.72f, .65f, .3f));
            exit.transform.localRotation = Quaternion.Euler(0, 130, 0);
            Box(exit.transform, "Exit kiosk", 0, -.25f, .08f, .77f, 1.20f, .09f, navy, true);
            Sign(exit.transform, "hub", Spot(0, .24f, -.07f), .025f);
            CoffeeLine(room, index);
            game.casualties[index] = MakeCasualty(room, index, index < 3 ? ChairCasualty : FloorCasualty);
            RoomFinishes(room, index);
            if (index == 0) Kitchen(room, game);
            if (index == 1) Workshop(room, game.casualties[1]);
            if (index == 2) Restaurant(room, game);
            if (index == 3) Living(room);
            if (index == 4) Gym(room, game);
        }

        static void CoffeeLine(Transform room, int index)
        {
            var console = Node(room, "Dispatch and handover counter", Spot(3.63f, 0, -1.22f));
            Table(console, Vector3.zero, 2.05f, .71f, navy, 1.05f);
            Box(console, "Station face", 0, .64f, -.30f, 2.02f, .65f, .08f, teal);
            Cross(console, Spot(0, .68f, -.351f), .25f, chalk);
            var handover = StationAt(console, "handover", Spot(.55f, 1.29f, -.20f), StationKind.Action, Size(.62f, .42f, .28f));
            Box(handover.transform, "Handover tablet", 0, 0, 0, .56f, .29f, .09f, dark);
            Box(handover.transform, "Handover display", 0, 0, -.055f, .49f, .21f, .014f, glass);
            Sign(handover.transform, "handover", Spot(0, 0, -.070f), .0067f);
            if (index > 0)
            {
                var phone = StationAt(console, "call", Spot(-.58f, 1.19f, -.21f), StationKind.Action, Size());
                Box(phone.transform, "Dispatch handset", 0, 0, 0, .32f, .17f, .20f, ruby);
                Sign(phone.transform, "call", Spot(0, .013f, -.105f), .0068f);
                var safety = StationAt(room, "scene", Spot(-2.03f, 1.35f, -2.1f), StationKind.Action, Size(.49f, .54f, .25f));
                Box(safety.transform, "Safety observation placard", 0, 0, .03f, .45f, .48f, .07f, teal);
                Box(safety.transform, "Safety placard pedestal", 0, -.75f, .04f, .08f, .99f, .12f, metal);
                Sign(safety.transform, "scene", Spot(0, .04f, -.016f), .0054f);
            }
        }

        static void Kitchen(Transform r, TrainingGame game)
        {
            var cabinets = Mat("Kitchen ivory", 0xe3d8c1);
            var stove = StationAt(r, "stove", Spot(-3.93f, 1.29f, 2.19f), StationKind.Action, Size(1.32f, .29f, .47f));
            Box(r, "Range oven", -3.93f, .57f, 2.71f, 1.32f, 1.14f, .92f, metal, true);
            Box(r, "Oven window", -3.93f, .6f, 2.23f, 1.11f, .47f, .065f, dark);
            game.stoveLight = Box(stove.transform, "Hot burner indicator", .48f, .067f, -.077f, .079f, .031f, .021f, ruby).GetComponent<Renderer>();
            Box(stove.transform, "Range controls", 0, -.05f, .12f, 1.26f, .19f, .15f, dark);
            for (int i = 0; i < 4; i++)
                Shape(stove.transform, "Control dial", Spot(-.42f + i * .28f, -.035f, -.02f), Size(.1f, .1f, .08f), metal, PrimitiveType.Sphere);
            Shape(r, "Cast iron frying pan", Spot(-4.04f, 1.17f, 2.53f), Size(.58f, .057f, .58f), dark, PrimitiveType.Cylinder);
            Box(r, "Pan handle", -3.59f, 1.22f, 2.53f, .44f, .05f, .075f, dark);
            Shape(r, "Oil spill", Spot(-3.5f, .008f, 1.54f), Size(.88f, .008f, .48f), gold, PrimitiveType.Sphere);
            Cabinet(r, Spot(-4.85f, 0, 5.02f), 1.03f, 2.35f, metal);
            Cabinet(r, Spot(-2.5f, 0, 4.83f), 2.62f, .97f, cabinets);
            Cabinet(r, Spot(.60f, 0, 4.83f), 3.35f, .97f, cabinets);
            Cabinet(r, Spot(-2.2f, 1.78f, 5.04f), 2.86f, .72f, cabinets);
            Cabinet(r, Spot(1.25f, 1.78f, 5.04f), 2.70f, .72f, cabinets);
            Box(r, "Pale worktop", -.44f, 1.02f, 4.67f, 7.2f, .12f, .92f, paper, true);
            Box(r, "Island front", -.48f, .52f, .82f, 1.55f, 1.04f, .88f, teal, true);
            Box(r, "Island worktop", -.48f, 1.062f, .82f, 1.66f, .10f, .98f, paper, true);
            Box(r, "Sink basin", -.17f, 1.116f, .76f, .87f, .023f, .67f, metal);
            Box(r, "Basin recess", -.17f, 1.130f, .74f, .67f, .012f, .49f, dark);
            var faucet = StationAt(r, "faucet", Spot(.02f, 1.58f, .72f), StationKind.Action, Size(.48f, .35f, .21f));
            Box(faucet.transform, "Faucet stem", 0, -.23f, .29f, .11f, .53f, .11f, metal);
            Box(faucet.transform, "Faucet arm", 0, .03f, .17f, .11f, .11f, .35f, metal);
            Box(faucet.transform, "Faucet nozzle", 0, -.03f, -.025f, .10f, .15f, .10f, metal);
            var water = Node(faucet.transform, "Running water emitter", Spot(0, -.103f, -.035f));
            water.localRotation = Quaternion.Euler(90, 0, 0);
            var system = water.gameObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.startLifetime = .29f;
            main.startSpeed = 1.10f;
            main.startSize = .012f;
            main.startColor = new Color(.66f, .90f, 1, .92f);
            main.gravityModifier = .44f;
            var emission = system.emission;
            emission.rateOverTime = 100;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5;
            shape.radius = .027f;
            var droplets = system.GetComponent<ParticleSystemRenderer>();
            droplets.renderMode = ParticleSystemRenderMode.Stretch;
            droplets.lengthScale = 2;
            droplets.velocityScale = .09f;
            droplets.sharedMaterial = Fluid("Water droplet", 0x9cdcf1, .52f, true);
            faucet.water = system;
            var stream = Node(faucet.transform, "Water stream", Spot(0, -.097f, -.035f)).gameObject.AddComponent<LineRenderer>();
            stream.useWorldSpace = false;
            stream.positionCount = 3;
            stream.SetPositions(new[] { Vector3.zero, Spot(0, -.12f, 0), Spot(0, -.25f, -.006f) });
            stream.startWidth = .015f;
            stream.endWidth = .012f;
            stream.sharedMaterial = Fluid("Tap water", 0xb0ecff, .62f, false);
            stream.enabled = false;
            faucet.waterStream = stream;
            var kitchenCasualty = game.casualties[0];
            kitchenCasualty.coolingTarget = Node(r, "Water to skin contact", faucet.transform.localPosition + Spot(0, -.235f, -.04f));
            kitchenCasualty.coolingFeet = Node(r, "Casualty stance at sink", Spot(.38f, 0, .82f));
            kitchenCasualty.coolingFeet.localEulerAngles = Spot(0, 127, 0);
            kitchenCasualty.treatmentView.localPosition = Spot(-.46f, 1.84f, -.34f);
            kitchenCasualty.waterImpact = Node(r, "Water impact on forearm", kitchenCasualty.coolingTarget.localPosition);
            kitchenCasualty.splashes = TreatmentParticles(kitchenCasualty.waterImpact, "Water rebound", .013f, .17f, droplets.sharedMaterial, 45);
            kitchenCasualty.splashes.Play();
            faucet.waterImpact = kitchenCasualty.waterImpact;
            game.faucet = faucet;
            var cooling = StationAt(r, "cool", Spot(.03f, 1.31f, .534f), StationKind.Hold, Size(.42f, .13f, .23f));
            cooling.seconds = 12;
            kitchenCasualty.coolingStation = cooling;
            Box(r, "Sink station label plaque", -.48f, .87f, .373f, 1.21f, .20f, .013f, navy);
            Sign(r, "cool", Spot(-.48f, .87f, .36f), .014f);
            Table(r, Spot(3.22f, 0, 3.65f), 1.63f, .81f, warmWood, 1.05f);
            Box(r, "Equipment tray", 3.17f, 1.109f, 3.65f, 1.12f, .016f, .53f, metal);
            var pack = StationAt(r, "coverpack", Spot(3.25f, 1.17f, 3.51f), StationKind.Supply, Size(.32f, .11f, .22f));
            Equipment(pack, paper, teal);
            kitchenCasualty.assessment = StationAt(r, "inspect", ChairCasualty + Spot(0, 1.55f, -.27f), StationKind.Choice, Size(.46f, .35f, .23f));
            var toothpaste = StationAt(r, "paste", Spot(2.74f, 1.124f, 3.45f), StationKind.TreatmentOption, Size(.15f, .105f, .19f));
            Tube(toothpaste.transform);
            var bracelet = StationAt(r, "jewelry", ChairCasualty + Spot(.27f, 1.13f, -.33f), StationKind.Action, Size(.125f, .125f, .125f));
            bracelet.contact = kitchenCasualty.wrist;
            var cover = StationAt(r, "cover", ChairCasualty + Spot(.35f, 1.16f, -.26f), StationKind.Action, Size(.17f, .17f, .18f));
            cover.contact = kitchenCasualty.injuryContact;
            var assessment = StationAt(r, "assessment", Spot(3.24f, 1.35f, .62f), StationKind.Action, Size(.40f, .46f, .26f));
            Box(assessment.transform, "Medical assessment kiosk", 0, -.23f, .08f, .47f, .90f, .10f, navy);
            Sign(assessment.transform, "assessment", Spot(0, .33f, -.04f), .02f);
            for (int i = 0; i < 3; i++)
                Box(r, "Hanging kitchen utensil", .8f + i * .31f, 1.5f, 5.27f, .075f, .47f, .04f, metal);
        }

        static void Workshop(Transform r, CasualtyActor casualty)
        {
            Table(r, Spot(0, 0, 4.71f), 7f, .85f, warmWood, 1.03f);
            Box(r, "Tool pegboard", 0, 1.98f, 5.43f, 6.5f, 1.31f, .11f, dark);
            for (int i = 0; i < 12; i++)
            {
                var handle = Box(r, "Tool handle", -2.9f + i * .50f, 1.82f, 5.33f, .088f, .39f, .10f, i % 2 == 0 ? ruby : gold);
                handle.Rotate(0, 0, i % 3 * 17 - 17);
                Box(r, "Tool head", -2.9f + i * .50f, 2.07f, 5.29f, .22f, .095f, .11f, metal);
            }
            for (int i = 0; i < 3; i++)
            {
                Cabinet(r, Spot(-4.35f, i * .50f, 4.95f), 1.64f, .49f, concrete);
                Box(r, "Parts bin", 4.32f, .27f + i * .52f, 4.61f, 1.34f, .5f, .78f, i % 2 == 0 ? navy : teal, true);
            }
            Table(r, Spot(-3.3f, 0, .73f), 1.53f, .86f, concrete, 1.07f);
            Instance(dressingPrefab, r, Spot(-3.62f, 1.18f, .55f));
            var gloves = StationAt(r, "gloves", Spot(-2.99f, 1.18f, .55f), StationKind.Supply, Size(.32f, .11f, .22f));
            Equipment(gloves, glass, chalk);
            StationAt(r, "inspect", ChairCasualty + Spot(0, 1.55f, -.26f), StationKind.Choice, Size(.44f, .33f, .25f));
            var pressure = StationAt(r, "pressure", ChairCasualty + Spot(.20f, 1.16f, -.34f), StationKind.Hold, Size(.44f, .24f, .29f));
            pressure.seconds = 8;
            pressure.contact = casualty.injuryContact;
            pressure.GetComponent<BoxCollider>().size = Size(.24f, .23f, .22f);
            StationAt(r, "monitor", ChairCasualty + Spot(0, 1.29f, -.19f), StationKind.Action, Size(.26f, .19f, .25f));
        }

        static void Restaurant(Transform r, TrainingGame game)
        {
            Table(r, Spot(-.55f, 0, 4.72f), 8.0f, 1.04f, warmWood, 1.17f);
            Box(r, "Restaurant counter face", -.55f, .62f, 4.36f, 7.9f, 1.13f, .16f, dark);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -3.72f : 3.74f;
                float z = i < 2 ? .68f : 2.95f;
                Table(r, Spot(x, 0, z), 1.40f, .94f, warmWood);
                Seat(r, Spot(x, 0, z + .76f), ruby);
                Seat(r, Spot(x, 0, z - .73f), navy);
                Box(r, "Meal tray", x, .885f, z, .44f, .035f, .31f, dark);
                Shape(r, "Plate", Spot(x, .911f, z), Size(.26f, .030f, .26f), chalk, PrimitiveType.Cylinder);
                Shape(r, "Bread roll", Spot(x, .95f, z), Size(.11f, .066f, .12f), gold, PrimitiveType.Sphere);
            }
            StationAt(r, "airway", ChairCasualty + Spot(0, 1.58f, -.30f), StationKind.Choice, Size(.44f, .31f, .26f));
            StationAt(r, "blow", ChairCasualty + Spot(.21f, 1.33f, .23f), StationKind.Action, Size(.49f, .34f, .34f));
            StationAt(r, "thrust", ChairCasualty + Spot(.04f, 1.04f, -.33f), StationKind.Action, Size(.49f, .26f, .30f));
            StationAt(r, "monitor", ChairCasualty + Spot(-.41f, 1.31f, -.02f), StationKind.Action, Size(.25f, .29f, .29f));
            game.chokingCpr = StationAt(r, "chokeCpr", ChairCasualty + Spot(0, .37f, 1.22f), StationKind.Rhythm, Size(.47f, .39f, .40f));
            game.chokingCpr.gameObject.SetActive(false);
        }

        static void Living(Transform r)
        {
            Box(r, "Woven rug", .26f, .008f, 1.81f, 5.97f, .016f, 4.45f, Mat("Sage carpet", 0x7c8c78));
            Box(r, "Sofa base", -.31f, .31f, 4.38f, 3.42f, .59f, 1.16f, navy, true);
            Box(r, "Sofa back", -.31f, .78f, 4.83f, 3.42f, .79f, .31f, navy);
            for (int i = 0; i < 3; i++) Box(r, "Seat cushion", -1.42f + i * 1.1f, .62f, 4.28f, 1.02f, .18f, .86f, teal);
            for (int i = -1; i <= 1; i += 2) Box(r, "Sofa arm", -.31f + i * 1.66f, .69f, 4.34f, .30f, .50f, 1.05f, navy);
            Table(r, Spot(-2.55f, 0, 1.84f), 1.58f, .85f, warmWood, .48f);
            Box(r, "TV console cabinet", -4.7f, .29f, -.18f, 1.37f, .58f, 2.41f, warmWood, true);
            Box(r, "Flat panel television", -4.77f, 1.12f, -.18f, .13f, .91f, 1.65f, dark);
            Box(r, "Display glass", -4.69f, 1.12f, -.18f, .031f, .82f, 1.55f, glass);
            Shape(r, "Floor lamp shade", Spot(-3.54f, 1.82f, 4.55f), Size(.50f, .35f, .50f), paper, PrimitiveType.Cylinder);
            Box(r, "Floor lamp stand", -3.54f, .81f, 4.55f, .08f, 1.62f, .08f, metal);
            var reading = Node(r, "Warm reading light", Spot(-3.54f, 1.57f, 4.55f)).gameObject.AddComponent<Light>();
            reading.color = new Color(1, .76f, .48f);
            reading.intensity = 1.1f;
            reading.range = 4.4f;
            StationAt(r, "response", FloorCasualty + Spot(0, .26f, 1.47f), StationKind.Action, Size(.53f, .43f, .37f));
            StationAt(r, "breathing", FloorCasualty + Spot(0, .27f, .88f), StationKind.Choice, Size(.46f, .40f, .34f));
            StationAt(r, "recovery", FloorCasualty + Spot(.44f, .19f, .53f), StationKind.Action, Size(.29f, .38f, .36f));
            StationAt(r, "monitor", FloorCasualty + Spot(-.43f, .17f, .50f), StationKind.Action, Size(.27f, .36f, .36f));
        }

        static void Gym(Transform r, TrainingGame game)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = -4.35f + i * 2.4f;
                Table(r, Spot(x, 0, 4.58f), 1.62f, .55f, navy, .48f);
                Box(r, "Training mat", x, .011f, 3.02f, 1.50f, .027f, 1.48f, teal);
                Box(r, "Equipment upright", x + .54f, 1.03f, 4.69f, .12f, 2.06f, .14f, metal, true);
                Box(r, "Rack crossbar", x, 1.92f, 4.69f, 1.18f, .09f, .12f, metal);
            }
            Table(r, Spot(4.2f, 0, 4.42f), 2.45f, .74f, metal, 1.03f);
            for (int i = 0; i < 5; i++)
            {
                float x = 3.33f + i * .42f;
                Box(r, "Dumbbell grip", x, 1.15f, 4.4f, .052f, .075f, .35f, metal);
                foreach (float z in new[] { 4.24f, 4.56f })
                    Box(r, "Dumbbell plate", x, 1.19f, z, .23f, .23f, .105f, dark);
            }
            Cabinet(r, Spot(3.52f, 0, 1.06f), 1.29f, .97f, ruby);
            Cross(r, Spot(3.52f, .52f, .74f), .32f, chalk);
            game.aedHome = Node(r, "AED cabinet docking point", Spot(3.52f, 1.25f, .97f));
            game.aedBesideCasualty = Node(r, "AED treatment docking point", FloorCasualty + Spot(1.10f, .019f, .40f));
            game.aedTrainer = Instance(aedPrefab, r, game.aedHome.localPosition);
            Sign(r, "aed", Spot(3.52f, 1.68f, .78f), .031f);
            StationAt(r, "response", FloorCasualty + Spot(0, .26f, 1.47f), StationKind.Action, Size(.54f, .40f, .38f));
            StationAt(r, "breathing", FloorCasualty + Spot(0, .27f, 1.05f), StationKind.Choice, Size(.44f, .38f, .32f));
            StationAt(r, "cpr", FloorCasualty + Spot(0, .31f, .66f), StationKind.Rhythm, Size(.37f, .37f, .33f));
            StationAt(r, "padA", FloorCasualty + Spot(-.32f, .21f, .88f), StationKind.Action, Size(.21f, .29f, .24f));
            StationAt(r, "padB", FloorCasualty + Spot(.33f, .22f, .41f), StationKind.Action, Size(.22f, .28f, .24f));
        }
    }
}


