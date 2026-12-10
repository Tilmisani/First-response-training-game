using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    // Water and injury effects: the refracting water stream, foam where it lands, the drain swirl,
    // wet floor and blood pools, and the wound decals laid over the casualties' skin.
    public static partial class GameBuilder
    {
        const string EffectsFolder = "Assets/FirstResponse/Art/Effects/";

        static Texture2D Effect(string name)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(EffectsFolder + name + ".png");
            Require(texture, "effect texture " + name);
            return texture;
        }

        // Colour, normal and smoothness maps from Tools/make_effect_textures.py on the decal shader.
        static Material DecalMaterial(string texture, float wet = 0)
        {
            var material = Mat("Decal " + texture, 0xffffff, 0, "FirstResponse/Skin Decal");
            material.mainTexture = Effect(texture);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(EffectsFolder + texture + "_n.png");
            var gloss = AssetDatabase.LoadAssetAtPath<Texture2D>(EffectsFolder + texture + "_g.png");
            material.SetTexture("_BumpMap", normal ? normal : Texture2D.normalTexture);
            material.SetTexture("_GlossMap", gloss ? gloss : Texture2D.blackTexture);
            material.SetFloat("_Wet", wet);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material WaterStreamMaterial()
        {
            var material = Mat("Running water stream", 0xd2f0ff, 0, "FirstResponse/Water Stream");
            material.SetFloat("_Speed", 3.5f);
            material.SetFloat("_Refraction", .03f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // A stream that narrows as it falls (water accelerates and thins under gravity).
        static void TaperStream(LineRenderer stream, float top, float bottom)
        {
            stream.sharedMaterial = WaterStreamMaterial();
            stream.widthMultiplier = 1;
            stream.widthCurve = new AnimationCurve(new Keyframe(0, top), new Keyframe(.25f, top * .82f), new Keyframe(1, bottom));
            stream.textureMode = LineTextureMode.Stretch;
            stream.numCapVertices = 3;
            stream.alignment = LineAlignment.View;
            stream.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material Particles(string name, string texture, Color tint)
        {
            var material = Mat(name, 0xffffff, 0, "FirstResponse/Training Fluid");
            material.color = tint;
            material.mainTexture = Effect(texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        // Spinning, flattened sprites: foam where the stream breaks on skin, or the swirl over a drain.
        static ParticleSystem Swirl(Transform parent, string name, Vector3 at, string texture, Color tint, float size, float spin, float rate)
        {
            var system = Node(parent, name, at).gameObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = .55f;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .8f, size * 1.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.startColor = tint;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 24;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.enabled = false;
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = spin * Mathf.Deg2Rad;
            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, .7f), new Keyframe(1, 1.15f)));
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = Particles(name + " sprite", texture, tint);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        // A flat decal on a level surface (floor water or blood), facing up.
        static Transform FloorDecal(Transform parent, string name, Vector3 at, Vector2 size, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = at;
            quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
            quad.transform.localScale = new Vector3(size.x, size.y, 1);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return quad.transform;
        }
    }
}
