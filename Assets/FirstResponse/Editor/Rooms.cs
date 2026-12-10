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
            component.cue = Spatial(door);
            doorPrefab = SavePrefab(door, "TrainingDoor");

            var dressing = StationAt(null, "dressing", Vector3.zero, StationKind.Supply, new Vector3(.32f, .11f, .22f));
            Equipment(dressing, paper, teal);
            dressingPrefab = SavePrefab(dressing.transform, "SterileDressing");

            var aed = StationAt(null, "aed", Vector3.zero, StationKind.Aed, Size(.49f,.164f,.38f));
            Box(aed.transform, "AED impact case", 0, 0, 0, .48f,.154f,.36f,ruby);
            Box(aed.transform, "Rubber bumper", 0, -.065f, 0, .486f,.024f,.367f,dark);
            Box(aed.transform, "Carry grip", 0, -.018f, .207f, .23f,.044f,.034f,dark);
            foreach (int side in new[] { -1, 1 })
                Box(aed.transform, "Carry grip mount", side*.103f,-.018f,.179f,.039f,.045f,.055f,dark);
            Box(aed.transform, "AED control panel", 0, .077f, -.083f, .414f,.014f,.148f,dark);
            var indicator = Box(aed.transform, "AED display", -.118f,.088f,-.084f,.129f,.013f,.080f,glass).GetComponent<Renderer>();
            var power = StationAt(aed.transform, "aedPowerButton", Spot(.025f,.101f,-.08f), StationKind.AedControl, Size(.063f,.048f,.063f));
            var shock = StationAt(aed.transform, "aedShockButton", Spot(.139f,.102f,-.083f), StationKind.AedControl, Size(.070f,.050f,.070f));
            Shape(power.transform, "Power key", Vector3.zero, Size(.051f,.025f,.050f), teal, PrimitiveType.Sphere);
            var shockKey = Shape(shock.transform, "Shock key", Vector3.zero, Size(.059f,.028f,.059f), gold, PrimitiveType.Sphere);
            var trainer = aed.gameObject.AddComponent<AedTrainer>();
            trainer.indicator = indicator;
            trainer.shockKey = shockKey.GetComponent<Renderer>();
            trainer.trayPads = Node(aed.transform, "Electrode tray", Spot(-.042f,.093f,.079f));
            Electrode(trainer.trayPads, "Packaged electrode", Spot(-.074f,.009f,0));
            Electrode(trainer.trayPads, "Packaged electrode", Spot(.072f,.012f,.005f));
            trainer.pickup = StationAt(aed.transform, "pickPad", Spot(-.042f,.110f,.077f), StationKind.PadPickup, Size(.28f,.039f,.134f));
            trainer.pickup.gameObject.SetActive(false);
            trainer.trayPads.gameObject.SetActive(false);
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
            // Results board mounted on the east wall, clear of the seven entrances.
            var board = Node(hub, "Results wall", Spot(9.88f, 0, 1.75f));
            board.localEulerAngles = Spot(0, 90, 0);
            Box(board, "Wall dashboard", 0, 2.1f, 0, 3.65f, 1.33f, .11f, navy);
            var dashboard = StationAt(board, "results", Spot(0, 2.07f, -.14f), StationKind.Report, Size(3.56f, 1.27f, .18f));
            Sign(board, "results", Spot(0, 2.12f, -.22f), .035f).showCount = true;
            for (int i = 0; i < 3; i++) Seat(Node(hub, "Waiting seat", new Vector3(5.6f + i * .68f, 0, .32f)), Vector3.zero, navy);
            var cabinet = StationAt(hub, "creditsCabinet", Spot(-9.60f,0,1.4f), StationKind.Cabinet, Size(1.30f,1.86f,.60f));
            cabinet.transform.localEulerAngles = Spot(0,-90,0);
            cabinet.GetComponent<BoxCollider>().center = Spot(0,.93f,0);
            Box(cabinet.transform,"Cabinet backing",0,.93f,.22f,1.3f,1.86f,.07f,chalk);
            foreach (int side in new[] {-1,1})
                Box(cabinet.transform,"Cabinet side",side*.63f,.93f,0,.055f,1.86f,.51f,chalk);
            foreach (float y in new[] {.035f,1.825f})
                Box(cabinet.transform,"Cabinet shelf",0,y,0,1.30f,.07f,.51f,chalk);
            var hinge = cabinet.movingDoor = Node(cabinet.transform,"Wardrobe hinge",Spot(-.63f,0,-.27f));
            Box(hinge,"White cabinet door",.63f,.93f,0,1.26f,1.81f,.042f,chalk);
            Box(hinge,"Brushed pull",1.14f,.94f,-.047f,.03f,.18f,.045f,metal);
            Box(cabinet.transform,"Credits plaque",0,1.07f,.13f,1.20f,.68f,.04f,navy);
            Sign(cabinet.transform,"createdBy",Spot(0,1.29f,.09f),.014f);
            Sign(cabinet.transform,"creatorName",Spot(0,1.08f,.09f),.014f);
            Sign(cabinet.transform,"cabinetCredits",Spot(0,.85f,.09f),.014f);
            Box(hub, "Wayfinding runner", 0, .005f, 2.25f, 17.6f, .012f, .94f, teal);
            // Seven entrances along the back wall, 2.72 m apart: each door has its own surround, directory panel and floor tile.
            const float pitch = 2.72f;
            for (int i = 0; i < TrainingProgress.RoomCount; i++)
            {
                float x = (i - (TrainingProgress.RoomCount - 1) / 2f) * pitch;
                for (int side = -1; side <= 1; side += 2)
                    Box(hub, "Room door surround", x + side * 1.07f, 1.36f, 6.54f, .58f, 2.68f, .88f, i % 2 == 0 ? teal : metal, true);
                var station = Instance(doorPrefab, hub, new Vector3(x, 0, 6.17f));
                station.key = "room" + i;
                station.destination = i;
                Box(hub, "Room directory panel", x, 2.51f, 6.19f, 2.58f, .47f, .13f, navy);
                station.sign = Sign(hub, "room" + i, new Vector3(x, 2.51f, 6.11f), .019f, true, i);
                game.doors[i] = station;
                Box(hub, "Colour wayfinding tile", x, .008f, 4.45f, 1.32f, .016f, 2.96f, i % 2 == 0 ? teal : metal);
            }
        }

        static readonly Vector3 ChairCasualty = new(.86f, 0, 1.05f);
        static readonly Vector3 FloorCasualty = new(.65f, .15f, 2.15f);
        static Vector3 Spot(float x, float y, float z) => new(x, y, z);
        // Centre of the kitchen sink drain on the floor of the recessed bowl (room-local).
        static readonly Vector3 SinkDrain = new(-.255f, .906f, .83f);
        static Vector3 Size(float x = .37f, float y = .30f, float z = .26f) => new(x, y, z);

        static void SetRoom(Transform room, int index, TrainingGame game)
        {
            var floor = Mat("Surface " + index, new[] { 0x9fa6a0, 0x727884, 0x8d6350, 0xaa8b74, 0x3f525d, 0x9aa0a2, 0x9c968c }[index]);
            var accent = Mat("Feature wall " + index, new[] { 0x306365, 0x4c5660, 0x644f41, 0x516867, 0x294b66, 0x4f6a78, 0x5d6b58 }[index]);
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
            game.casualties[index] = MakeCasualty(room, index, Standing(index) ? ChairCasualty : FloorCasualty + (index == 3 ? Vector3.back * .74f : Vector3.zero));
            RoomFinishes(room, index);
            if (index == 0) Kitchen(room, game);
            if (index == 1) Workshop(room, game.casualties[1]);
            if (index == 2) Restaurant(room, game);
            if (index == 3) Living(room, game.casualties[3]);
            if (index == 4) Gym(room, game);
            if (index == 5) Laundry(room, game);
            if (index == 6) BreakRoom(room, game);
        }

        // Casualties who start on their feet (the others are found on the floor).
        static bool Standing(int index) => index < 3 || index == 6;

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
            var cone = Node(r, "Spill marker", Spot(-3.78f, 0, .55f));
            CautionPanels(cone);
            var marked = Node(r, "Caution zone dry edge", Spot(-3.88f, 0, 1.28f));
            HazardAt(r, "spillBarrier", cone.localPosition + Spot(0,.18f,0), Size(.26f,.33f,.25f), cone, marked);
            Cabinet(r, Spot(-4.85f, 0, 5.02f), 1.03f, 2.35f, metal);
            Cabinet(r, Spot(-2.5f, 0, 4.83f), 2.62f, .97f, cabinets);
            Cabinet(r, Spot(.60f, 0, 4.83f), 3.35f, .97f, cabinets);
            Cabinet(r, Spot(-2.2f, 1.78f, 5.04f), 2.86f, .72f, cabinets);
            Cabinet(r, Spot(1.25f, 1.78f, 5.04f), 2.70f, .72f, cabinets);
            Box(r, "Pale worktop", -.44f, 1.02f, 4.67f, 7.2f, .12f, .92f, paper, true);
            Box(r, "Island front", -.70f, .52f, .82f, 1.55f, 1.04f, .88f, teal, true);
            Box(r, "Island worktop", -.70f, 1.062f, .82f, 1.66f, .10f, .98f, paper, true);
            Box(r, "Sink basin", -.26f, 1.116f, .76f, .73f, .023f, .67f, metal);
            Box(r, "Basin recess", -.26f, 1.130f, .74f, .67f, .012f, .49f, dark);
            var faucet = StationAt(r, "faucet", Spot(.02f, 1.58f, .72f), StationKind.Action, Size(.48f, .35f, .21f));
            var chrome = Mat("Brushed faucet steel", 0xb8c7ca, .79f);
            Vector3 stem = Spot(0, -.45f, .29f);
            CurvedSpout(faucet.transform, chrome);
            Shape(faucet.transform, "Faucet base", stem + Spot(0,.010f,0), Size(.095f,.035f,.095f), chrome, PrimitiveType.Cylinder);
            Box(faucet.transform, "Tap lever", .047f, -.304f, .258f, .108f, .022f, .032f, chrome);
            var water = Node(faucet.transform, "Running water emitter", Spot(0, -.103f, -.035f));
            water.localRotation = Quaternion.Euler(90, 0, 0);
            var system = water.gameObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.startLifetime = .14f;
            main.startSpeed = 1.10f;
            main.startSize = .008f;
            main.startColor = new Color(.66f, .90f, 1, .92f);
            main.gravityModifier = .44f;
            var emission = system.emission;
            emission.rateOverTime = 100;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5;
            shape.radius = .009f;
            var droplets = system.GetComponent<ParticleSystemRenderer>();
            droplets.renderMode = ParticleSystemRenderMode.Stretch;
            droplets.lengthScale = 2;
            droplets.velocityScale = .09f;
            droplets.sharedMaterial = Fluid("Water droplet", 0x9cdcf1, .52f, true);
            faucet.water = system;
            var stream = Node(faucet.transform, "Water stream", Spot(0, -.097f, -.035f)).gameObject.AddComponent<LineRenderer>();
            stream.useWorldSpace = false;
            stream.positionCount = 6;
            stream.SetPositions(new[] { Vector3.zero, Spot(0, -.05f, 0), Spot(0, -.10f, -.001f), Spot(0, -.15f, -.002f), Spot(0, -.20f, -.004f), Spot(0, -.25f, -.006f) });
            TaperStream(stream, .0115f, .0068f);
            stream.enabled = false;
            faucet.waterStream = stream;
            var kitchenCasualty = game.casualties[0];
            kitchenCasualty.coolingTarget = Node(r, "Water to skin contact", faucet.transform.localPosition + Spot(0, -.265f, -.035f));
            kitchenCasualty.coolingFeet = Node(r, "Casualty stance at sink", Spot(.42f, 0, .82f));
            kitchenCasualty.coolingFeet.localEulerAngles = Spot(0, 127, 0);
            kitchenCasualty.treatmentView.localPosition = Spot(-.39f, 1.96f, .03f);
            kitchenCasualty.waterImpact = Node(r, "Water impact on forearm", kitchenCasualty.coolingTarget.localPosition);
            kitchenCasualty.splashes = TreatmentParticles(kitchenCasualty.waterImpact, "Water rebound", .013f, .17f, droplets.sharedMaterial, 45);
            kitchenCasualty.splashes.Play();
            Swirl(kitchenCasualty.waterImpact, "Foam where the stream lands", Spot(0, .004f, 0), "FoamRing", new Color(1, 1, 1, .75f), .045f, 220, 26);
            // Plughole with water swirling into it while the tap runs (a child of the emitter, so it starts and stops with it).
            // One drain position shared with the recessed bowl (Dressing.KitchenIsland), so the swirl is centred on it.
            Vector3 plug = SinkDrain;
            Shape(r, "Plughole", plug + Spot(0, .0012f, 0), Size(.046f, .001f, .046f), chrome, PrimitiveType.Cylinder);
            Shape(r, "Plughole grate", plug + Spot(0, .0018f, 0), Size(.030f, .001f, .030f), dark, PrimitiveType.Cylinder);
            var drain = Swirl(water, "Water swirling into the drain", water.InverseTransformPoint(r.TransformPoint(plug + Spot(0, .0035f, 0))),
                "DrainSwirl", new Color(.85f, .95f, 1, .55f), .11f, -260, 4);
            var drainMain = drain.main;
            drainMain.playOnAwake = false;
            drainMain.startLifetime = 1.4f;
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
            JewelryDish(r, kitchenCasualty, Spot(-1.18f, 1.112f, .55f));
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
            MountWorkshopTools(r);
            WorkshopSafety(r);
            for (int i = 0; i < 3; i++)
            {
                Cabinet(r, Spot(-4.35f, i * .50f, 4.95f), 1.64f, .49f, concrete);
                Box(r, "Parts bin", 4.32f, .27f + i * .52f, 4.61f, 1.34f, .5f, .78f, i % 2 == 0 ? navy : teal, true);
            }
            Table(r, Spot(-3.3f, 0, .73f), 1.53f, .86f, concrete, 1.07f);
            Instance(dressingPrefab, r, Spot(-3.62f, 1.18f, .55f));
            var gloves = StationAt(r, "gloves", Spot(-2.99f, 1.18f, .55f), StationKind.Gloves, Size(.32f, .14f, .23f));
            Box(gloves.transform, "Nitrile glove dispenser", 0, 0, 0, .30f, .108f, .20f, glass);
            Box(gloves.transform, "Dispenser aperture", 0, .056f, 0, .115f, .006f, .06f, dark);
            // The next glove's cuff pulled up through the aperture.
            if (!nitrileHand) HandMaterials();
            var dispensed = Node(gloves.transform, "Visible nitrile glove", Spot(0, .066f, 0));
            Shape(dispensed, "Glove cuff", Spot(0, .012f, 0), Size(.07f, .03f, .012f), nitrileHand, PrimitiveType.Sphere);
            var fold = Shape(dispensed, "Glove fold", Spot(.012f, .028f, .004f), Size(.05f, .028f, .01f), nitrileHand, PrimitiveType.Sphere);
            fold.localEulerAngles = Spot(0, 0, 24);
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
                Seat(Node(r, "Chair at table", Spot(x, 0, z + .76f)), Vector3.zero, ruby);
                var opposite = Node(r, "Chair facing table", Spot(x, 0, z - .76f));
                opposite.localEulerAngles = Spot(0, 180, 0);
                Seat(opposite, Vector3.zero, navy);
                Box(r, "Meal tray", x, .885f, z, .44f, .035f, .31f, dark);
                Shape(r, "Plate", Spot(x, .911f, z), Size(.26f, .030f, .26f), chalk, PrimitiveType.Cylinder);
                Shape(r, "Bread roll", Spot(x, .95f, z), Size(.11f, .066f, .12f), gold, PrimitiveType.Sphere);
            }
            StationAt(r, "airway", ChairCasualty + Spot(0, 1.58f, -.30f), StationKind.Choice, Size(.44f, .31f, .26f));
            var actor = game.casualties[2];
            AnatomyStation(r, "blow", actor.backContact, StationKind.Action, Size(.23f,.18f,.17f));
            AnatomyStation(r, "thrust", actor.thrustContact, StationKind.Action, Size(.24f,.18f,.17f));
            var obstruction = Node(r, "Chair obstructing rear access", ChairCasualty + Spot(.07f, 0, .95f));
            Seat(obstruction, Vector3.zero, ruby);
            var park = Node(r, "Chair parking position", ChairCasualty + Spot(1.21f, 0, 1.16f));
            park.localEulerAngles = Spot(0, 18, 0);
            HazardAt(r, "clearChair", obstruction.localPosition + Spot(0,.58f,-.06f), Size(.47f,.39f,.5f), obstruction, park);
            StationAt(r, "monitor", ChairCasualty + Spot(-.41f, 1.31f, -.02f), StationKind.Action, Size(.25f, .29f, .29f));
            game.chokingCpr = StationAt(r, "chokeCpr", ChairCasualty + Spot(0, .37f, 1.22f), StationKind.Rhythm, Size(.47f, .39f, .40f));
            game.chokingCpr.gameObject.SetActive(false);
        }

        static void Living(Transform r, CasualtyActor actor)
        {
            Box(r, "Woven rug", .26f, .008f, 1.81f, 5.97f, .016f, 4.45f, Mat("Sage carpet", 0x7c8c78));
            Box(r, "Sofa base", -.31f, .31f, 4.38f, 3.42f, .59f, 1.16f, navy, true);
            Box(r, "Sofa back", -.31f, .78f, 4.83f, 3.42f, .79f, .31f, navy);
            for (int i = 0; i < 3; i++) Box(r, "Seat cushion", -1.42f + i * 1.1f, .62f, 4.28f, 1.02f, .18f, .86f, teal);
            for (int i = -1; i <= 1; i += 2) Box(r, "Sofa arm", -.31f + i * 1.66f, .69f, 4.34f, .30f, .50f, 1.05f, navy);
            var sideTable = Node(r, "Table in recovery work area", Spot(1.69f, 0, 2.78f));
            Table(sideTable, Vector3.zero, .85f, .63f, warmWood, .45f);
            var tableParking = Node(r, "Side table safe position", Spot(2.36f, 0, 3.52f));
            HazardAt(r, "clearTable", sideTable.localPosition + Spot(0,.50f,-.08f), Size(.77f,.15f,.54f),
                sideTable, tableParking);
            Box(r, "TV console cabinet", -4.7f, .29f, -.18f, 1.37f, .58f, 2.41f, warmWood, true);
            Box(r, "Flat panel television", -4.77f, 1.12f, -.18f, .13f, .91f, 1.65f, dark);
            Box(r, "Display glass", -4.69f, 1.12f, -.18f, .031f, .82f, 1.55f, glass);
            Shape(r, "Floor lamp shade", Spot(-3.54f, 1.82f, 4.55f), Size(.50f, .35f, .50f), paper, PrimitiveType.Cylinder);
            Box(r, "Floor lamp stand", -3.54f, .81f, 4.55f, .08f, 1.62f, .08f, metal);
            var reading = Node(r, "Warm reading light", Spot(-3.54f, 1.57f, 4.55f)).gameObject.AddComponent<Light>();
            reading.color = new Color(1, .76f, .48f);
            reading.intensity = 1.1f;
            reading.range = 4.4f;
            AnatomyStation(r, "response", actor.shoulderContact, StationKind.Action, Size(.15f,.17f,.16f));
            AnatomyStation(r, "breathing", actor.breathingContact, StationKind.Choice, Size(.21f,.19f,.16f));
            AnatomyStation(r, "recovery", actor.hipContact, StationKind.Action, Size(.19f,.19f,.23f));
            AnatomyStation(r, "monitor", actor.breathingContact, StationKind.Action, Size(.21f,.19f,.16f)).gameObject.SetActive(false);
        }

        static Station AnatomyStation(Transform room, string key, Transform contact, StationKind kind, Vector3 size)
        {
            var station = StationAt(room, key, room.InverseTransformPoint(contact.position), kind, size);
            station.contact = contact;
            return station;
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
            GymEquipment(r);
            var loose = Node(r, "Loose weight at resuscitation area", FloorCasualty + Spot(.85f,-.15f,.46f));
            Kettlebell(loose, Vector3.zero, .98f);
            var parking = Node(r, "Stowed loose weight", Spot(2.71f, 0, 1.16f));
            HazardAt(r, "clearWeights", loose.localPosition + Spot(0,.13f,0), Size(.27f,.27f,.25f), loose, parking);
            Cabinet(r, Spot(3.52f, 0, 1.06f), 1.29f, .97f, ruby);
            Cross(r, Spot(3.52f, .52f, .74f), .32f, chalk);
            game.aedHome = Node(r, "AED cabinet docking point", Spot(3.52f, 1.047f, .97f));
            game.aedBesideCasualty = Node(r, "AED on floor next to casualty", FloorCasualty + Spot(-.59f, -.048f, .89f));
            game.aedBesideCasualty.localRotation = Quaternion.Euler(0, -92, 0);
            game.aedTrainer = Instance(aedPrefab, r, game.aedHome.localPosition);
            Sign(r, "aed", Spot(3.52f, 1.68f, .78f), .031f);
            var actor = game.casualties[4];
            game.gymResponse = AnatomyStation(r, "response", actor.shoulderContact, StationKind.Action, Size(.15f,.17f,.16f));
            game.gymBreathing = AnatomyStation(r, "breathing", actor.breathingContact, StationKind.Choice, Size(.21f,.19f,.16f));
            game.gymCompression = AnatomyStation(r, "cpr", actor.sternum, StationKind.Rhythm, Size(.17f,.22f,.16f));
            SetAedSites(actor, game.aedTrainer.GetComponent<AedTrainer>());
        }
    }
}


