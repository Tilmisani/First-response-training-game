using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        static void Surface(Material material, string texture, Vector2 tiling)
        {
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FirstResponse/Art/Surfaces/" + texture + ".png");
            if (!image || !material) return;
            material.mainTexture = image;
            material.mainTextureScale = tiling;
            EditorUtility.SetDirty(material);
        }

        static void RoomFinishes(Transform room, int index)
        {
            Material twoTone = Mat("Upholstery linen", 0x3c6264, .14f);
            Surface(twoTone, "Textile", new Vector2(4, 3));
            Surface(warmWood, "Oak", new Vector2(3, 5));
            if (index == 0)
            {
                Material splash = Mat("Ceramic backsplash", 0xa0bcb4, .32f);
                Surface(splash, "Ceramic", new Vector2(13, 2));
                Box(room, "Ceramic tile backsplash", -.46f, 1.465f, 5.515f, 7.35f, .68f, .034f, splash);
                Box(room, "Extraction canopy", -3.90f, 2.20f, 2.79f, 1.41f, .10f, .94f, metal);
                Box(room, "Extraction duct", -3.90f, 2.74f, 3.07f, .48f, 1.12f, .42f, metal);
            }
            else if (index == 1)
            {
                Box(room, "Industrial task light", 0, 2.57f, 4.90f, 6.35f, .061f, .25f, Mat("Task light face", 0xe8f8f7, 0, "Unlit/Color"));
                for (int i = 0; i < 5; i++)
                {
                    Box(room, "Workbench parts drawer", -2.79f + 1.16f * i, .75f, 4.48f, 1.12f, .36f, .30f, concrete);
                    Box(room, "Drawer pull", -2.79f + 1.16f * i, .79f, 4.31f, .27f, .036f, .055f, dark);
                }
            }
            else if (index == 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = -2.8f + i * 2.8f;
                    Box(room, "Pendant cable", x, 2.88f, 3.45f, .028f, .84f, .028f, dark);
                    Shape(room, "Pendant shade", Spot(x, 2.42f, 3.45f), Size(.49f, .13f, .49f), warmWood, PrimitiveType.Cylinder);
                    Shape(room, "Pendant reflector", Spot(x, 2.29f, 3.45f), Size(.40f, .035f, .40f), paper, PrimitiveType.Cylinder);
                }
            }
            else if (index == 3)
            {
                for (int i = 0; i < 3; i++)
                {
                    var cushion = Shape(room, "Woven sofa cushion", Spot(-1.23f + i * .84f, .84f, 4.58f), Size(.45f, .49f, .24f), twoTone, PrimitiveType.Sphere);
                    cushion.localEulerAngles = Spot(13, 12 * (i - 1), 10 * (i - 1));
                }
                Box(room, "Living-room timber frame", -2.79f, 1.94f, 5.56f, 1.09f, .79f, .08f, warmWood);
                Box(room, "Textile wall art", -2.79f, 1.94f, 5.51f, .96f, .68f, .018f, twoTone);
            }
            else if (index == 4)
            {
                Material panel = Mat("Gym wall padding", 0x38454b, .27f);
                Surface(panel, "Rubber", new Vector2(8, 5));
                Box(room, "Padded back wall", -.20f, 1.10f, 5.49f, 9.6f, 1.65f, .13f, panel);
                for (int i = -2; i <= 2; i++)
                    Box(room, "Training lane stripe", i * 1.75f, .014f, 2.63f, .027f, .008f, 2.69f, chalk);
            }
        }
    }
}
