using UnityEngine;

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        static void TubeMesh(Transform parent, string name, Vector3[] path, float radius, Material material)
        {
            const int sides = 16;
            var vertices = new Vector3[path.Length * sides];
            var faces = new System.Collections.Generic.List<int>();
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 tangent = (path[Mathf.Min(i+1,path.Length-1)] - path[Mathf.Max(0,i-1)]).normalized;
                Vector3 axis = Vector3.Cross(tangent, Mathf.Abs(tangent.x) < .9f ? Vector3.right : Vector3.forward).normalized;
                Vector3 other = Vector3.Cross(tangent,axis);
                for (int j = 0; j < sides; j++)
                {
                    float angle = j * 2 * Mathf.PI / sides;
                    int a = i*sides+j, b = i*sides+(j+1)%sides;
                    vertices[a] = path[i] + radius * (axis*Mathf.Cos(angle)+other*Mathf.Sin(angle));
                    if (i+1 < path.Length) faces.AddRange(new[] {a,b,b+sides,a,b+sides,a+sides});
                }
            }
            AttachMesh(parent,name,vertices,faces.ToArray(),material);
        }

        static void AttachMesh(Transform parent,string name,Vector3[] vertices,int[] faces,Material material)
        {
            string path = Generated + "/" + name + ".asset";
            var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh = new Mesh(); UnityEditor.AssetDatabase.CreateAsset(mesh,path); }
            mesh.Clear(); mesh.vertices = vertices; mesh.triangles = faces; mesh.RecalculateNormals();
            mesh.RecalculateBounds(); UnityEditor.EditorUtility.SetDirty(mesh);
            var part = Node(parent,name,Vector3.zero);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        static void CurvedSpout(Transform faucet, Material chrome)
        {
            var path = new System.Collections.Generic.List<Vector3> { Spot(0,-.45f,.29f) };
            for (int i=0;i<=32;i++)
            {
                float a = Mathf.PI*i/32;
                path.Add(Spot(0,-.030f+.16f*Mathf.Sin(a),.1275f+.1625f*Mathf.Cos(a)));
            }
            path.Add(Spot(0,-.103f,-.035f));
            TubeMesh(faucet,"Continuous faucet spout",path.ToArray(),.019f,chrome);
        }

        static void CautionPanels(Transform sign)
        {
            foreach(int side in new[] {-1,1})
            {
                var panel = Node(sign,"Folding warning panel",Spot(0,.23f,side*.060f));
                // Both outward faces use local negative Z.
                panel.localRotation=Quaternion.Euler(0,side<0?0:180,0)*Quaternion.Euler(14,0,0);
                Box(panel,"Yellow panel",0,0,0,.29f,.46f,.018f,gold);
                Box(panel,"Grip recess",0,.176f,-.010f,.115f,.027f,.005f,dark);
                Shape(panel,"Pictogram head",Spot(.029f,.074f,-.014f),Size(.037f,.037f,.007f),dark,PrimitiveType.Sphere);
                void Stroke(float x,float y,float length,float angle)
                {
                    Box(panel,"Slipping person",x,y,-.014f,.016f,length,.006f,dark).localEulerAngles=Spot(0,0,angle);
                }
                Stroke(.006f,.022f,.079f,-32); Stroke(-.028f,.021f,.061f,-62);
                Stroke(.046f,.024f,.066f,62); Stroke(-.049f,-.022f,.078f,-79);
                Stroke(-.085f,-.043f,.052f,15); Stroke(.004f,-.053f,.083f,40);
                Stroke(.046f,-.079f,.067f,-75); Stroke(0,-.116f,.20f,90);
            }
        }

        static void Handsaw(Transform tool)
        {
            var points = new System.Collections.Generic.List<Vector3>();
            var faces = new System.Collections.Generic.List<int>();
            for(int i=0;i<=48;i++)
            {
                float t=i/48f, y=Mathf.Lerp(-.11f,.245f,t);
                points.Add(Spot(-.08f+.04f*t,y,-.031f));
                points.Add(Spot(.064f-.048f*t+(i%2==0?0:.012f),y,-.031f));
                if(i==48)continue;
                int a=i*2;
                faces.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3,a+1,a+2,a,a+3,a+2,a+1});
            }
            AttachMesh(tool,"Tapered toothed steel blade",points.ToArray(),faces.ToArray(),metal);
            var grip=new Vector3[33];
            for(int i=0;i<grip.Length;i++)
            {
                float angle=i*Mathf.PI/16;
                grip[i]=Spot(.012f+.072f*Mathf.Cos(angle),-.157f+.056f*Mathf.Sin(angle),-.035f);
            }
            TubeMesh(tool,"Beech saw grip",grip,.017f,warmWood);
            for(int i=0;i<2;i++) Shape(tool,"Brass rivet",Spot(-.034f+i*.07f,-.110f,-.048f),Size(.015f,.015f,.008f),gold,PrimitiveType.Sphere);
        }

        static SceneHazard HazardAt(Transform room, string key, Vector3 position, Vector3 size, Transform prop = null, Transform destination = null)
        {
            var station = StationAt(room, key, position, StationKind.Hazard, size);
            var hazard = station.gameObject.AddComponent<SceneHazard>();
            station.hazard = hazard;
            hazard.prop = prop;
            hazard.clearedPosition = destination;
            return hazard;
        }

        static void WorkshopSafety(Transform room)
        {
            var bay = Node(room, "Workshop motor controls", Spot(-4.40f, 0, 2.65f));
            // The cabinet table saw that caused the laceration (Tools/injury_props.py). Its emergency stop is
            // on the switch box under the front rail; the amber running lamp goes out once it is pressed.
            foreach (var (centre, size) in new[] { (Spot(0, .49f, 0), Size(.64f, .98f, .60f)), (Spot(0, 1.015f, 0), Size(1.04f, .04f, .75f)) })
            {
                var solid = bay.gameObject.AddComponent<BoxCollider>();
                solid.center = centre;
                solid.size = size;
            }
            var saw = TableSaw(bay);
            var stop = HazardAt(room, "machineStop", room.InverseTransformPoint(bay.TransformPoint(.40f, .945f, -.52f)), Size(.16f, .16f, .12f));
            stop.warning = PartOf(saw, "Running indicator").gameObject;
            Sign(bay, "machineStop", Spot(0, 1.60f, -.19f), .009f);
            Box(bay, "Stop sign board", 0, 1.60f, -.18f, .55f, .12f, .016f, navy);
            Box(bay, "Stop sign post", 0, 1.24f, -.17f, .03f, .62f, .03f, metal);
        }

        static void MountWorkshopTools(Transform room)
        {
            for (int slot = 0; slot < 8; slot++)
            {
                float x = -2.76f + .79f * slot;
                var tool = Node(room, "Pegboard tool " + slot, Spot(x, 1.96f, 5.32f));
                Box(room, "Steel hook", x, 2.14f, 5.36f, .15f, .039f, .10f, metal);
                if (slot is 0 or 1)
                {
                    Box(tool, "Rubber hammer handle", 0, -.09f, -.011f, .058f, .31f, .045f, dark);
                    Box(tool, "Machined hammer head", 0, .072f, -.015f, .27f,.084f,.095f, metal);
                    Box(tool, "Curved claw", .127f, .055f, -.015f, .105f,.043f,.093f, metal).localEulerAngles = Spot(0,0,-19);
                }
                else if (slot is 2 or 3)
                {
                    Shape(tool, "Screwdriver grip", Spot(0,-.087f,-.03f), Size(.068f,.15f,.058f), slot == 2 ? ruby : teal, PrimitiveType.Sphere);
                    Box(tool, "Steel screwdriver shaft", 0, .065f, -.02f, .032f, .212f, .028f, metal);
                }
                else if (slot == 4)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        Box(tool, "Pliers grip", side*.065f,-.102f,-.025f,.057f,.202f,.055f,ruby).localEulerAngles = Spot(0,0,side*19);
                        Box(tool, "Pliers jaw", side*.026f,.065f,-.022f,.046f,.16f,.04f,metal).localEulerAngles = Spot(0,0,side*-12);
                    }
                    Shape(tool, "Rivet", Spot(0,.01f,-.055f), Size(.074f,.074f,.028f), metal, PrimitiveType.Sphere);
                }
                else if (slot == 5)
                {
                    Box(tool, "Spanner shank", 0, -.054f,-.018f,.05f,.265f,.035f,metal);
                    foreach (int side in new[] { -1, 1 })
                        Box(tool, "Open jaw", side*.044f,.109f,-.018f,.045f,.112f,.035f,metal).localEulerAngles = Spot(0,0,side*-13);
                    Box(tool, "Jaw bridge", 0,.071f,-.018f,.108f,.035f,.034f,metal);
                }
                else if (slot == 6)
                {
                    Handsaw(tool);

                }
                else
                {
                    Box(tool, "Clamp spine", -.086f,0,-.018f,.045f,.275f,.05f,navy);
                    Box(tool, "Clamp top jaw", -.021f,.111f,-.020f,.16f,.047f,.052f,navy);
                    Box(tool, "Clamp lower jaw", -.021f,-.111f,-.020f,.16f,.047f,.052f,navy);
                    Box(tool, "Threaded clamp screw", .042f,-.137f,-.023f,.029f,.10f,.03f,metal);
                }
            }
        }

        static void GymEquipment(Transform room)
        {
            var bench = Node(room, "Barbell training bench", Spot(-3.42f, 0, 2.31f));
            Table(bench, Vector3.zero, .53f, 1.37f, dark, .47f);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(bench, "Rack upright", .61f * side,.84f,.51f,.088f,1.68f,.09f,metal,true);
                Box(bench, "Rack foot", .61f * side,.046f,.44f,.13f,.092f,.64f,navy);
                Shape(bench, "Loaded barbell weight", Spot(.72f*side,1.29f,.46f), Size(.37f,.041f,.37f), dark, PrimitiveType.Cylinder)
                    .localEulerAngles = Spot(0,0,90);
            }
            Box(bench, "Barbell shaft", 0,1.29f,.46f,1.59f,.036f,.036f,metal);
            Box(bench, "Rack cradle", 0,1.24f,.50f,1.44f,.071f,.09f,navy);

            var bike = Node(room, "Stationary training bicycle", Spot(4.23f, 0, 2.65f));
            Box(bike, "Bike front floor rail", 0,.047f,-.44f,.59f,.09f,.14f,dark,true);
            Box(bike, "Bike rear floor rail", 0,.047f,.43f,.59f,.09f,.14f,dark,true);
            Shape(bike, "Bike enclosed flywheel", Spot(0,.34f,-.16f), Size(.61f,.079f,.61f), navy, PrimitiveType.Cylinder).localEulerAngles = Spot(0,0,90);
            Box(bike, "Bike frame", 0,.45f,.05f,.088f,.723f,.12f,metal).localEulerAngles = Spot(-31,0,0);
            Box(bike, "Saddle post", 0,.64f,.28f,.06f,.48f,.06f,metal);
            Shape(bike, "Bike saddle", Spot(0,.906f,.29f), Size(.27f,.07f,.34f), dark, PrimitiveType.Sphere);
            Box(bike, "Bike steering post", 0,.72f,-.37f,.085f,.81f,.09f,metal).localEulerAngles = Spot(-14,0,0);
            Box(bike, "Bike handlebar", 0,1.11f,-.47f,.49f,.067f,.072f,dark);
            Box(bike, "Bike centre cover", 0,.32f,.05f,.19f,.32f,.36f,concrete,true);

            var shelf = Node(room, "Kettlebell station", Spot(3.92f, 0, -2.14f));
            Table(shelf, Vector3.zero, 1.61f, .55f, metal, .25f);
            for (int i = 0; i < 3; i++)
                Kettlebell(shelf, Spot(-.45f + i * .45f, .30f, -.042f), 1 + i * .16f);
        }

        static void Kettlebell(Transform parent, Vector3 at, float scale)
        {
            var handle = Node(parent, "Kettlebell", at);
            handle.localScale = Vector3.one * scale;
            Shape(handle, "Cast iron body", Spot(0,.088f,0), Size(.21f,.178f,.19f), dark, PrimitiveType.Sphere);
            foreach (float side in new[] { -1f, 1f })
                Box(handle, "Handle shoulder", side * .060f,.185f,0,.035f,.109f,.036f,metal);
            Box(handle, "Handle grip", 0,.229f,0,.153f,.033f,.042f,metal);
        }
    }
}
