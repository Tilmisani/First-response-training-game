using UnityEditor;

namespace FirstResponse
{
    // Import rules for the CC0 Poly Haven library fetched by Tools/fetch_polyhaven.py.
    // Materials are rebuilt in code (GameBuilder.PolyHaven.cs), so the model keeps only
    // its material slot names, which say which texture set belongs to which submesh.
    sealed class PolyHavenImport : AssetPostprocessor
    {
        const string Folder = "Assets/FirstResponse/Art/PolyHaven/";
        static readonly string[] LargeModels =
        {
            "sofa_02", "modern_arm_chair_01", "dining_chair_02", "wooden_display_shelves_01", "steel_frame_shelves_02",
            "metal_tool_chest", "old_drill_press", "potted_plant_01", "potted_plant_02", "standing_chalkboard_01",
            "wheelchair_01", "modern_coffee_table_01", "painted_wooden_bench", "hanging_picture_frame"
        };

        // Bump when the rules change so Unity reimports the library.
        public override uint GetVersion() => 6;

        void OnPreprocessModel()
        {
            if (assetPath.StartsWith("Assets/FirstResponse/Art/ResponderHands/") || assetPath.StartsWith("Assets/FirstResponse/Art/Props/"))
            {
                // Static meshes authored in Blender (Tools/responder_hands.py, Tools/laundry_props.py);
                // materials are assigned by the builder.
                var hand = (ModelImporter)assetImporter;
                hand.importCameras = hand.importLights = hand.addCollider = hand.importAnimation = false;
                hand.animationType = ModelImporterAnimationType.None;
                hand.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                hand.materialLocation = ModelImporterMaterialLocation.InPrefab;
                hand.importBlendShapes = false;
                hand.meshCompression = ModelImporterMeshCompression.Off;
                hand.isReadable = true;
                return;
            }
            if (!assetPath.StartsWith(Folder)) return;
            var model = (ModelImporter)assetImporter;
            model.importCameras = false;
            model.importLights = false;
            model.addCollider = false;
            model.importAnimation = false;
            model.animationType = ModelImporterAnimationType.None;
            model.isReadable = false;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab;
            model.materialSearch = ModelImporterMaterialSearch.Local;
            model.importBlendShapes = false;
            model.meshCompression = ModelImporterMeshCompression.Off;
        }

        // Recorded clips are levelled by Tools/prepare_sounds.py; import normalisation would undo the mix.
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/FirstResponse/Resources/")) return;
            var audio = (AudioImporter)assetImporter;
            audio.forceToMono = true;
            var settings = audio.defaultSampleSettings;
            settings.loadType = UnityEngine.AudioClipLoadType.DecompressOnLoad;
            bool music = assetPath.EndsWith("HubMusic.wav");
            settings.compressionFormat = music || assetPath.Contains("Airway") || assetPath.Contains("Water") || assetPath.Contains("Wheeze")
                ? UnityEngine.AudioCompressionFormat.Vorbis : UnityEngine.AudioCompressionFormat.PCM;
            settings.quality = .7f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            audio.defaultSampleSettings = settings;
            // Normalisation is only exposed through the serialized importer.
            var serialized = new SerializedObject(audio);
            serialized.FindProperty("m_Normalize").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/FirstResponse/Art/Effects/"))
            {
                // Wound decals and water shapes from Tools/make_effect_textures.py.
                var effect = (TextureImporter)assetImporter;
                bool normal = assetPath.EndsWith("_n.png"), gloss = assetPath.EndsWith("_g.png") || assetPath.EndsWith("_h.png");
                // Tiling maps (hives, gauze) repeat; single decals clamp to their transparent border.
                string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                bool tiling = name.StartsWith("HivesTile") || name.StartsWith("GauzeRoll");
                effect.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                effect.sRGBTexture = !normal && !gloss;
                effect.alphaIsTransparency = !normal && !gloss;
                effect.wrapMode = tiling ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
                effect.maxTextureSize = 1024;
                effect.anisoLevel = 4;
                effect.mipmapEnabled = true;
                return;
            }
            if (!assetPath.StartsWith(Folder)) return;
            var texture = (TextureImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool floor = assetPath.Contains("/Textures/") && file.Contains("_2k");
            // Small props are seen from a metre or more: 512 px is plenty and keeps the build lean.
            bool large = assetPath.Contains("/Textures/") || System.Array.Exists(LargeModels, id => file.StartsWith(id));
            texture.maxTextureSize = floor ? 2048 : large ? 1024 : 512;
            texture.mipmapEnabled = true;
            texture.anisoLevel = floor ? 8 : 4;
            texture.textureCompression = TextureImporterCompression.Compressed;
            if (file.Contains("_nor_gl"))
            {
                texture.textureType = TextureImporterType.NormalMap;
            }
            else if (file.Contains("_arm") || file.EndsWith("_mask"))
            {
                texture.textureType = TextureImporterType.Default;
                texture.sRGBTexture = false;
            }
            else
            {
                texture.textureType = TextureImporterType.Default;
                texture.sRGBTexture = true;
            }
        }
    }
}
