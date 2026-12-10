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
        public override uint GetVersion() => 3;

        void OnPreprocessModel()
        {
            if (assetPath.StartsWith("Assets/FirstResponse/Art/ResponderHands/"))
            {
                // Static posed hands from Tools/responder_hands.py; materials are assigned in ResponderHands.cs.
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

        void OnPreprocessTexture()
        {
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
