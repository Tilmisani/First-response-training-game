using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        // The kitchen casualty wears a bracelet and a ring on the burned arm so that the
        // "remove loose jewelry" step has something to remove. Both are sized from the skin
        // itself, so they sit around the wrist and finger of whichever model is imported.
        static void WearJewelry(CasualtyActor actor, SkinnedMeshRenderer body, Transform ringBase, Transform ringTip)
        {
            var baked = new Mesh();
            body.BakeMesh(baked);
            var skin = baked.vertices.Select(point => body.transform.position + body.transform.rotation * point).ToArray();
            Object.DestroyImmediate(baked);
            var gold = Mat("Polished gold jewelry", 0xd8ac48, .84f);
            gold.SetFloat("_Metallic", .9f);
            UnityEditor.EditorUtility.SetDirty(gold);

            var worn = new List<GameObject>();
            var bracelet = Band(actor.forearm, "Loose gold bracelet", Vector3.Lerp(actor.forearm.position, actor.wrist.position, .88f),
                actor.wrist.position - actor.forearm.position, skin, .065f, .0065f, .0042f, gold, out Vector2 braceletRadii);
            for (int i = 0; i < 10; i++)
            {
                // Small links make the bracelet read as jewelry from a standing distance.
                float angle = i * Mathf.PI * 2 / 10;
                var link = Shape(bracelet, "Bracelet link", new Vector3(Mathf.Cos(angle) * braceletRadii.x, 0, Mathf.Sin(angle) * braceletRadii.y),
                    Vector3.one * .0105f, gold, PrimitiveType.Sphere);
                link.localScale = new Vector3(.0105f, .0075f, .0105f);
            }
            worn.Add(bracelet.gameObject);
            if (ringBase && ringTip)
                worn.Add(Band(ringBase, "Gold finger ring", Vector3.Lerp(ringBase.position, ringTip.position, .45f),
                    ringTip.position - ringBase.position, skin, .012f, .0012f, .0019f, gold, out _).gameObject);
            actor.jewelry = worn.ToArray();
        }

        static Transform Band(Transform bone, string name, Vector3 center, Vector3 axis, Vector3[] skin, float search,
            float clearance, float thickness, Material material, out Vector2 radii)
        {
            axis.Normalize();
            var band = Node(bone, name, Vector3.zero);
            band.localScale = Vector3.one / Mathf.Max(.0001f, bone.lossyScale.x);
            band.SetPositionAndRotation(center, Quaternion.FromToRotation(Vector3.up, axis));

            // Skin vertices in a thin slice across the limb at the band position.
            List<Vector2> Slice()
            {
                var slice = new List<Vector2>();
                Quaternion inverse = Quaternion.Inverse(band.rotation);
                foreach (var point in skin)
                {
                    Vector3 local = inverse * (point - band.position);
                    if (Mathf.Abs(local.y) < .006f && new Vector2(local.x, local.z).magnitude < search)
                        slice.Add(new Vector2(local.x, local.z));
                }
                return slice;
            }

            var points = Slice();
            float rx, rz;
            if (points.Count >= 8)
            {
                // Align the band's long axis with the cross-section (a wrist is wider than it is deep).
                Vector2 mean = points.Aggregate(Vector2.zero, (sum, p) => sum + p) / points.Count;
                float xx = 0, zz = 0, xz = 0;
                foreach (var p in points) { var d = p - mean; xx += d.x * d.x; zz += d.y * d.y; xz += d.x * d.y; }
                float theta = .5f * Mathf.Atan2(2 * xz, xx - zz);
                band.rotation *= Quaternion.AngleAxis(-theta * Mathf.Rad2Deg, Vector3.up);
                points = Slice();
                // Fingers sit close together, so the ring uses the median distance, which ignores neighbouring fingers.
                if (search < .02f)
                {
                    mean = points.Aggregate(Vector2.zero, (sum, p) => sum + p) / points.Count;
                    var distances = points.Select(p => (p - mean).magnitude).OrderBy(d => d).ToArray();
                    rx = rz = Mathf.Clamp(distances[distances.Length / 2], .0065f, .0115f);
                    band.position += band.rotation * new Vector3(mean.x, 0, mean.y);
                }
                else
                {
                    float minX = points.Min(p => p.x), maxX = points.Max(p => p.x);
                    float minZ = points.Min(p => p.y), maxZ = points.Max(p => p.y);
                    rx = (maxX - minX) / 2;
                    rz = (maxZ - minZ) / 2;
                    band.position += band.rotation * new Vector3((minX + maxX) / 2, 0, (minZ + maxZ) / 2);
                }
            }
            else
            {
                Debug.LogWarning("Jewelry sizing used defaults for " + name + " (" + points.Count + " skin points).");
                rx = search < .02f ? .009f : .031f;
                rz = search < .02f ? .009f : .026f;
            }
            rx += clearance + thickness;
            rz += clearance + thickness;
            radii = new Vector2(rx, rz);
            Loop(band, name + " band", rx, rz, thickness, material);
            return band;
        }

        static void Loop(Transform parent, string name, float rx, float rz, float thickness, Material material)
        {
            const int around = 48, sides = 10;
            var vertices = new Vector3[around * sides];
            var faces = new List<int>();
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2 / around;
                Vector3 centre = new(rx * Mathf.Cos(a), 0, rz * Mathf.Sin(a));
                Vector3 outward = new Vector3(rz * Mathf.Cos(a), 0, rx * Mathf.Sin(a)).normalized;
                for (int j = 0; j < sides; j++)
                {
                    float b = j * Mathf.PI * 2 / sides;
                    vertices[i * sides + j] = centre + thickness * (outward * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b));
                    int here = i * sides + j, up = i * sides + (j + 1) % sides;
                    int next = (i + 1) % around * sides + j, nextUp = (i + 1) % around * sides + (j + 1) % sides;
                    faces.AddRange(new[] { here, up, nextUp, here, nextUp, next });
                }
            }
            AttachMesh(parent, name, vertices, faces.ToArray(), material);
        }

        // A dish on the kitchen island that receives the jewelry once the player removes it.
        static void JewelryDish(Transform room, CasualtyActor actor, Vector3 at)
        {
            var dish = Node(room, "Removed jewelry dish", at);
            Shape(dish, "Small ceramic dish", new Vector3(0, .006f, 0), new Vector3(.17f, .006f, .17f), chalk, PrimitiveType.Cylinder);
            Shape(dish, "Dish rim", new Vector3(0, .013f, 0), new Vector3(.18f, .002f, .18f), paper, PrimitiveType.Cylinder);
            var contents = Node(dish, "Removed jewelry", Vector3.zero);
            if (actor.jewelry != null)
                foreach (var worn in actor.jewelry)
                {
                    var copy = Object.Instantiate(worn, contents, false);
                    copy.name = worn.name + " (removed)";
                    copy.transform.localScale = Vector3.one;
                    copy.transform.localRotation = Quaternion.identity;
                    bool ring = worn.name.Contains("ring");
                    copy.transform.localPosition = new Vector3(0, ring ? .0145f : .019f, 0);
                    copy.SetActive(true);
                }
            contents.gameObject.SetActive(false);
            actor.removedJewelry = contents.gameObject;
        }
    }
}
