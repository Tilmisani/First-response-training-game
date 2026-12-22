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
            var skin = SkinOf(body);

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

            bool Cast(Vector3 origin, Vector3 direction, float reach, out Vector3 hit)
            {
                hit = default;
                float closest = reach;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 v0 = points[indices[i]];
                    Vector3 edge1 = points[indices[i + 1]] - v0, edge2 = points[indices[i + 2]] - v0;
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
                    if (t > 0 && t < closest) closest = t;
                }
                if (closest >= reach) return false;
                hit = origin + direction * closest;
                return true;
            }

            var shoulderCenter = (left.position + right.position) * .5f;
            Vector3 front = -rig.forward;
            Vector3 upperChest = shoulderCenter - rig.up * .10f;
            Vector3 midChest = shoulderCenter - rig.up * .235f;
            // Lower half of the breastbone, the compression point (ERC 2025). midChest is kept for the thrusts.
            Vector3 sternumPoint = shoulderCenter - rig.up * .135f;
            Bind(actor.breathingContact, upperChest, front, .012f, out _);
            Bind(actor.shoulderContact, Vector3.Lerp(shoulderCenter, right.position, .83f), front, .01f, out _);
            Bind(actor.hipContact, rig.TransformPoint(.15f, .99f, 0), front, .02f, out _);
            Bind(actor.backContact, upperChest, -front, .014f, out _);
            Bind(actor.thrustContact, midChest - rig.up * .22f, -front, .028f, out _);
            if (actor.sternum)
            {
                actor.sternum.SetParent(rig, true);
                if (!Bind(actor.sternum, sternumPoint, front, .014f, out _))
                    actor.sternum.SetPositionAndRotation(sternumPoint + front * .11f, Quaternion.LookRotation(rig.up, front));
            }

            if (actor.injuryContact && actor.forearm && actor.wrist)
            {
                var center = actor.room == 5 ? HandCentre(actor) : Vector3.Lerp(actor.forearm.position, actor.wrist.position, .57f);
                if (Bind(actor.injuryContact, center, front, .003f, out _))
                {
                    marks[^1].axisStart = actor.forearm;
                    marks[^1].axisEnd = actor.wrist;
                }
                // Wounds are skinned patches of the casualty's own skin (SkinOverlays.cs), not quads on a landmark.
                var forearmBones = skin.Bones(false, actor.forearm, actor.wrist);
                var arm = new LimbFrame(actor.forearm.position, actor.wrist.position, rig.up);
                if (actor.room == 0)
                {
                    // Hot-oil splash with drips and its erythema: 13 x 10 cm of skin round the forearm.
                    actor.woundDecal = LimbDecal(skin, actor.injuryContact, "Scald", forearmBones, arm, actor.injuryContact.position, .13f, .10f, .0007f,
                        OverlayMaterial("WoundOilBurn", true));
                    // The wrong treatment, shown in the consequence preview: toothpaste smeared over the burn.
                    if (actor.consequenceProp)
                        LimbDecal(skin, actor.consequenceProp.transform, "Toothpaste smear", forearmBones, arm, actor.injuryContact.position, .10f, .075f, .0018f,
                            OverlayMaterial("ToothpasteSmear", true));
                }
                if (actor.room == 1)
                    actor.woundDecal = LimbDecal(skin, actor.injuryContact, "Laceration", forearmBones, arm, actor.injuryContact.position, .10f, .075f, .0007f,
                        OverlayMaterial("WoundLaceration", true, .035f, -.5f));
                if (actor.room == 5)
                {
                    var handBones = skin.Bones(false, actor.wrist);
                    actor.woundDecal = FlatDecal(skin, actor.injuryContact, "Electrical entry burn", handBones, actor.injuryContact, .026f, .026f, .0006f,
                        OverlayMaterial("WoundElectricalEntry", true, .02f));
                    var exit = Node(rig, "Electrical exit wound", Vector3.zero);
                    if (Bind(exit, HandCentre(actor) - rig.up * .01f, -front, .003f, out _))
                        FlatDecal(skin, exit, "Electrical exit wound", handBones, exit, .036f, .032f, .0006f, OverlayMaterial("WoundElectricalExit", true, .02f));
                }
                WrapDressing(actor, skin, rig);
                actor.woundView = Node(actor.transform.parent, "Wound assessment viewpoint",
                    actor.transform.localPosition + Spot(.63f, 1.54f, -.78f));
            }

            if (actor.room == 6)
            {
                actor.hives = Hives(actor, skin, rig);
                Angioedema(actor, body, skin, rig, front);
            }

            if (actor.room == 4)
            {
                actor.padRight = Node(rig, "Upper right chest surface", Spot(-.13f, 1.36f, -.11f));
                actor.padLeft = Node(rig, "Lower left ribs surface", Spot(.18f, 1.14f, -.07f));
                Vector3 victimLeft = Vector3.ProjectOnPlane(left.position - right.position, rig.up).normalized;
                Vector3 rightChest = shoulderCenter - victimLeft * .065f - rig.up * .055f;
                var leftRibs = shoulderCenter + victimLeft * .10f - rig.up * .17f;
                if (!Bind(actor.padRight, rightChest, front, .005f, out _) ||
                    !Bind(actor.padLeft, leftRibs, (front * .7f + victimLeft * .7f).normalized, .006f, out _))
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
            PadHand(device.cursorPad);
            device.cursorPad.gameObject.SetActive(false);
            device.prep = StationAt(actor.transform.parent, "bareChest", actor.breathingContact.position - actor.transform.parent.position,
                StationKind.PrepareChest, Size(.29f, .25f, .18f));
            device.prep.contact = actor.breathingContact;
            device.prep.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(device);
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
