using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FirstResponse
{
    // PBR materials, world-scale UVs and real-size model placement for the CC0 Poly Haven library.
    public static partial class GameBuilder
    {
        const string Library = "Assets/FirstResponse/Art/PolyHaven";
        const string PbrFolder = Generated + "/PolyHaven";

        [Serializable] class LibraryAsset { public string id, name, type, authors, url; public float[] dimensions; }
        [Serializable] class LibraryCredits { public LibraryAsset[] assets; }

        static Dictionary<string, LibraryAsset> library;
        // Every Poly Haven model and texture the builder places; written to Resources for the in-game credits.
        static readonly SortedSet<string> usedAssets = new(StringComparer.Ordinal);
        static readonly Dictionary<string, Material> pbrCache = new();
        static readonly HashSet<Material> worldTiled = new();
        static Mesh worldBoxContainer;
        static readonly Dictionary<string, Mesh> worldBoxes = new();

        static void BeginLibrary()
        {
            Directory.CreateDirectory(PbrFolder);
            Directory.CreateDirectory(Library + "/Masks");
            pbrCache.Clear();
            worldTiled.Clear();
            usedAssets.Clear();
            worldBoxes.Clear();
            library = new Dictionary<string, LibraryAsset>();
            string json = Library + "/credits.json";
            if (File.Exists(json))
                foreach (var asset in JsonUtility.FromJson<LibraryCredits>(File.ReadAllText(json)).assets)
                    library[asset.id] = asset;
            string container = Generated + "/World UV boxes.asset";
            AssetDatabase.DeleteAsset(container);
            worldBoxContainer = new Mesh { name = "World UV boxes" };
            AssetDatabase.CreateAsset(worldBoxContainer, container);
        }

        static bool Has(string id) => library != null && library.ContainsKey(id) &&
            File.Exists(Library + "/Models/" + id + "/" + id + ".fbx");

        // One Standard material from a Poly Haven texture set (diffuse, OpenGL normal and an
        // occlusion/metal/smoothness mask packed from arm). metres is the size of one repeat
        // on a world-UV box; 0 keeps model UVs.
        static Material Pbr(string name, string folder, string prefix, float metres = 0, Color? tint = null,
            float smoothness = 1, float normal = 1)
        {
            string key = name;
            if (pbrCache.TryGetValue(key, out var cached)) return cached;
            string diffusePath = Find(folder, prefix, "_diff_");
            string path = PbrFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Standard");
            material.color = tint ?? Color.white;
            material.SetFloat("_Glossiness", .35f);
            material.SetFloat("_Metallic", 0);
            if (diffusePath != null)
            {
                material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diffusePath);
                var normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(Find(folder, prefix, "_nor_gl_") ?? "");
                if (normalMap)
                {
                    material.SetTexture("_BumpMap", normalMap);
                    material.SetFloat("_BumpScale", normal);
                    material.EnableKeyword("_NORMALMAP");
                }
                var mask = Mask(folder, prefix);
                if (mask)
                {
                    material.SetTexture("_MetallicGlossMap", mask);
                    material.SetTexture("_OcclusionMap", mask);
                    material.SetFloat("_GlossMapScale", smoothness);
                    material.SetFloat("_OcclusionStrength", 1);
                    material.EnableKeyword("_METALLICGLOSSMAP");
                }
            }
            else Debug.LogWarning("Poly Haven texture set missing: " + folder + "/" + prefix);
            if (metres > 0)
            {
                material.mainTextureScale = Vector2.one / metres;
                worldTiled.Add(material);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            pbrCache[key] = material;
            return material;
        }

        static Material Surfacing(string texture, float metres, Color? tint = null, float smoothness = 1, string variant = "")
            => Used(texture) ? Pbr("Surface " + texture + variant, Library + "/Textures/" + texture, texture, metres, tint, smoothness) : null;

        static bool Used(string id)
        {
            if (library == null || !library.ContainsKey(id))
                throw new InvalidOperationException("Poly Haven asset without a credit entry: " + id);
            usedAssets.Add(id);
            return true;
        }

        // CC0 Freesound recordings prepared by Tools/prepare_sounds.py (title, author, source).
        static readonly string[] SoundCredits =
        {
            "Kitchen Faucet / Water Tap / Running Water Sound\tolehenriksen\tfreesound.org/s/771248",
            "tap water (hand washing)\tmiacx\tfreesound.org/s/614487",
            "Breathing, calm, mouth exhale\tgiddster\tfreesound.org/s/336532",
            "death rattle - sound samples\tMoss___6\tfreesound.org/s/830016",
            "The Last gasp before death\trandbsoundbites\tfreesound.org/s/798649",
            "Heavy Breath Wheezing\tBorgory\tfreesound.org/s/353663",
            "Man Coughing\tckvoiceover\tfreesound.org/s/401334",
            "60Hz electrical mains hum\tchungus43A\tfreesound.org/s/733737",
            "ELECArc_Sparking Electricity Bed\tharrisonlace\tfreesound.org/s/871766",
        };

        // Resources/AssetCredits.txt: type, name, authors and source for each asset in the build.
        static void WriteAssetCredits()
        {
            var lines = usedAssets.Select(id => library[id])
                .OrderBy(a => a.type == "model" ? 0 : 1).ThenBy(a => a.name, StringComparer.OrdinalIgnoreCase)
                .Select(a => a.type + "\t" + a.name + "\t" + a.authors + "\t" + a.url.Replace("https://", ""))
                .Concat(SoundCredits.Select(c => "sound\t" + c));
            string path = "Assets/FirstResponse/Resources/AssetCredits.txt";
            string text = string.Join("\n", lines) + "\n";
            if (!File.Exists(path) || File.ReadAllText(path) != text)
            {
                File.WriteAllText(path, text);
                AssetDatabase.ImportAsset(path);
            }
        }

        static string Find(string folder, string prefix, string kind)
        {
            if (!Directory.Exists(folder)) return null;
            string file = Directory.GetFiles(folder, prefix + kind + "*.jpg").Select(f => f.Replace('\\', '/'))
                .OrderBy(f => f.Length).FirstOrDefault();
            return file ?? (kind == "_diff_" ? Find(folder, prefix, "_diffuse_") : null);
        }

        // arm (R=AO, G=roughness, B=metal) -> Standard mask (R=metal, G=AO, A=smoothness).
        static Texture2D Mask(string folder, string prefix)
        {
            string arm = Find(folder, prefix, "_arm_");
            if (arm == null) return null;
            string target = Library + "/Masks/" + Path.GetFileNameWithoutExtension(arm).Replace("_arm", "") + "_mask.png";
            if (!File.Exists(target) || File.GetLastWriteTimeUtc(target) < File.GetLastWriteTimeUtc(arm))
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                source.LoadImage(File.ReadAllBytes(arm));
                var pixels = source.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i];
                    pixels[i] = new Color32(p.b, p.r, 0, (byte)(255 - p.g));
                }
                var packed = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, true);
                packed.SetPixels32(pixels);
                File.WriteAllBytes(target, packed.EncodeToPNG());
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(packed);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        }

        // Places a Poly Haven model with its footprint centred on 'at' and its base at at.y,
        // scaled from renderer bounds to the API's real dimensions (or to 'height' metres).
        // Poly Haven models import facing +Z; the default 180 turn makes yaw 0 mean "front faces local -Z".
        // Add an entry here for any model that does not follow that convention.
        static readonly Dictionary<string, float> facing = new();

        static Transform Prop(Transform parent, string id, Vector3 at, float yaw = 0, float height = 0, bool lay = false, string label = null)
        {
            if (!Has(id)) throw new InvalidOperationException("Poly Haven model missing: " + id);
            Used(id);
            string folder = Library + "/Models/" + id;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + id + ".fbx");
            var holder = Node(parent, label ?? id.Replace('_', ' '), at);
            holder.localRotation = Quaternion.Euler(0, yaw, 0);
            var model = Object.Instantiate(source, holder, false);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0, facing.TryGetValue(id, out float turn) ? turn : 180, lay ? 90 : 0) * model.transform.localRotation;
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(slot => ModelMaterial(id, folder, slot)).ToArray();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            Bounds local = LocalBounds(holder, renderers);
            float[] dims = library[id].dimensions;
            float real = height > 0 ? height : dims.Length == 3 ? dims[2] / 1000f : local.size.y;
            float measured = lay ? local.size.x : local.size.y;
            float scale = measured > 1e-5f ? real / measured : 1;
            model.transform.localScale *= scale;
            local = LocalBounds(holder, renderers);
            model.transform.localPosition -= new Vector3(local.center.x, local.min.y, local.center.z);
            return holder;
        }

        static Bounds LocalBounds(Transform holder, Renderer[] renderers)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (var renderer in renderers)
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = holder.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }
            return bounds;
        }

        static Material ModelMaterial(string id, string folder, Material slot)
        {
            // Material slot names match the texture set prefix (e.g. CashRegister_01_glass).
            var sets = Directory.GetFiles(folder, "*_diff_*.jpg").Select(f => Path.GetFileName(f))
                .Select(f => f.Substring(0, f.IndexOf("_diff_", StringComparison.Ordinal))).ToList();
            string slotName = slot ? slot.name : id;
            string prefix = sets.Where(s => slotName.StartsWith(s, StringComparison.OrdinalIgnoreCase) ||
                                            s.EndsWith(slotName, StringComparison.OrdinalIgnoreCase))
                                .OrderByDescending(s => s.Length).FirstOrDefault()
                            ?? sets.Where(s => slotName.IndexOf(s.Replace(id + "_", ""), StringComparison.OrdinalIgnoreCase) >= 0)
                                .OrderByDescending(s => s.Length).FirstOrDefault()
                            ?? sets.OrderBy(s => s.Length).FirstOrDefault() ?? id;
            bool glass = slotName.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0;
            string name = "Model " + prefix + (glass && !prefix.Contains("glass") ? " glass" : "");
            var material = Pbr(name, folder, prefix);
            // Picture glazing is left out: at this distance it only mirrors the room and hides the print.
            if (glass && id.Contains("picture_frame")) { Invisible(material); return material; }
            // Glass slots (picture glazing, bottles, gauges) are see-through; bottles keep more colour.
            if (glass && material.GetFloat("_Mode") != 3) Transparent(material, id.Contains("bottle") ? .72f : prefix.Contains("glass") ? .28f : .10f);
            return material;
        }

        static void Transparent(Material material, float alpha)
        {
            material.SetFloat("_Mode", 3);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHABLEND_ON");
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
            var c = material.color; c.a = alpha; material.color = c;
            material.SetFloat("_Glossiness", .92f);
            material.SetFloat("_GlossMapScale", .92f);
            EditorUtility.SetDirty(material);
        }

        static void Invisible(Material material)
        {
            material.SetFloat("_Mode", 2);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = 3000;
            var c = material.color; c.a = 0; material.color = c;
            EditorUtility.SetDirty(material);
        }

        static void Retexture(Transform root, string name, Material material, bool exact = true)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                if (exact ? renderer.name == name : renderer.name.StartsWith(name))
                    renderer.sharedMaterial = material;
        }

        static void Hide(Transform root, params string[] names)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                if (names.Contains(renderer.name)) renderer.enabled = false;
        }

        // Every cube that uses a world-tiled material gets a mesh whose UVs are measured in metres,
        // so a floor, a wall and a worktop all show the texture at the same real scale.
        static void ApplyWorldUvs(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!worldTiled.Contains(renderer.sharedMaterial)) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh || filter.sharedMesh.name != "Cube") continue;
                if (PrefabUtility.IsPartOfPrefabInstance(renderer)) continue;
                filter.sharedMesh = WorldBox(renderer.transform.lossyScale);
            }
            AssetDatabase.SaveAssets();
        }

        static Mesh WorldBox(Vector3 size)
        {
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            string key = size.x.ToString("F3") + "x" + size.y.ToString("F3") + "x" + size.z.ToString("F3");
            if (worldBoxes.TryGetValue(key, out var existing)) return existing;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            void Face(Vector3 normal, Vector3 u, Vector3 v)
            {
                int start = vertices.Count;
                Vector3 centre = normal * .5f;
                float su = Vector3.Scale(u, size).magnitude, sv = Vector3.Scale(v, size).magnitude;
                foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                {
                    vertices.Add(centre + u * corner.x * .5f + v * corner.y * .5f);
                    normals.Add(normal);
                    uvs.Add(new Vector2(corner.x * .5f * su, corner.y * .5f * sv));
                }
                triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }
            Face(Vector3.up, Vector3.right, Vector3.forward);
            Face(Vector3.down, Vector3.right, Vector3.back);
            Face(Vector3.forward, Vector3.left, Vector3.up);
            Face(Vector3.back, Vector3.right, Vector3.up);
            Face(Vector3.right, Vector3.forward, Vector3.up);
            Face(Vector3.left, Vector3.back, Vector3.up);
            var mesh = new Mesh { name = "World UV box " + key };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, worldBoxContainer);
            worldBoxes[key] = mesh;
            return mesh;
        }

        // Collider for large wall-flush furniture that is clear of every station.
        static void Solid(Transform prop)
        {
            if (!prop) return;
            var bounds = LocalBounds(prop, prop.GetComponentsInChildren<Renderer>(true));
            var box = prop.gameObject.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
        }
    }
}
