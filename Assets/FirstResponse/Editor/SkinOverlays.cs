using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FirstResponse
{
    // Everything that sits on a casualty's skin (wounds, hives, flushing, toothpaste, dressings and
    // bandages) is a skinned shell made from that casualty's own skin triangles. Patches reuse the
    // triangles of a region with their vertices pushed a few millimetres out along the normals; wraps
    // sample the skin around a limb axis and place every vertex on a skin triangle (barycentric
    // position, normal and bone weights) plus a thickness. Both are rendered by a SkinnedMeshRenderer
    // on the body's bones with the body's bind poses, so they deform with every pose exactly as the
    // skin does: nothing is parented to a single landmark or left floating as a rigid quad.
    public static partial class GameBuilder
    {
        sealed class SkinData
        {
            public SkinnedMeshRenderer body;
            public Mesh mesh;
            public Vector3[] bind, bindNormal, world, worldNormal;
            public BoneWeight[] weights;
            public int[] triangles;
            public float toMesh;   // metres in the baked pose -> mesh (bind) units

            public float Share(int vertex, HashSet<int> bones)
            {
                var w = weights[vertex];
                float share = 0;
                if (bones.Contains(w.boneIndex0)) share += w.weight0;
                if (bones.Contains(w.boneIndex1)) share += w.weight1;
                if (bones.Contains(w.boneIndex2)) share += w.weight2;
                if (bones.Contains(w.boneIndex3)) share += w.weight3;
                return share;
            }

            public HashSet<int> Bones(bool children, params Transform[] roots)
            {
                var set = new HashSet<int>();
                for (int i = 0; i < body.bones.Length; i++)
                {
                    var bone = body.bones[i];
                    if (bone && roots.Any(root => root && (bone == root || children && bone.IsChildOf(root)))) set.Add(i);
                }
                return set;
            }
        }

        static SkinData SkinOf(SkinnedMeshRenderer body)
        {
            var baked = new Mesh();
            body.BakeMesh(baked);
            var mesh = body.sharedMesh;
            var data = new SkinData
            {
                body = body,
                mesh = mesh,
                bind = mesh.vertices,
                bindNormal = mesh.normals,
                weights = mesh.boneWeights,
                triangles = mesh.triangles,
                world = baked.vertices.Select(p => body.transform.position + body.transform.rotation * p).ToArray(),
                worldNormal = baked.normals.Select(n => (body.transform.rotation * n).normalized).ToArray()
            };
            Object.DestroyImmediate(baked);
            Require(data.world.Length == data.bind.Length && data.weights.Length == data.bind.Length, "skinned body data for overlays");
            double meshLength = 0, worldLength = 0;
            for (int i = 0; i < Mathf.Min(data.triangles.Length, 6000); i += 3)
            {
                int a = data.triangles[i], b = data.triangles[i + 1];
                meshLength += (data.bind[a] - data.bind[b]).magnitude;
                worldLength += (data.world[a] - data.world[b]).magnitude;
            }
            data.toMesh = (float)(meshLength / worldLength);
            return data;
        }

        static Mesh OverlayAsset(string name)
        {
            string path = Generated + "/Overlay " + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.ClearBlendShapes();
            mesh.name = name;
            return mesh;
        }

        static SkinnedMeshRenderer OverlayRenderer(SkinData skin, Transform parent, string name, Mesh mesh, params Material[] materials)
        {
            mesh.bindposes = skin.mesh.bindposes;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var node = Node(parent, name, Vector3.zero);
            node.localRotation = Quaternion.identity;
            var renderer = node.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = skin.body.bones;
            renderer.rootBone = skin.body.rootBone;
            renderer.localBounds = skin.body.localBounds;
            renderer.updateWhenOffscreen = true;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            return renderer;
        }

        static BoneWeight Blend(SkinData skin, int a, int b, int c, Vector3 w)
        {
            var totals = new Dictionary<int, float>();
            void Add(BoneWeight bw, float f)
            {
                void One(int bone, float weight)
                {
                    if (weight <= 0) return;
                    totals.TryGetValue(bone, out float t);
                    totals[bone] = t + weight * f;
                }
                One(bw.boneIndex0, bw.weight0); One(bw.boneIndex1, bw.weight1);
                One(bw.boneIndex2, bw.weight2); One(bw.boneIndex3, bw.weight3);
            }
            Add(skin.weights[a], w.x); Add(skin.weights[b], w.y); Add(skin.weights[c], w.z);
            var top = totals.OrderByDescending(p => p.Value).Take(4).ToArray();
            float sum = top.Sum(p => p.Value);
            var result = new BoneWeight();
            for (int i = 0; i < top.Length; i++)
            {
                float weight = top[i].Value / sum;
                if (i == 0) { result.boneIndex0 = top[i].Key; result.weight0 = weight; }
                if (i == 1) { result.boneIndex1 = top[i].Key; result.weight1 = weight; }
                if (i == 2) { result.boneIndex2 = top[i].Key; result.weight2 = weight; }
                if (i == 3) { result.boneIndex3 = top[i].Key; result.weight3 = weight; }
            }
            return result;
        }

        // A shell from the skin triangles whose three vertices pass keep(): same vertices, normals and
        // weights, pushed offset metres out along the normal. uv() maps each vertex (by index into the
        // body mesh); when uPeriod > 0 the u coordinate wraps and triangles across the seam get copies.
        static SkinnedMeshRenderer SkinPatch(SkinData skin, Transform parent, string name, Func<int, bool> keep,
            Func<int, Vector2> uv, float uPeriod, Func<int, Color> colour, float offset, Material material, bool blendShapes = false)
        {
            var map = new Dictionary<long, int>();
            var sources = new List<int>();
            var shifts = new List<float>();
            var faces = new List<int>();
            var uvs = new Dictionary<int, Vector2>();
            Vector2 Uv(int v)
            {
                if (!uvs.TryGetValue(v, out var value)) uvs[v] = value = uv(v);
                return value;
            }
            int Use(int v, float shift)
            {
                long key = v * 4L + (shift > 0 ? 1 : 0);
                if (map.TryGetValue(key, out int index)) return index;
                map[key] = index = sources.Count;
                sources.Add(v);
                shifts.Add(shift);
                return index;
            }
            var t = skin.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                if (!keep(a) || !keep(b) || !keep(c)) continue;
                float ua = Uv(a).x, ub = Uv(b).x, uc = Uv(c).x;
                float max = Mathf.Max(ua, Mathf.Max(ub, uc)), min = Mathf.Min(ua, Mathf.Min(ub, uc));
                bool seam = uPeriod > 0 && max - min > uPeriod * .5f;
                float Shift(float u) => seam && u < max - uPeriod * .5f ? uPeriod : 0;
                faces.Add(Use(a, Shift(ua)));
                faces.Add(Use(b, Shift(ub)));
                faces.Add(Use(c, Shift(uc)));
            }
            Require(faces.Count >= 3, "skin patch " + name + " found skin triangles");
            var mesh = OverlayAsset(name);
            float lift = offset * skin.toMesh;
            mesh.SetVertices(sources.Select(v => skin.bind[v] + skin.bindNormal[v] * lift).ToList());
            mesh.SetNormals(sources.Select(v => skin.bindNormal[v]).ToList());
            mesh.SetUVs(0, sources.Select((v, i) => Uv(v) + new Vector2(shifts[i], 0)).ToList());
            mesh.SetColors(sources.Select(v => colour(v)).ToList());
            mesh.boneWeights = sources.Select(v => skin.weights[v]).ToArray();
            mesh.SetTriangles(faces, 0);
            if (blendShapes)
            {
                int count = skin.mesh.vertexCount;
                var dv = new Vector3[count];
                var dn = new Vector3[count];
                var dt = new Vector3[count];
                for (int shape = 0; shape < skin.mesh.blendShapeCount; shape++)
                    for (int frame = 0; frame < skin.mesh.GetBlendShapeFrameCount(shape); frame++)
                    {
                        skin.mesh.GetBlendShapeFrameVertices(shape, frame, dv, dn, dt);
                        mesh.AddBlendShapeFrame(skin.mesh.GetBlendShapeName(shape), skin.mesh.GetBlendShapeFrameWeight(shape, frame),
                            sources.Select(v => dv[v] + dn[v] * lift).ToArray(), sources.Select(v => dn[v]).ToArray(), null);
                    }
            }
            mesh.RecalculateTangents();
            return OverlayRenderer(skin, parent, name, mesh, material);
        }

        // Cylindrical frame around a limb: along-axis distance and angle about the axis.
        readonly struct LimbFrame
        {
            public readonly Vector3 origin, axis, e1, e2;
            public LimbFrame(Vector3 start, Vector3 end, Vector3 reference)
            {
                origin = start;
                axis = (end - start).normalized;
                e1 = Vector3.ProjectOnPlane(reference, axis).normalized;
                e2 = Vector3.Cross(axis, e1);
            }
            public float Along(Vector3 p) => Vector3.Dot(p - origin, axis);
            public float Angle(Vector3 p)
            {
                Vector3 q = Vector3.ProjectOnPlane(p - origin, axis);
                return Mathf.Atan2(Vector3.Dot(q, e2), Vector3.Dot(q, e1));
            }
            public float Radius(Vector3 p) => Vector3.ProjectOnPlane(p - origin, axis).magnitude;
            public Vector3 Ray(float angle) => e1 * Mathf.Cos(angle) + e2 * Mathf.Sin(angle);
        }

        // A single decal (wound, smear) laid on a limb: the triangles of the region around the mark,
        // with u along the limb and v around it in metres, so the texture is not stretched where the
        // limb curves away. The decal rectangle is length x width; outside it the shader clips.
        static SkinnedMeshRenderer LimbDecal(SkinData skin, Transform parent, string name, HashSet<int> bones, LimbFrame frame,
            Vector3 centre, float length, float width, float offset, Material material)
        {
            float along0 = frame.Along(centre), angle0 = frame.Angle(centre), radius = Mathf.Max(.02f, frame.Radius(centre));
            Vector2 Map(int v)
            {
                Vector3 p = skin.world[v];
                float turn = Mathf.DeltaAngle(angle0 * Mathf.Rad2Deg, frame.Angle(p) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                return new Vector2((frame.Along(p) - along0) / length + .5f, turn * radius / width + .5f);
            }
            bool Keep(int v)
            {
                if (skin.Share(v, bones) < .5f) return false;
                var uv = Map(v);
                float turn = Mathf.Abs(Mathf.DeltaAngle(angle0 * Mathf.Rad2Deg, frame.Angle(skin.world[v]) * Mathf.Rad2Deg));
                return uv.x > -.25f && uv.x < 1.25f && uv.y > -.25f && uv.y < 1.25f && turn < 150;
            }
            return SkinPatch(skin, parent, name, Keep, Map, 0, _ => Color.white, offset, material);
        }

        // A decal on a flat-ish area (palm, back of the hand): planar projection along the mark's normal,
        // keeping only skin that faces the same way so it never leaks round to the other side.
        static SkinnedMeshRenderer FlatDecal(SkinData skin, Transform parent, string name, HashSet<int> bones, Transform mark,
            float length, float width, float offset, Material material)
        {
            Vector3 centre = mark.position, up = mark.up, forward = mark.forward, right = mark.right;
            Vector2 Map(int v)
            {
                Vector3 d = skin.world[v] - centre;
                return new Vector2(Vector3.Dot(d, forward) / length + .5f, Vector3.Dot(d, right) / width + .5f);
            }
            bool Keep(int v)
            {
                if (skin.Share(v, bones) < .5f || Vector3.Dot(skin.worldNormal[v], up) < .15f) return false;
                if (Mathf.Abs(Vector3.Dot(skin.world[v] - centre, up)) > .02f) return false;
                var uv = Map(v);
                return uv.x > -.3f && uv.x < 1.3f && uv.y > -.3f && uv.y < 1.3f;
            }
            return SkinPatch(skin, parent, name, Keep, Map, 0, _ => Color.white, offset, material);
        }

        // Closest skin hit from inside a limb, restricted to the region's triangles.
        static bool SkinRay(SkinData skin, List<int> region, Vector3 origin, Vector3 direction, float reach,
            out int triangle, out Vector3 bary, out float distance)
        {
            triangle = -1;
            bary = default;
            distance = reach;
            foreach (int i in region)
            {
                Vector3 v0 = skin.world[skin.triangles[i]];
                Vector3 edge1 = skin.world[skin.triangles[i + 1]] - v0, edge2 = skin.world[skin.triangles[i + 2]] - v0;
                Vector3 h = Vector3.Cross(direction, edge2);
                float det = Vector3.Dot(edge1, h);
                if (Mathf.Abs(det) < 1e-9f) continue;
                float inverse = 1 / det;
                Vector3 s = origin - v0;
                float u = Vector3.Dot(s, h) * inverse;
                if (u < 0 || u > 1) continue;
                Vector3 q = Vector3.Cross(s, edge1);
                float v = Vector3.Dot(direction, q) * inverse;
                if (v < 0 || u + v > 1) continue;
                float d = Vector3.Dot(edge2, q) * inverse;
                if (d <= 0 || d >= distance) continue;
                distance = d;
                triangle = i;
                bary = new Vector3(1 - u - v, u, v);
            }
            return triangle >= 0;
        }

        struct WrapSample
        {
            public int triangle;
            public Vector3 bary;
            public float radius, lift;
        }

        // A roller bandage (or any wrap) round a limb between along-axis distances from..to. Each
        // vertex is a point on a skin triangle, lifted along the skin normal by the bandage thickness
        // plus whatever is needed to bridge hollows (a bandage spans the hollow of the palm or wrist)
        // and an optional bulge (the gauze pad under it). UV: x goes once round the limb, y counts
        // bandage widths along it plus one per turn, so the overlapping edge of each turn spirals.
        // soak (optional): along/angle rectangle that gets a second decal layer just above the wrap.
        static SkinnedMeshRenderer SkinWrap(SkinData skin, Transform parent, string name, HashSet<int> bones, LimbFrame frame,
            float from, float to, float thickness, float bandWidth, Func<float, float, float> bulge, Material cloth,
            Rect? soak = null, Material soakMaterial = null)
        {
            var region = new List<int>();
            for (int i = 0; i < skin.triangles.Length; i += 3)
                if (skin.Share(skin.triangles[i], bones) >= .5f && skin.Share(skin.triangles[i + 1], bones) >= .5f &&
                    skin.Share(skin.triangles[i + 2], bones) >= .5f)
                    region.Add(i);
            Require(region.Count > 20, "wrap " + name + " region");
            const int around = 48;
            int rings = Mathf.Max(3, Mathf.CeilToInt((to - from) / .005f));
            var grid = new WrapSample[rings + 1, around];
            int missed = 0;
            for (int i = 0; i <= rings; i++)
            {
                float along = Mathf.Lerp(from, to, i / (float)rings);
                Vector3 centre = frame.origin + frame.axis * along;
                for (int j = 0; j < around; j++)
                {
                    float angle = j * Mathf.PI * 2 / around;
                    if (SkinRay(skin, region, centre, frame.Ray(angle), .13f, out int tri, out Vector3 bary, out float distance))
                        grid[i, j] = new WrapSample { triangle = tri, bary = bary, radius = distance };
                    else
                    {
                        grid[i, j] = new WrapSample { triangle = -1 };
                        missed++;
                    }
                }
                // Fill gaps (thumb web, a cut-off region) from the nearest hit on the same ring.
                for (int j = 0; j < around; j++)
                {
                    if (grid[i, j].triangle >= 0) continue;
                    for (int k = 1; k < around / 2; k++)
                    {
                        var near = grid[i, (j + k) % around].triangle >= 0 ? grid[i, (j + k) % around] : grid[i, (j - k + around) % around];
                        if (near.triangle < 0) continue;
                        grid[i, j] = near;
                        grid[i, j].radius = near.radius;
                        break;
                    }
                }
            }
            Require(missed < (rings + 1) * around / 5, "wrap " + name + " follows the skin (" + missed + " of " + (rings + 1) * around + " rays missed)");
            // Bridge hollows: a taut bandage never dips into concavities between neighbouring turns.
            var span = new float[rings + 1, around];
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j < around; j++) span[i, j] = grid[i, j].radius;
            for (int pass = 0; pass < 6; pass++)
                for (int i = 0; i <= rings; i++)
                    for (int j = 0; j < around; j++)
                    {
                        float ring = (span[i, (j + 1) % around] + span[i, (j + around - 1) % around]) * .5f;
                        float line = i > 0 && i < rings ? (span[i - 1, j] + span[i + 1, j]) * .5f : span[i, j];
                        span[i, j] = Mathf.Max(span[i, j], Mathf.Lerp(ring, line, .3f));
                    }

            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var colours = new List<Color>();
            var faces = new List<int>();
            var soakFaces = new List<int>();
            int[] T = skin.triangles;
            Vector3 PointBind(WrapSample s) => skin.bind[T[s.triangle]] * s.bary.x + skin.bind[T[s.triangle + 1]] * s.bary.y + skin.bind[T[s.triangle + 2]] * s.bary.z;
            Vector3 NormalBind(WrapSample s) => (skin.bindNormal[T[s.triangle]] * s.bary.x + skin.bindNormal[T[s.triangle + 1]] * s.bary.y +
                                                 skin.bindNormal[T[s.triangle + 2]] * s.bary.z).normalized;
            BoneWeight Weight(WrapSample s) => Blend(skin, T[s.triangle], T[s.triangle + 1], T[s.triangle + 2], s.bary);
            int Vertex(WrapSample s, float lift, Vector2 uv, Vector3? normal = null)
            {
                positions.Add(PointBind(s) + NormalBind(s) * lift * skin.toMesh);
                normals.Add(normal ?? NormalBind(s));
                uvs.Add(uv);
                weights.Add(Weight(s));
                colours.Add(Color.white);
                return positions.Count - 1;
            }
            float Lift(int i, int j)
            {
                float along = Mathf.Lerp(from, to, i / (float)rings), angle = j * Mathf.PI * 2 / around;
                return thickness + (span[i, j] - grid[i, j].radius) + (bulge != null ? bulge(along, angle) : 0);
            }
            // Outer surface, with a duplicated seam column so the texture wraps cleanly.
            var outer = new int[rings + 1, around + 1];
            for (int i = 0; i <= rings; i++)
                for (int j = 0; j <= around; j++)
                {
                    float along = Mathf.Lerp(from, to, i / (float)rings);
                    float x = j / (float)around;
                    outer[i, j] = Vertex(grid[i, j % around], Lift(i, j % around), new Vector2(x, (along - from) / bandWidth + x));
                }
            // Orientation: faces must point away from the limb axis.
            Vector3 Hit(int i, int j) => frame.origin + frame.axis * Mathf.Lerp(from, to, i / (float)rings) + frame.Ray(j * Mathf.PI * 2 / around) * grid[i, j].radius;
            bool flip = Vector3.Dot(Vector3.Cross(Hit(1, 0) - Hit(0, 0), Hit(0, 1) - Hit(0, 0)), Hit(0, 0) - (frame.origin + frame.axis * from)) < 0;
            void Quad(List<int> list, int a, int b, int c, int d)
            {
                if (flip) list.AddRange(new[] { a, c, b, b, c, d });
                else list.AddRange(new[] { a, b, c, b, d, c });
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < around; j++)
                    Quad(faces, outer[i, j], outer[i + 1, j], outer[i, j + 1], outer[i + 1, j + 1]);
            // Cut ends: a strip from just above the skin to the outer surface gives the bandage its thickness.
            Vector3 axisBind = Vector3.zero;
            for (int j = 0; j < around; j++) axisBind += PointBind(grid[rings, j]) - PointBind(grid[0, j]);
            axisBind.Normalize();
            foreach (int end in new[] { 0, rings })
            {
                var lower = new int[around + 1];
                var upper = new int[around + 1];
                Vector3 normal = end == 0 ? -axisBind : axisBind;
                for (int j = 0; j <= around; j++)
                {
                    float x = j / (float)around;
                    float along = end == 0 ? from : to;
                    lower[j] = Vertex(grid[end, j % around], .0006f, new Vector2(x, (along - from) / bandWidth + x - .02f), normal);
                    upper[j] = Vertex(grid[end, j % around], Lift(end, j % around), new Vector2(x, (along - from) / bandWidth + x), normal);
                }
                // Both windings: the strip is only a few millimetres tall and seen from either side.
                for (int j = 0; j < around; j++)
                {
                    Quad(faces, lower[j], upper[j], lower[j + 1], upper[j + 1]);
                    Quad(faces, upper[j], lower[j], upper[j + 1], lower[j + 1]);
                }
            }
            if (soak.HasValue && soakMaterial)
            {
                // A second layer just above the outer surface over the soak rectangle (along x angle).
                Rect r = soak.Value;
                var layer = new Dictionary<(int, int), int>();
                int Soak(int i, int j)
                {
                    if (layer.TryGetValue((i, j), out int index)) return index;
                    float along = Mathf.Lerp(from, to, i / (float)rings);
                    float angle = j * Mathf.PI * 2 / around;
                    float turn = Mathf.DeltaAngle(r.center.y * Mathf.Rad2Deg, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    var uv = new Vector2((along - r.xMin) / r.width, (turn + r.height / 2) / r.height);
                    return layer[(i, j)] = Vertex(grid[i, j % around], Lift(i, j % around) + .0005f, uv);
                }
                for (int i = 0; i < rings; i++)
                    for (int j = 0; j < around; j++)
                    {
                        float along = Mathf.Lerp(from, to, (i + .5f) / rings);
                        float angle = (j + .5f) * Mathf.PI * 2 / around;
                        float turn = Mathf.Abs(Mathf.DeltaAngle(r.center.y * Mathf.Rad2Deg, angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                        if (along < r.xMin - .006f || along > r.xMax + .006f || turn > r.height / 2 + .15f) continue;
                        Quad(soakFaces, Soak(i, j), Soak(i + 1, j), Soak(i, j + 1), Soak(i + 1, j + 1));
                    }
            }
            var mesh = OverlayAsset(name);
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colours);
            mesh.boneWeights = weights.ToArray();
            mesh.subMeshCount = soakFaces.Count > 0 ? 2 : 1;
            mesh.SetTriangles(faces, 0);
            if (soakFaces.Count > 0) mesh.SetTriangles(soakFaces, 1);
            mesh.RecalculateTangents();
            var renderer = soakFaces.Count > 0 ? OverlayRenderer(skin, parent, name, mesh, cloth, soakMaterial) : OverlayRenderer(skin, parent, name, mesh, cloth);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return renderer;
        }

        // Overlay material on the skin overlay shader, built from Tools/make_effect_textures.py maps.
        static Material OverlayMaterial(string texture, bool clip, float parallax = 0, float flow = 0)
        {
            var material = Mat("Skin overlay " + texture, 0xffffff, 0, "FirstResponse/Skin Overlay");
            material.shader = Shader.Find("FirstResponse/Skin Overlay");
            material.color = Color.white;
            material.mainTexture = Effect(texture);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(EffectsFolder + texture + "_n.png");
            var gloss = AssetDatabase.LoadAssetAtPath<Texture2D>(EffectsFolder + texture + "_g.png");
            var height = AssetDatabase.LoadAssetAtPath<Texture2D>(EffectsFolder + texture + "_h.png");
            material.SetTexture("_BumpMap", normal ? normal : Texture2D.normalTexture);
            material.SetTexture("_GlossMap", gloss ? gloss : Texture2D.blackTexture);
            material.SetTexture("_HeightMap", height ? height : Texture2D.grayTexture);
            material.SetFloat("_Parallax", height ? parallax : 0);
            material.SetFloat("_Clip", clip ? 1 : 0);
            material.SetFloat("_Flow", flow);
            material.SetFloat("_Amount", 1);
            material.SetFloat("_Wet", 0);
            EditorUtility.SetDirty(material);
            return material;
        }

        // Cotton gauze roller bandage and the dressing pad under it (opaque Standard materials).
        static Material GauzeMaterial()
        {
            var material = Paint("Gauze roller bandage", new Color(.97f, .96f, .93f), .08f);
            material.mainTexture = Effect("GauzeRoll");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(EffectsFolder + "GauzeRoll_n.png");
            if (normal)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
                material.SetFloat("_BumpScale", 1);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        // The gauze wraps for the three casualties who are dressed: a pad over the wound under a roller
        // bandage round the forearm (burn and cut) or round the hand (electrical burn).
        static void WrapDressing(CasualtyActor actor, SkinData skin, Transform rig)
        {
            if (!actor.dressing) return;
            var gauze = GauzeMaterial();
            Transform Bone(string bone) => skin.body.bones.First(b => b && b.name == bone);
            if (actor.room == 5)
            {
                // Hand burn: from the wrist crease to the knuckles, round the palm and back of the hand.
                string side = actor.wrist.name.EndsWith("_l") ? "_l" : "_r";
                var knuckle = Bone("middle_01" + side);
                var hand = new LimbFrame(actor.wrist.position, knuckle.position, rig.up);
                float length = Vector3.Distance(actor.wrist.position, knuckle.position);
                float wound = hand.Along(actor.injuryContact.position), woundAngle = hand.Angle(actor.injuryContact.position);
                SkinWrap(skin, actor.dressing, "Gauze bandage round the hand", skin.Bones(false, actor.wrist), hand,
                    length * .12f, length * .92f, .0032f, .05f, (along, angle) => Pad(along - wound, angle - woundAngle, .022f, .55f, .0022f), gauze);
                return;
            }
            var arm = new LimbFrame(actor.forearm.position, actor.wrist.position, rig.up);
            float forearm = Vector3.Distance(actor.forearm.position, actor.wrist.position);
            float centre = arm.Along(actor.injuryContact.position), angle0 = arm.Angle(actor.injuryContact.position);
            var bones = skin.Bones(false, actor.forearm, actor.wrist);
            if (actor.room == 1)
            {
                // Pressure dressing: pad over the cut held by firm turns; some blood wicks through the pad.
                var soak = OverlayMaterial("BloodSoak", true);
                SkinWrap(skin, actor.dressing, "Pressure bandage round the forearm", bones, arm,
                    Mathf.Max(forearm * .2f, centre - .07f), Mathf.Min(forearm * .99f, centre + .07f), .0035f, .052f,
                    (along, angle) => Pad(along - centre, angle - angle0, .04f, .75f, .003f), gauze,
                    new Rect(centre - .03f, angle0 - .55f, .06f, 1.1f), soak);
            }
            else
            {
                // Burn: a sterile non-adherent pad laid over the burn and held loosely by a gauze roll.
                SkinWrap(skin, actor.dressing, "Loose gauze over the burn dressing", bones, arm,
                    Mathf.Max(forearm * .22f, centre - .075f), Mathf.Min(forearm * .99f, centre + .075f), .0042f, .052f,
                    (along, angle) => Pad(along - centre, angle - angle0, .05f, .85f, .0025f), gauze);
            }
        }

        // Urticaria: a tiling wheal texture over the skin of the neck and both forearms, mapped round
        // each as a cylinder in metres (seam at the back), with patchy vertex coverage so the wheals
        // cluster and merge in places and leave clear skin between, as real hives do.
        static Renderer[] Hives(CasualtyActor actor, SkinData skin, Transform rig)
        {
            Transform Bone(string bone) => skin.body.bones.FirstOrDefault(b => b && b.name == bone);
            var material = OverlayMaterial("HivesTile", false);
            const float tile = .075f;
            Vector3 front = -rig.forward;
            float Noise(Vector3 p)
            {
                p *= 22;
                return (Mathf.PerlinNoise(p.x + 13.1f, p.y) + Mathf.PerlinNoise(p.y + 3.7f, p.z) + Mathf.PerlinNoise(p.z + 7.3f, p.x)) / 3;
            }
            Color Patchy(int v, float shade)
            {
                float n = Noise(skin.world[v]);
                return new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.36f, .58f, n)) * shade);
            }
            var renderers = new List<Renderer>();
            Renderer Cylinder(string name, Transform start, Transform end, HashSet<int> bones, Func<int, float> shade)
            {
                var frame = new LimbFrame(start.position, end.position, front);
                float radius = .035f;
                // A landmark on the bone (for close-up views), facing out of the front of the body.
                var node = Node(start, name, Vector3.zero);
                node.SetPositionAndRotation(Vector3.Lerp(start.position, end.position, .5f) + front * radius,
                    Quaternion.LookRotation(end.position - start.position, front));
                var renderer = SkinPatch(skin, node, name + " wheals",
                    v => skin.Share(v, bones) >= .5f && shade(v) > 0,
                    v => new Vector2(frame.Angle(skin.world[v]) * radius / tile, frame.Along(skin.world[v]) / tile),
                    Mathf.PI * 2 * radius / tile, v => Patchy(v, shade(v)), .0009f, material);
                renderers.Add(renderer);
                return renderer;
            }
            var neck = Bone("neck_01");
            var head = Bone("head");
            var chest = skin.Bones(false, neck, Bone("spine_03"), Bone("clavicle_l"), Bone("clavicle_r"));
            // Below the jaw only: fade out towards the chin so the face shows flushing rather than wheals.
            float jaw = Vector3.Dot(head.position - neck.position, rig.up) * .75f;
            Cylinder("Hives on neck", neck, head, chest,
                v => Mathf.Clamp01((jaw - Vector3.Dot(skin.world[v] - neck.position, rig.up)) / .02f));
            foreach (string side in new[] { "_r", "_l" })
            {
                var lower = Bone("lowerarm" + side);
                var hand = Bone("hand" + side);
                Cylinder(side == "_r" ? "Hives on forearm" : "Hives on left forearm", lower, hand, skin.Bones(false, lower),
                    v => Mathf.Clamp01(Vector3.Dot(skin.world[v] - lower.position, (hand.position - lower.position).normalized) / .03f));
            }
            return renderers.ToArray();
        }


        // Anaphylaxis: angioedema of the lips and eyelids as a blend shape on a copy of this casualty's
        // body mesh (the vertices of the lips and lids pushed out along their normals), and facial
        // flushing as a skinned overlay of the face and neck that carries the same blend shape.
        // CasualtyActor drives both from the casualty's condition and settles them after adrenaline.
        static void Angioedema(CasualtyActor actor, SkinnedMeshRenderer body, SkinData skin, Transform rig, Vector3 front)
        {
            Transform Bone(string bone) => skin.body.bones.FirstOrDefault(b => b && b.name == bone);
            var head = Bone("head");
            var neck = Bone("neck_01");
            var eyes = body.transform.parent.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .FirstOrDefault(r => r.name.ToLowerInvariant().Contains("low-poly"));
            Require(head && neck && eyes, "head, neck and eye meshes for the anaphylaxis face");
            var baked = new Mesh();
            eyes.BakeMesh(baked);
            var eyePoints = baked.vertices.Select(p => eyes.transform.position + eyes.transform.rotation * p).ToArray();
            Object.DestroyImmediate(baked);
            Vector3 side = rig.right;
            var leftEye = eyePoints.Where(p => Vector3.Dot(p - head.position, side) < 0).ToArray();
            var rightEye = eyePoints.Where(p => Vector3.Dot(p - head.position, side) >= 0).ToArray();
            Require(leftEye.Length > 8 && rightEye.Length > 8, "two eyes");
            Vector3 eyeL = leftEye.Aggregate(Vector3.zero, (a, b) => a + b) / leftEye.Length;
            Vector3 eyeR = rightEye.Aggregate(Vector3.zero, (a, b) => a + b) / rightEye.Length;
            float ipd = Vector3.Distance(eyeL, eyeR);
            Vector3 lateral = (eyeR - eyeL).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(front, lateral).normalized;
            Vector3 up = Vector3.Cross(forward, lateral).normalized;
            if (Vector3.Dot(up, rig.up) < 0) up = -up;
            Vector3 mid = (eyeL + eyeR) / 2;
            var faceBones = skin.Bones(false, head);
            int count = skin.bind.Length;
            // The mouth: the most forward skin on the midline about one eye-spacing below the eyes.
            Vector3 target = mid - up * .92f * ipd;
            int mouth = -1;
            float best = float.NegativeInfinity;
            for (int v = 0; v < count; v++)
            {
                if (skin.Share(v, faceBones) < .5f) continue;
                Vector3 rel = skin.world[v] - target;
                if (Mathf.Abs(Vector3.Dot(rel, lateral)) > .006f || Mathf.Abs(Vector3.Dot(rel, up)) > .25f * ipd) continue;
                float ahead = Vector3.Dot(rel, forward);
                if (ahead > best) { best = ahead; mouth = v; }
            }
            Require(mouth >= 0, "mouth found on the face");
            Vector3 lips = skin.world[mouth] - up * .004f;
            float lipFront = Vector3.Dot(skin.world[mouth] - mid, forward);
            var lipWeight = new float[count];
            var lift = new float[count];
            for (int v = 0; v < count; v++)
            {
                if (skin.Share(v, faceBones) < .5f) continue;
                Vector3 p = skin.world[v];
                // Lips: an ellipse round the mouth, front surface only (not the inside of the mouth).
                Vector3 rel = p - lips;
                float x = Vector3.Dot(rel, lateral) / (.43f * ipd), y = Vector3.Dot(rel, up) / (.24f * ipd);
                float depth = lipFront - Vector3.Dot(p - mid, forward);
                float lip = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, 1, x * x + y * y))) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.010f, .02f, depth)));
                lipWeight[v] = lip;
                float swell = lip * .0065f;
                // Eyelids: the skin in front of each eyeball, upper lid most, puffing out round the eye.
                foreach (var eye in new[] { eyeL, eyeR })
                {
                    Vector3 e = p - eye;
                    float a = Vector3.Dot(e, lateral), b = Vector3.Dot(e, up), c = Vector3.Dot(e, forward);
                    if (c < .003f) continue;
                    float r = Mathf.Sqrt(a * a + b * b * .8f), reach = .34f * ipd;
                    float lid = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f * reach, reach, r))) * (b > 0 ? 1 : .7f);
                    swell = Mathf.Max(swell, lid * .0038f);
                }
                lift[v] = swell;
            }
            int moved = lift.Count(l => l > .0005f);
            Require(moved > 40, "lip and eyelid vertices for the swelling (" + moved + ")");
            var copy = Object.Instantiate(skin.mesh);
            copy.name = "Casualty 7 with angioedema";
            var deltas = new Vector3[count];
            for (int v = 0; v < count; v++) deltas[v] = skin.bindNormal[v] * lift[v] * skin.toMesh;
            copy.AddBlendShapeFrame("Angioedema", 100, deltas, null, null);
            string path = Generated + "/Casualty 7 with angioedema.asset";
            var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (stored)
            {
                EditorUtility.CopySerialized(copy, stored);
                Object.DestroyImmediate(copy);
                copy = stored;
            }
            else AssetDatabase.CreateAsset(copy, path);
            body.sharedMesh = copy;
            skin.mesh = copy;
            actor.face = body;
            actor.swellingShape = copy.GetBlendShapeIndex("Angioedema");
            body.SetBlendShapeWeight(actor.swellingShape, 85);

            // Flushing: red, strongest over the cheeks and nose, lighter on the forehead, ears and neck.
            var flushBones = skin.Bones(false, head, neck);
            float Flush(int v)
            {
                Vector3 p = skin.world[v];
                float facing = Mathf.Clamp01(Vector3.Dot(skin.worldNormal[v], forward) + .25f);
                if (skin.Share(v, faceBones) < .5f) return .32f * facing;
                Vector3 rel = p - mid;
                float a = Vector3.Dot(rel, lateral) / ipd, b = Vector3.Dot(rel, up) / ipd;
                float cheek = Mathf.Max(Mathf.Exp(-((a - .62f) * (a - .62f) + (b + .45f) * (b + .45f)) / .18f),
                                        Mathf.Exp(-((a + .62f) * (a + .62f) + (b + .45f) * (b + .45f)) / .18f));
                float nose = Mathf.Exp(-(a * a + (b + .32f) * (b + .32f)) / .06f);
                float alpha = (.28f + .42f * cheek + .18f * nose) * facing * (1 - lipWeight[v] * .7f);
                return b > .9f ? alpha * Mathf.Clamp01((1.5f - b) / .6f) : alpha;
            }
            actor.flush = SkinPatch(skin, head, "Facial flushing", v => skin.Share(v, flushBones) >= .5f && Flush(v) > .02f,
                v => new Vector2(Vector3.Dot(skin.world[v] - mid, lateral) / .06f, Vector3.Dot(skin.world[v] - mid, up) / .06f), 0,
                v => new Color(1, 1, 1, Flush(v)), .0004f, OverlayMaterial("FlushTile", false), true);
            actor.flush.SetBlendShapeWeight(0, 85);
        }

        // Thickness of a dressing pad under the bandage: full over the wound, tapering at its edges.
        static float Pad(float along, float angle, float halfLength, float halfAngle, float depth)
        {
            angle = Mathf.DeltaAngle(0, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float a = Mathf.Clamp01((halfLength - Mathf.Abs(along)) / .008f);
            float b = Mathf.Clamp01((halfAngle - Mathf.Abs(angle)) / .25f);
            return depth * Mathf.SmoothStep(0, 1, a) * Mathf.SmoothStep(0, 1, b);
        }
    }
}
