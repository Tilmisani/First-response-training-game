using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    // QA only: regenerates the scene and renders still views of every area through the player camera.
    public static class VisualPreview
    {
        public static void Render()
        {
            GameBuilder.Generate();
            string folder = System.Environment.GetEnvironmentVariable("FR_PREVIEW") ?? "Builds/QA/visual-preview";
            Directory.CreateDirectory(folder);
            var game = Object.FindObjectsByType<TrainingGame>(FindObjectsSortMode.None).Single();
            var camera = game.player.eyes;
            foreach (var probe in game.GetComponentsInChildren<ReflectionProbe>(true)) probe.RenderProbe();
            var output = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            void Shot(string name, Vector3 from, Vector3 at)
            {
                camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                camera.targetTexture = output;
                camera.Render();
                camera.Render();
                RenderTexture.active = output;
                var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
                Object.DestroyImmediate(image);
                RenderTexture.active = null;
            }
            Shot("hub-arrival", new Vector3(0, 1.65f, -4.95f), new Vector3(0, 1.4f, 3));
            Shot("hub-reception", new Vector3(-1.5f, 1.65f, -4.2f), new Vector3(-7, .9f, -.6f));
            Shot("hub-lounge", new Vector3(1.5f, 1.65f, -4.2f), new Vector3(7.5f, .9f, .5f));
            for (int i = 0; i < 5; i++)
            {
                float x = 28 * (i + 1);
                Shot("room" + i + "-arrival", new Vector3(x, 1.65f, -4.2f), new Vector3(x, 1.1f, 3));
                Shot("room" + i + "-left", new Vector3(x + 4.6f, 1.65f, -4.6f), new Vector3(x - 3, 1, 3.5f));
                Shot("room" + i + "-right", new Vector3(x - 4.6f, 1.65f, -4.6f), new Vector3(x + 3.5f, 1, 3));
                Shot("room" + i + "-close", new Vector3(x + .86f - 1.2f, 1.55f, 1.05f - 1.3f), new Vector3(x + .86f, 1.0f, 1.05f));
            }
            // FR_SHOTS="name:x,y,z:x,y,z;..." adds custom views.
            foreach (string spec in (System.Environment.GetEnvironmentVariable("FR_SHOTS") ?? "").Split(';'))
            {
                var parts = spec.Split(':');
                if (parts.Length != 3) continue;
                Vector3 V(string t) { var f = t.Split(',').Select(float.Parse).ToArray(); return new Vector3(f[0], f[1], f[2]); }
                Shot(parts[0], V(parts[1]), V(parts[2]));
            }
            if (System.Environment.GetEnvironmentVariable("FR_CALIBRATE") != null)
            {
                var bench = new GameObject("Calibration bench").transform;
                bench.position = new Vector3(-200, 0, 0);
                var lamp = new GameObject("Calibration light").AddComponent<Light>();
                lamp.type = LightType.Directional; lamp.intensity = 2.2f;
                lamp.transform.rotation = Quaternion.Euler(35, 20, 0);
                string[] ids = System.Environment.GetEnvironmentVariable("FR_CALIBRATE").Split(',');
                for (int i = 0; i < ids.Length; i++)
                {
                    var prop = GameBuilder.PreviewProp(bench, ids[i], new Vector3(i * 6, 0, 0));
                    if (!prop) continue;
                    var bounds = new Bounds(prop.position, Vector3.zero);
                    foreach (var r in prop.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                    float d = Mathf.Max(bounds.size.x, bounds.size.y) * .95f + .15f;
                    Shot("cal-" + ids[i], bounds.center + new Vector3(d * .35f, d * .3f, -d), bounds.center);
                }
                Object.DestroyImmediate(bench.gameObject);
                Object.DestroyImmediate(lamp.gameObject);
            }
            camera.targetTexture = null;
            Debug.Log("FIRST RESPONSE PREVIEW WRITTEN " + folder);
        }
    }
}

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        public static Transform PreviewProp(Transform parent, string id, Vector3 at) => Prop(parent, id, at);
    }
}
