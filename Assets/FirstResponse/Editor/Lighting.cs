using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

namespace FirstResponse
{
    // Linear HDR rendering, Post-Processing v2, room relighting, emissive fixtures and reflection probes.
    public static partial class GameBuilder
    {
        const string ProfilePath = Generated + "/Training post profile.asset";

        static void RenderingSettings()
        {
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            QualitySettings.pixelLightCount = 8;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 25;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.80f, .80f, .82f);
            RenderSettings.ambientEquatorColor = new Color(.64f, .62f, .60f);
            RenderSettings.ambientGroundColor = new Color(.38f, .36f, .34f);
            RenderSettings.ambientIntensity = 1;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = .85f;
        }

        static void CameraPost(Camera camera, Transform root)
        {
            camera.allowHDR = true;
            camera.allowMSAA = false;
            var resources = AssetDatabase.LoadAssetAtPath<PostProcessResources>(
                "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
            var layer = camera.gameObject.AddComponent<PostProcessLayer>();
            layer.Init(resources);
            layer.volumeTrigger = camera.transform;
            layer.volumeLayer = 1 << 0;
            layer.antialiasingMode = PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing;
            layer.subpixelMorphologicalAntialiasing.quality = SubpixelMorphologicalAntialiasing.Quality.High;
            layer.stopNaNPropagation = true;

            var volume = Node(root, "Global post-processing", Vector3.zero).gameObject.AddComponent<PostProcessVolume>();
            volume.isGlobal = true;
            volume.priority = 1;
            volume.sharedProfile = Profile();
        }

        static PostProcessProfile Profile()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<PostProcessProfile>();
            profile.name = "Training post profile";
            AssetDatabase.CreateAsset(profile, ProfilePath);
            T Add<T>() where T : PostProcessEffectSettings
            {
                var effect = profile.AddSettings<T>();
                effect.enabled.Override(true);
                effect.name = typeof(T).Name;
                effect.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }
            var grading = Add<ColorGrading>();
            grading.gradingMode.Override(GradingMode.HighDefinitionRange);
            grading.tonemapper.Override(Tonemapper.ACES);
            grading.postExposure.Override(.6f);
            grading.temperature.Override(4);
            grading.saturation.Override(6);
            grading.contrast.Override(8);
            var bloom = Add<Bloom>();
            bloom.intensity.Override(1.1f);
            bloom.threshold.Override(1.1f);
            bloom.softKnee.Override(.55f);
            bloom.diffusion.Override(7);
            var occlusion = Add<AmbientOcclusion>();
            occlusion.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
            occlusion.intensity.Override(.6f);
            occlusion.thicknessModifier.Override(1.4f);
            var vignette = Add<Vignette>();
            vignette.intensity.Override(.25f);
            vignette.smoothness.Override(.42f);
            vignette.rounded.Override(false);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static Material Emissive(string name, Color colour, float strength)
        {
            string path = PbrFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = colour;
            material.SetFloat("_Glossiness", .2f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", colour * strength);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Light Fill(Transform parent, string name, Vector3 at, Color tint, float intensity, float range)
        {
            var light = Node(parent, name, at).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = tint;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        // One soft-shadowed key per area, everything else unshadowed; diffusers glow above the bloom threshold.
        static void Relight(Transform area, bool hub, Color tint, Vector3 key)
        {
            var diffuser = Emissive("Luminaire emissive", new Color(1, .97f, .92f), 2.4f);
            Retexture(area, "Diffuser", diffuser);
            foreach (var light in area.GetComponentsInChildren<Light>(true).Where(l => l.name == "Ceiling light"))
            {
                light.shadows = LightShadows.None;
                light.color = tint;
                // Just below the luminaire rather than touching the ceiling, which would hot-spot it.
                light.transform.localPosition = new Vector3(light.transform.localPosition.x, 2.85f, light.transform.localPosition.z);
                light.intensity = hub ? 1.7f : 1.8f;
                light.range = hub ? 11 : 9;
            }
            float width = hub ? 20 : 12.2f, depth = hub ? 14 : 11.4f;
            // A second row of luminaires toward the back of each area.
            for (int side = -1; side <= 1; side += 2)
            {
                var at = new Vector3(side * width * .27f, 3.14f, depth * .3f);
                Box(area, "Recessed light well", at.x, at.y + .11f, at.z, 1.5f, .11f, .46f, metal);
                Box(area, "Diffuser", at.x, at.y + .04f, at.z, 1.36f, .055f, .34f, diffuser);
                Fill(area, "Ceiling light", new Vector3(at.x, 2.85f, at.z), tint, hub ? 1.7f : 1.7f, hub ? 11 : 9);
            }
            if (hub)
                foreach (float x in new[] { 0f })
                    foreach (float z in new[] { -4.2f, 2.0f })
                    {
                        Box(area, "Recessed light well", x, 3.25f, z, 1.5f, .11f, .46f, metal);
                        Box(area, "Diffuser", x, 3.18f, z, 1.36f, .055f, .34f, diffuser);
                        Fill(area, "Ceiling light", new Vector3(x, 2.85f, z), tint, 1.6f, 10);
                    }
            var main = Node(area, "Key light", key).gameObject.AddComponent<Light>();
            main.type = LightType.Point;
            main.color = tint;
            main.intensity = hub ? 1.9f : 2.1f;
            main.range = hub ? 13 : 10;
            main.shadows = LightShadows.Soft;
            main.shadowStrength = .78f;
            main.shadowResolution = LightShadowResolution.VeryHigh;
            main.shadowBias = .03f;
            main.shadowNormalBias = .25f;
            main.shadowNearPlane = .2f;
            main.renderMode = LightRenderMode.ForcePixel;

            var probe = Node(area, "Room reflection probe", new Vector3(0, 1.62f, 0)).gameObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.boxProjection = true;
            probe.size = new Vector3(width - .1f, 3.3f, depth - .1f);
            probe.resolution = 128;
            probe.hdr = true;
            probe.intensity = 1;
            probe.blendDistance = .5f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(.2f, .2f, .22f);
            probe.shadowDistance = 0;
        }
    }
}
