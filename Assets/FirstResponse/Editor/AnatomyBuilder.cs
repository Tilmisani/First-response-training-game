using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        static void BindAnatomy(CasualtyActor actor, SkinnedMeshRenderer body, Transform left, Transform right, SkinnedMeshRenderer outfit)
        {
            var rig = actor.rig;
            actor.breathingContact = Node(rig, "Upper chest breathing landmark", Spot(0, 1.37f, -.09f));
            actor.shoulderContact = Node(rig, "Shoulder response landmark", Spot(-.165f, 1.43f, -.024f));
            actor.hipContact = Node(rig, "Hip recovery landmark", Spot(.165f, .97f, -.047f));
            actor.backContact = Node(rig, "Between shoulder blades", Spot(0, 1.36f, .12f));
            actor.thrustContact = Node(rig, "Rescuer position behind waist", Spot(0, 1.10f, .14f));
            var frame = actor.bodySurface = actor.gameObject.AddComponent<SkinSurface>();
            frame.source = body;
            frame.frame = rig;
            var marks = new List<SkinSurface.Mark>();
            var baked = new Mesh();
            body.BakeMesh(baked);
            var points = baked.vertices.Select(point => body.transform.position + body.transform.rotation * point).ToArray();
            var indices = baked.triangles;
            var textureCoords = baked.uv;

            bool Bind(Transform target, Vector3 estimate, Vector3 outward, float offset, out Vector2 uv)
            {
                uv = default;
                Vector3 origin = estimate + outward * .50f;
                Vector3 direction = -outward;
                float closest = .86f;
                int vertex = -1;
                Vector3 weights = Vector3.zero;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 v0 = points[indices[i]];
                    Vector3 edge1 = points[indices[i + 1]] - v0;
                    Vector3 edge2 = points[indices[i + 2]] - v0;
                    Vector3 h = Vector3.Cross(direction, edge2);
                    float denominator = Vector3.Dot(edge1, h);
                    if (Mathf.Abs(denominator) < .0000001f) continue;
                    float inverse = 1 / denominator;
                    Vector3 diff = origin - v0;
                    float u = Vector3.Dot(diff, h) * inverse;
                    if (u < 0 || u > 1) continue;
                    Vector3 q = Vector3.Cross(diff, edge1);
                    float v = Vector3.Dot(direction, q) * inverse;
                    if (v < 0 || u + v > 1) continue;
                    float t = Vector3.Dot(edge2, q) * inverse;
                    if (t <= 0 || t >= closest) continue;
                    closest = t;
                    vertex = i;
                    weights = new Vector3(1 - u - v, u, v);
                }
                if (vertex < 0) return false;
                var binding = new SkinSurface.Binding { a = indices[vertex], b = indices[vertex+1], c = indices[vertex+2], weights = weights };
                Vector3 normal = Vector3.Cross(points[binding.b] - points[binding.a], points[binding.c] - points[binding.a]).normalized;
                if (Vector3.Dot(normal, outward) < 0) normal = -normal;
                target.position = origin + direction * closest + normal * offset;
                Vector3 tangent = Vector3.ProjectOnPlane(rig.up, normal).normalized;
                if (tangent.sqrMagnitude < .1f) tangent = rig.right;
                target.rotation = Quaternion.LookRotation(tangent, normal);
                marks.Add(new SkinSurface.Mark { target = target, binding = binding, longitudinal = Vector3.up, offset = offset });
                if (textureCoords.Length == points.Length)
                    uv = textureCoords[binding.a] * weights.x + textureCoords[binding.b] * weights.y + textureCoords[binding.c] * weights.z;
                return true;
            }

            var shoulderCenter = (left.position + right.position) * .5f;
            Vector3 front = -rig.forward;
            Vector3 upperChest = shoulderCenter - rig.up * .10f;
            Vector3 midChest = shoulderCenter - rig.up * .235f;
            Bind(actor.breathingContact, upperChest, front, .012f, out _);
            Bind(actor.shoulderContact, Vector3.Lerp(shoulderCenter, right.position, .83f), front, .01f, out _);
            Bind(actor.hipContact, rig.TransformPoint(.15f, .99f, 0), front, .02f, out _);
            Bind(actor.backContact, upperChest, -front, .014f, out _);
            Bind(actor.thrustContact, midChest - rig.up * .22f, -front, .028f, out _);
            if (actor.sternum)
            {
                actor.sternum.SetParent(rig, true);
                if (!Bind(actor.sternum, midChest, front, .014f, out _))
                    actor.sternum.SetPositionAndRotation(midChest + front * .11f, Quaternion.LookRotation(rig.up, front));
            }

            if (actor.injuryContact && actor.forearm && actor.wrist)
            {
                var center = actor.room == 5 ? HandCentre(actor) : Vector3.Lerp(actor.forearm.position, actor.wrist.position, .57f);
                if (Bind(actor.injuryContact, center, front, .003f, out Vector2 uv))
                {
                    marks[^1].axisStart = actor.forearm;
                    marks[^1].axisEnd = actor.wrist;
                    PaintWound(body, actor.room, uv);
                }
                actor.woundView = Node(actor.transform.parent, "Wound assessment viewpoint",
                    actor.transform.localPosition + Spot(.63f, 1.54f, -.78f));
            }

            if (actor.room == 4)
            {
                actor.padRight = Node(rig, "Upper right chest surface", Spot(-.13f, 1.36f, -.11f));
                actor.padLeft = Node(rig, "Lower left ribs surface", Spot(.18f, 1.14f, -.07f));
                Vector3 victimLeft = Vector3.ProjectOnPlane(left.position - right.position, rig.up).normalized;
                Vector3 rightChest = shoulderCenter - victimLeft * .071f - rig.up * .14f;
                var leftRibs = shoulderCenter + victimLeft * .092f - rig.up * .266f;
                if (!Bind(actor.padRight, rightChest, front, .005f, out _) ||
                    !Bind(actor.padLeft, leftRibs, front, .006f, out _))
                    throw new System.InvalidOperationException("AED surface landmarks missed the skinned chest");
                SplitShirt(actor, outfit);
            }

            frame.marks = marks.ToArray();
            Object.DestroyImmediate(baked);
        }

        static void SplitShirt(CasualtyActor actor, SkinnedMeshRenderer outfit)
        {
            var original = outfit.sharedMesh;
            var vertices = original.vertices;
            var triangles = original.triangles;
            var groups = Enumerable.Range(0, vertices.Length).ToArray();
            int FindGroup(int index)
            {
                while (groups[index] != index)
                {
                    groups[index] = groups[groups[index]];
                    index = groups[index];
                }
                return index;
            }
            void Connect(int a, int b) => groups[FindGroup(a)] = FindGroup(b);

            // Weld coincident positions across UV seams before tracing garment components.
            var welded = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                var key = Vector3Int.RoundToInt(vertices[i] * 1000000);
                if (welded.TryGetValue(key, out int other)) Connect(i, other);
                else welded.Add(key, i);
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Connect(triangles[i], triangles[i + 1]);
                Connect(triangles[i], triangles[i + 2]);
            }
            var components = triangles.GroupBy(FindGroup).OrderByDescending(group => group.Count()).ToArray();
            Require(components.Length >= 2 && components[1].Count() > 1000, "separate shirt and trouser meshes");
            int shirtGroup = components[0].Key;
            var shirt = triangles.Where(vertex => FindGroup(vertex) == shirtGroup).ToList();
            var trousers = triangles.Where(vertex => FindGroup(vertex) != shirtGroup).ToList();
            Mesh SavePart(string part, List<int> indices)
            {
                string path = Generated + "/" + part + ".asset";
                var copy = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                var value = Object.Instantiate(original);
                value.subMeshCount = 1;
                value.SetTriangles(indices, 0, false);
                if (copy)
                {
                    EditorUtility.CopySerialized(value, copy);
                    Object.DestroyImmediate(value);
                    return copy;
                }
                AssetDatabase.CreateAsset(value, path);
                return value;
            }
            var materials = outfit.sharedMaterials;
            outfit.sharedMesh = SavePart("Gym casualty trousers", trousers);
            outfit.sharedMaterials = new[] { materials[0] };
            var child = Node(outfit.transform, "Openable training shirt", Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
            child.sharedMesh = SavePart("Gym casualty shirt", shirt);
            child.sharedMaterials = new[] { materials[0] };
            child.bones = outfit.bones;
            child.rootBone = outfit.rootBone;
            child.localBounds = outfit.localBounds;
            child.updateWhenOffscreen = true;
            actor.removableShirt = child;
        }

        static void PaintWound(SkinnedMeshRenderer body, int room, Vector2 woundUv)
        {
            var original = body.sharedMaterial;
            if (!(original.mainTexture is Texture2D source)) return;
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!image.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(source))))
            {
                Object.DestroyImmediate(image);
                return;
            }

            int cx = Mathf.RoundToInt(woundUv.x * image.width);
            int cy = Mathf.RoundToInt(woundUv.y * image.height);
            int rx = Mathf.Max(6, image.width / (room == 0 ? 34 : room == 5 ? 64 : 48));
            int ry = Mathf.Max(5, image.height / (room == 0 ? 44 : room == 5 ? 64 : 76));
            for (int y = -ry; y <= ry; y++)
            {
                for (int x = -rx; x <= rx; x++)
                {
                    int px = cx + x, py = cy + y;
                    if (px < 0 || py < 0 || px >= image.width || py >= image.height) continue;
                    float u = x / (float)rx, v = y / (float)ry;
                    float colors = Mathf.PerlinNoise(px * .23f, py * .21f);
                    float edge = Mathf.Clamp01((.90f - Mathf.Sqrt(u * u + v * v) + .19f * (colors - .4f)) * 2.7f);
                    float cut = Mathf.Clamp01(1 - Mathf.Abs(v - u * .35f - Mathf.Sin(u * 9) * .08f) * 7);
                    Color skin = image.GetPixel(px, py);
                    float radius = Mathf.Sqrt(u * u + v * v);
                    Color tint = room == 0 ? new Color(.68f, .23f + colors * .16f, .20f + colors * .12f) :
                        room == 5 ? ElectricalBurn(radius, colors) :
                        Color.Lerp(new Color(.60f, .15f, .12f), new Color(.24f, .037f, .039f), cut);
                    float strength = room == 0 ? edge * .63f : room == 5 ? Mathf.Clamp01((1.05f - radius + .15f * (colors - .4f)) * 3f) * .92f :
                        edge * (.22f + cut * .70f);
                    image.SetPixel(px, py, Color.Lerp(skin, tint, strength));
                }
            }
            image.Apply();
            string path = Generated + "/Forearm detail " + room + ".png";
            System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var material = Mat("Casualty forearm detail " + room, 0xffffff, .18f);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            EditorUtility.SetDirty(material);
            body.sharedMaterials = Enumerable.Repeat(material, body.sharedMaterials.Length).ToArray();
        }

        // Electrical entry burn: a small charred, depressed centre, a pale grey-yellow coagulated ring
        // and a red inflamed margin (the external mark is often small compared with the internal injury).
        static Color ElectricalBurn(float radius, float noise)
        {
            if (radius < .32f) return Color.Lerp(new Color(.16f, .12f, .10f), new Color(.30f, .24f, .20f), noise);
            if (radius < .62f) return Color.Lerp(new Color(.78f, .72f, .58f), new Color(.66f, .60f, .50f), noise);
            return Color.Lerp(new Color(.72f, .30f, .24f), new Color(.80f, .42f, .34f), noise);
        }

        static void SetAedSites(CasualtyActor actor, AedTrainer device)
        {
            device.sites = new[] { actor.padRight, actor.padLeft };
            device.outlines = new GameObject[2];
            device.attached = new GameObject[2];
            device.leads = new LineRenderer[2];
            var leadMaterial = Mat("AED lead insulation", 0x343b42, .18f);
            var guide = Mat("AED centre outline", 0x4af0d5, 0, "Unlit/Color");
            for (int i = 0; i < 2; i++)
            {
                var site = device.sites[i];
                var ring = Node(site, "AED attachment guide", Spot(0, .006f, 0));
                ring.localEulerAngles = Spot(0, i == 1 ? 90 : 0, 0);
                foreach (int sign in new[] { -1, 1 })
                {
                    Box(ring, "Long edge", sign * .048f, 0, 0, .004f, .003f, .128f, guide);
                    Box(ring, "Short edge", 0, 0, sign * .064f, .096f, .003f, .004f, guide);
                }
                device.outlines[i] = ring.gameObject;
                ring.gameObject.SetActive(false);
                var pad = Electrode(site, "Attached electrode", Spot(0, .008f, 0));
                pad.localEulerAngles = Spot(0, i == 1 ? -90 : 0, 0);
                device.attached[i] = pad.gameObject;
                pad.gameObject.SetActive(false);
                var lead = Node(actor.transform.parent, "Electrode lead", Vector3.zero).gameObject.AddComponent<LineRenderer>();
                lead.sharedMaterial = leadMaterial;
                lead.useWorldSpace = true;
                lead.startWidth = .007f;
                lead.endWidth = .007f;
                lead.numCornerVertices = 4;
                lead.positionCount = 4;
                lead.enabled = false;
                device.leads[i] = lead;
            }
            device.cursorPad = Electrode(actor.transform.parent, "Held electrode preview", Vector3.zero);
            device.cursorPad.gameObject.SetActive(false);
            device.prep = StationAt(actor.transform.parent, "bareChest", actor.breathingContact.position - actor.transform.parent.position,
                StationKind.PrepareChest, Size(.29f, .25f, .18f));
            device.prep.contact = actor.breathingContact;
            device.prep.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(device);
        }

        static void FormDressing(Transform dressing, int room, Material cloth)
        {
            string path = Generated + "/Dressing contour " + room + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = dressing.name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            const int samples = 24;
            var points = new Vector3[(samples + 1) * 2];
            var uv = new Vector2[points.Length];
            var faces = new List<int>();
            float sweep = room == 0 ? 1.30f : Mathf.PI + .056f;
            float radius = room == 0 ? .037f : .034f;
            for (int i = 0; i <= samples; i++)
            {
                float along = i / (float)samples;
                float angle = Mathf.Lerp(-sweep, sweep, along);
                float x = Mathf.Sin(angle) * radius;
                float y = (Mathf.Cos(angle) - 1) * radius + .007f + .0013f * Mathf.Sin(i * 1.68f);
                float edge = .055f + Mathf.Sin(i * 1.47f) * .0018f;
                points[i * 2] = Spot(x, y, -edge);
                points[i * 2 + 1] = Spot(x, y, edge);
                uv[i * 2] = new Vector2(along, 0);
                uv[i * 2 + 1] = new Vector2(along, 1);
                if (i == samples) continue;
                int a = i * 2;
                faces.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
            }
            mesh.Clear();
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = faces.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            dressing.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            dressing.gameObject.AddComponent<MeshRenderer>().sharedMaterial = cloth;
        }

        static void MakeGlove(Transform hand, Material nitrile, bool extendedSleeve = false)
        {
            Ellipsoid(hand, "Palm", Spot(0, .005f, .012f), Size(.087f, .032f, .102f), nitrile);
            for (int i = 0; i < 4; i++)
            {
                float x = -.034f + .023f * i;
                float length = new[] { .047f, .061f, .057f, .041f }[i];
                var finger = Shape(hand, "Nitrile finger " + i, Spot(x, .003f, .046f + length * .28f),
                    Size(.020f, .022f, length), nitrile, PrimitiveType.Sphere);
                finger.localEulerAngles = Spot(0, (i - 1.5f) * -5, 0);
            }
            var thumb = Shape(hand, "Nitrile thumb", Spot(.046f, -.005f, .021f), Size(.020f, .025f, .053f), nitrile, PrimitiveType.Sphere);
            thumb.localEulerAngles = Spot(0, 44, 0);
            Ellipsoid(hand, "Wrist inside cuff", Spot(0, .010f, -.049f), Size(.067f, .029f, .071f), nitrile);
            Ellipsoid(hand, "Rolled glove cuff", Spot(0, .012f, -.077f), Size(.070f, .036f, .017f), nitrile);
            var sleeve = Shape(hand, "Sleeved forearm", Spot(0, extendedSleeve ? .065f : .024f, extendedSleeve ? -.299f : -.124f),
                Size(.072f, extendedSleeve ? .086f : .054f, extendedSleeve ? .453f : .138f), navy, PrimitiveType.Sphere);
            if (extendedSleeve) sleeve.localEulerAngles = Spot(12, 0, 0);
        }

        static Transform Electrode(Transform parent, string label, Vector3 position)
        {
            var baseNode = Node(parent, label, position);
            Shape(baseNode, "Flexible electrode", Vector3.zero, Size(.099f, .009f, .13f), paper, PrimitiveType.Sphere);
            Shape(baseNode, "Electrode contact print", Spot(0, .004f, -.009f), Size(.051f, .002f, .075f), teal, PrimitiveType.Sphere);
            Box(baseNode, "Cable tab", 0, 0, .062f, .021f, .008f, .024f, dark);
            return baseNode;
        }
    }
}
