using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FirstResponse
{
    // Seamless finishes generated in code where no CC0 scan fits a clinical interior:
    // speckled sheet vinyl, an acoustic ceiling-tile grid, painted blockwork, a woven rug and the AED sign.
    // Output is deterministic, so rebuilding rewrites nothing unless a generator changes.
    public static partial class GameBuilder
    {
        const string ProceduralFolder = Generated + "/Procedural";

        // Tileable value noise on a period-sized lattice.
        sealed class Noise
        {
            readonly float[] lattice;
            readonly int period;
            public Noise(int seed, int period)
            {
                this.period = period;
                var random = new System.Random(seed);
                lattice = new float[period * period];
                for (int i = 0; i < lattice.Length; i++) lattice[i] = (float)random.NextDouble();
            }
            float At(int x, int y) => lattice[((y % period + period) % period) * period + (x % period + period) % period];
            // u, v in [0,1): one full period across the texture.
            public float Sample(float u, float v)
            {
                float x = u * period, y = v * period;
                int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                float fx = x - ix, fy = y - iy;
                fx = fx * fx * (3 - 2 * fx);
                fy = fy * fy * (3 - 2 * fy);
                return Mathf.Lerp(Mathf.Lerp(At(ix, iy), At(ix + 1, iy), fx), Mathf.Lerp(At(ix, iy + 1), At(ix + 1, iy + 1), fx), fy);
            }
        }

        static Texture2D SaveTexture(string name, int width, int height, Color[] pixels, bool normal = false, bool repeat = true)
        {
            Directory.CreateDirectory(ProceduralFolder);
            string path = ProceduralFolder + "/" + name + ".png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, normal);
            texture.SetPixels(pixels);
            byte[] bytes = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
            {
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (importer.textureType != type || importer.wrapMode != wrap || importer.anisoLevel != 8)
            {
                importer.textureType = type;
                importer.sRGBTexture = !normal;
                importer.wrapMode = wrap;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Tangent-space normal map from a tileable height field.
        static Color[] NormalsFrom(float[] height, int width, int rows, float strength)
        {
            var result = new Color[height.Length];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < width; x++)
                {
                    float H(int dx, int dy) => height[((y + dy + rows) % rows) * width + (x + dx + width) % width];
                    float sx = (H(1, 0) - H(-1, 0)) * strength, sy = (H(0, 1) - H(0, -1)) * strength;
                    var n = new Vector3(-sx, -sy, 1).normalized;
                    result[y * width + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1);
                }
            return result;
        }

        static Material Finish(string name, Texture2D albedo, Texture2D normal, float metres, Color tint, float smoothness, float bump = 1)
        {
            string path = PbrFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Standard");
            material.color = tint;
            material.mainTexture = albedo;
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", 0);
            material.SetTexture("_MetallicGlossMap", null);
            material.SetTexture("_OcclusionMap", null);
            material.DisableKeyword("_METALLICGLOSSMAP");
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", bump);
            if (normal) material.EnableKeyword("_NORMALMAP"); else material.DisableKeyword("_NORMALMAP");
            if (metres > 0)
            {
                material.mainTextureScale = Vector2.one / metres;
                worldTiled.Add(material);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        // Plain painted or vinyl surface with no texture.
        // Ceilings sit above downlights and only see light bounced off the floor, which the trilight
        // ambient cannot represent. A small emission equal to that bounce keeps them reading white.
        static Material Bounce(Material material, float strength = .50f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.white * strength);
            material.SetTexture("_EmissionMap", material.mainTexture);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Paint(string name, Color colour, float smoothness, float metallic = 0)
        {
            string path = PbrFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = Shader.Find("Standard");
            material.color = colour;
            material.mainTexture = null;
            material.SetTexture("_BumpMap", null);
            material.DisableKeyword("_NORMALMAP");
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        // Light-grey homogeneous sheet vinyl with fine multi-tone flecks. One repeat covers 'metres'.
        static Material HospitalVinyl()
        {
            // Homogeneous hospital sheet vinyl: a pale blue-grey with a soft, directional cloudy
            // mottle (as calendered vinyl has), sparse low-contrast micro-chips, and a heat-welded
            // seam where the 2 m wide sheets meet. Glossy enough to show the ceiling panels.
            const int size = 1024;
            var random = new System.Random(431);
            var cloud = new Noise(7, 6);
            var streak = new Noise(9, 24);
            var fine = new Noise(8, 96);
            var pixels = new Color[size * size];
            var baseColour = new Color(.63f, .675f, .69f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    // Streaks run along the roll (v), stretched 4:1.
                    float shade = (cloud.Sample(u, v) - .5f) * .045f + (streak.Sample(u * .25f, v) - .5f) * .03f +
                        (fine.Sample(u, v) - .5f) * .012f;
                    pixels[y * size + x] = baseColour + new Color(shade, shade * 1.02f, shade * 1.04f, 0);
                }
            var tones = new[] { new Color(.80f, .83f, .84f), new Color(.58f, .62f, .64f), new Color(.66f, .72f, .76f) };
            for (int i = 0; i < 5200; i++)
            {
                int cx = random.Next(size), cy = random.Next(size);
                var tone = tones[random.Next(tones.Length)];
                int index = cy * size + cx;
                pixels[index] = Color.Lerp(pixels[index], tone, .35f + (float)random.NextDouble() * .25f);
            }
            // Heat-welded seam: a 3 px bead of slightly darker weld rod at the sheet edge.
            var weld = new Color(.60f, .64f, .66f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < 3; x++)
                    pixels[y * size + x] = Color.Lerp(pixels[y * size + x], weld, x == 1 ? .85f : .45f);
            var albedo = SaveTexture("Hospital vinyl", size, size, pixels);
            return Finish("Hospital sheet vinyl", albedo, null, 2.0f, Color.white, .74f);
        }

        // 6 mm tempered hardboard pegboard: 25 mm hole pitch, warm brown, one repeat is 0.4 m.
        static Material Pegboard()
        {
            const int size = 512;
            float pitch = size / 16f;
            var grain = new Noise(31, 64);
            var pixels = new Color[size * size];
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x % pitch) - pitch / 2, dy = (y % pitch) - pitch / 2;
                    bool hole = dx * dx + dy * dy < 9f;
                    float g = (grain.Sample(x / (float)size, y / (float)size) - .5f) * .05f;
                    pixels[y * size + x] = hole ? new Color(.08f, .07f, .06f) : new Color(.55f + g, .42f + g, .30f + g);
                    heights[y * size + x] = hole ? 0 : 1;
                }
            var albedo = SaveTexture("Pegboard", size, size, pixels);
            var normal = SaveTexture("Pegboard normal", size, size, NormalsFrom(heights, size, size, 1.5f), true);
            return Finish("Tempered pegboard", albedo, normal, .4f, Color.white, .25f);
        }

        // 600 mm acoustic tiles in a white T-bar grid; one repeat is 2 x 2 tiles (1.2 m).
        static Material CeilingTiles()
        {
            const int size = 512;
            float pxPerTile = size / 2f;
            var random = new System.Random(600);
            var fissure = new Noise(11, 48);
            var heights = new float[size * size];
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float gx = x % pxPerTile, gy = y % pxPerTile;
                    float edge = Mathf.Min(Mathf.Min(gx, pxPerTile - 1 - gx), Mathf.Min(gy, pxPerTile - 1 - gy));
                    float u = x / (float)size, v = y / (float)size;
                    Color c;
                    float h;
                    if (edge < 4) { c = new Color(.95f, .95f, .94f); h = 1; }            // painted T-bar face
                    else if (edge < 6) { c = new Color(.70f, .70f, .69f); h = .2f; }    // shadow line of the reveal
                    else
                    {
                        float n = fissure.Sample(u, v);
                        c = new Color(.90f, .90f, .885f) * (1 - (n - .5f) * .05f);
                        h = .55f + n * .05f;
                    }
                    c.a = 1;
                    pixels[y * size + x] = c;
                    heights[y * size + x] = h;
                }
            // Pinhole perforation typical of mineral-fibre tiles.
            for (int i = 0; i < 9000; i++)
            {
                int x = random.Next(size), y = random.Next(size);
                float gx = x % pxPerTile, gy = y % pxPerTile;
                if (Mathf.Min(Mathf.Min(gx, pxPerTile - gx), Mathf.Min(gy, pxPerTile - gy)) < 8) continue;
                pixels[y * size + x] *= .82f;
                pixels[y * size + x].a = 1;
                heights[y * size + x] -= .15f;
            }
            var albedo = SaveTexture("Ceiling tile grid", size, size, pixels);
            var normal = SaveTexture("Ceiling tile grid normal", size, size, NormalsFrom(heights, size, size, 2.5f), true);
            return Bounce(Finish("Acoustic ceiling tiles", albedo, normal, 1.2f, Color.white, .08f, .8f));
        }

        // 390 x 190 mm blocks with 10 mm joints in running bond, painted with a light eggshell finish.
        // One repeat is 1.6 m wide (4 blocks) and 1.6 m high (8 courses).
        static Material PaintedBlock(string name, Color paint)
        {
            const int size = 1024;
            float pxPerMetre = size / 1.6f;
            var pits = new Noise(21, 96);
            var wave = new Noise(22, 12);
            var heights = new float[size * size];
            var pixels = new Color[size * size];
            float joint = .010f * pxPerMetre, blockW = .40f * pxPerMetre, blockH = .20f * pxPerMetre;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int course = Mathf.FloorToInt(y / blockH);
                    float bx = (x + (course % 2 == 1 ? blockW / 2 : 0)) % blockW, by = y % blockH;
                    float edge = Mathf.Min(Mathf.Min(bx, blockW - bx), Mathf.Min(by, blockH - by));
                    float u = x / (float)size, v = y / (float)size;
                    float pit = pits.Sample(u, v), roll = wave.Sample(u, v);
                    float h;
                    float tone;
                    if (edge < joint / 2) { h = 0; tone = .90f; }
                    else
                    {
                        float bevel = Mathf.Clamp01((edge - joint / 2) / 3f);
                        h = .4f + .6f * bevel + (pit - .5f) * .25f + (roll - .5f) * .1f;
                        tone = 1 - (pit - .5f) * .05f;
                    }
                    heights[y * size + x] = h;
                    pixels[y * size + x] = new Color(tone, tone, tone, 1);
                }
            var albedo = SaveTexture("Painted block", size, size, pixels);
            var normal = SaveTexture("Painted block normal", size, size, NormalsFrom(heights, size, size, 1.6f), true);
            return Finish(name, albedo, normal, 1.6f, paint, .32f, .9f);
        }

        // A wool area rug with a plain field, a patterned border and a central medallion; UVs span the whole rug.
        static Material AreaRug()
        {
            const int width = 1024, height = 768;
            var fibre = new Noise(31, 128);
            var pixels = new Color[width * height];
            var field = new Color(.46f, .13f, .12f);
            var border = new Color(.12f, .17f, .27f);
            var cream = new Color(.86f, .80f, .66f);
            var gold = new Color(.72f, .55f, .30f);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width, v = y / (float)height;
                    float ex = Mathf.Min(x, width - 1 - x), ey = Mathf.Min(y, height - 1 - y);
                    float edge = Mathf.Min(ex, ey);
                    Color c;
                    if (edge < 10) c = cream * .92f;
                    else if (edge < 72)
                    {
                        // Border with a repeating diamond motif.
                        float along = ex < ey ? y : x;
                        float across = edge - 41;
                        float d = Mathf.Abs(((along % 48) - 24)) + Mathf.Abs(across) * 1.4f;
                        c = d < 16 ? (d < 8 ? gold : cream) : border;
                    }
                    else if (edge < 80) c = cream;
                    else
                    {
                        float dx = (u - .5f) * width, dy = (v - .5f) * height;
                        float diamond = Mathf.Abs(dx) / 1.5f + Mathf.Abs(dy);
                        if (diamond < 150) c = diamond < 70 ? (diamond < 30 ? cream : border) : diamond < 80 ? gold : border * 1.25f;
                        else c = field;
                        // Corner spandrels.
                        float cx = Mathf.Abs(dx) - (width / 2f - 80), cy = Mathf.Abs(dy) - (height / 2f - 80);
                        if (cx > -95 && cy > -95 && -cx - cy < 95) c = border * 1.25f;
                    }
                    float f = fibre.Sample(u * 1.0f, v * 1.0f);
                    float tone = .92f + f * .14f + ((x * 7 + y * 13) % 5) * .006f;
                    pixels[y * width + x] = new Color(c.r * tone, c.g * tone, c.b * tone, 1);
                }
            var albedo = SaveTexture("Area rug", width, height, pixels, false, false);
            return Finish("Wool area rug", albedo, null, 0, Color.white, .05f);
        }

        // ILCOR-style AED location sign: white heart with a lightning bolt and a cross on green.
        static Material AedSign()
        {
            const int size = 256;
            var pixels = new Color[size * size];
            var green = new Color(.0f, .52f, .30f);
            Vector2[] bolt = { new(.02f, .42f), new(.16f, .42f), new(-.04f, .08f), new(.10f, .08f), new(-.10f, -.40f), new(.0f, .0f), new(-.14f, .0f) };
            bool InPolygon(Vector2 p, Vector2[] polygon)
            {
                bool inside = false;
                for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
                    if ((polygon[i].y > p.y) != (polygon[j].y > p.y) &&
                        p.x < (polygon[j].x - polygon[i].x) * (p.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                        inside = !inside;
                return inside;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = (x / (float)size - .44f) * 2.6f, py = (y / (float)size - .44f) * 2.6f;
                    float hx = px, hy = py + .15f;
                    float heart = Mathf.Pow(hx * hx + hy * hy - 1, 3) - hx * hx * hy * hy * hy;
                    var c = green;
                    if (heart <= 0) c = Color.white;
                    if (InPolygon(new Vector2(px * .9f, py * .9f), bolt)) c = green;
                    // Small cross, top right.
                    float qx = x / (float)size - .84f, qy = y / (float)size - .84f;
                    if ((Mathf.Abs(qx) < .025f && Mathf.Abs(qy) < .08f) || (Mathf.Abs(qy) < .025f && Mathf.Abs(qx) < .08f)) c = Color.white;
                    // White keyline.
                    if (x < 6 || y < 6 || x > size - 7 || y > size - 7) c = Color.white;
                    c.a = 1;
                    pixels[y * size + x] = c;
                }
            var albedo = SaveTexture("AED location sign", size, size, pixels, false, false);
            var material = Finish("AED location sign", albedo, null, 0, Color.white, .3f);
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", albedo);
            material.SetColor("_EmissionColor", Color.white * .25f);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }
    }
}
