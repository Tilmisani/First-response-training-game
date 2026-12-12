using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    // The objects that cause or treat the injuries, modelled in Blender by Tools/injury_props.py and
    // Tools/make_prop_labels.py (Art/Props). Stations, colliders and hazards stay with the room builders;
    // these only place the models and map their material slots.
    public static partial class GameBuilder
    {
        const string PropsFolder = "Assets/FirstResponse/Art/Props/";

        static Transform Modelled(Transform parent, string name, string file, Vector3 at, params (string slot, Material material)[] slots)
        {
            var map = slots.ToDictionary(s => s.slot, s => s.material);
            return AuthoredProp(parent, name, file, at, slot =>
            {
                Require(map.TryGetValue(slot, out var material), file + " material slot " + slot);
                return material;
            });
        }

        static Renderer PartOf(Transform model, string part)
        {
            var renderer = model.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == part);
            Require(renderer, "modelled part " + part);
            return renderer;
        }

        static Material Printed(string name, string file, float smoothness)
        {
            var material = Paint(name, Color.white, smoothness);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(PropsFolder + file + ".png");
            Require(material.mainTexture, "printed label " + file);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material KnobPlastic => Paint("Black knob plastic", new Color(.08f, .08f, .09f), .55f);

        // Gas range with six burners, knobs and the hot-hob lamp (returned), origin on the floor at its centre.
        static Renderer RangeCooker(Transform parent)
        {
            var model = Modelled(parent, "Range cooker model", "RangeCooker", Vector3.zero,
                ("Steel", Paint("Range stainless steel", new Color(.74f, .75f, .76f), .62f, .55f)),
                ("CastIron", Paint("Cast iron pan supports", new Color(.07f, .07f, .075f), .3f, .4f)),
                ("Burner", Paint("Burner enamel", new Color(.11f, .11f, .12f), .5f)),
                ("Knob", KnobPlastic),
                ("KnobMark", Paint("Knob marking", new Color(.92f, .92f, .90f), .3f)),
                ("OvenGlass", Paint("Oven door glass", new Color(.03f, .03f, .04f), .92f)),
                ("Chrome", Paint("Chrome", new Color(.86f, .87f, .89f), .9f, 1)),
                ("Display", Paint("Cooker clock display", new Color(.02f, .03f, .04f), .9f)),
                ("Plinth", dark),
                ("Indicator", Mat("Hot hob lamp", 0xff3418, 0, "Unlit/Color")));
            return PartOf(model, "Hot burner indicator");
        }

        // 28 cm pan with hot oil on a burner; origin under the centre of the base, handle towards +X.
        static void FryingPan(Transform parent, Vector3 at)
        {
            var steel = Paint("Pan steel", new Color(.22f, .22f, .23f), .55f, .8f);
            Modelled(parent, "Frying pan with hot oil", "FryingPan", at,
                ("PanSteel", steel),
                ("PanCoating", Paint("Non-stick coating", new Color(.06f, .06f, .065f), .45f)),
                ("PanHandle", Paint("Bakelite pan handle", new Color(.03f, .03f, .03f), .4f)),
                ("HotOil", Paint("Hot cooking oil", new Color(.50f, .32f, .07f), .97f)));
        }

        // Sterile gauze swab pouches and a gauze roll; origin on the surface they rest on.
        static void GauzePack(Transform parent, Vector3 at)
        {
            Modelled(parent, "Gauze swabs and roll", "GauzePack", at,
                ("Pouch", Paint("Sterile pouch paper", new Color(.95f, .95f, .93f), .35f)),
                ("PouchLabel", Printed("Gauze swab pouch print", "GauzePouchLabel", .3f)),
                ("Gauze", GauzeMaterial()));
        }

        static void ToothpasteTube(Transform parent, Vector3 at)
        {
            var tube = Modelled(parent, "Toothpaste tube", "ToothpasteTube", at,
                ("TubeBody", Printed("Toothpaste tube print", "ToothpasteLabel", .55f)),
                ("TubeCap", Paint("Tube cap plastic", new Color(.97f, .97f, .97f), .6f)));
            tube.localRotation = Quaternion.Euler(0, -70, 0);   // lies across the tray, not over its edge
        }

        // Cabinet table saw; origin on the floor at its centre, front -Z. Returns the model.
        static Transform TableSaw(Transform parent)
        {
            var guard = Paint("Polycarbonate blade guard", new Color(.85f, .92f, .98f), .9f);
            Transparent(guard, .12f);
            return Modelled(parent, "Table saw model", "TableSaw", Vector3.zero,
                ("Cabinet", Paint("Saw cabinet paint", new Color(.20f, .22f, .25f), .35f)),
                ("Table", Paint("Machined cast iron", new Color(.58f, .59f, .60f), .55f, .6f)),
                ("Steel", Paint("Zinc plated steel", new Color(.72f, .73f, .74f), .5f, .7f)),
                ("Throat", Paint("Throat plate", new Color(.88f, .62f, .08f), .4f)),
                ("Slot", dark),
                ("Knob", KnobPlastic),
                ("Plinth", dark),
                ("Blade", Paint("Saw blade steel", new Color(.80f, .81f, .83f), .75f, 1)),
                ("Carbide", Paint("Carbide teeth", new Color(.28f, .28f, .30f), .6f, .8f)),
                ("Guard", guard),
                ("Fence", Paint("Anodised aluminium", new Color(.74f, .76f, .78f), .5f, .6f)),
                ("FenceFace", Paint("Fence face", new Color(.12f, .12f, .13f), .3f)),
                ("StopYellow", Paint("Emergency stop housing", new Color(.98f, .78f, .05f), .4f)),
                ("StopRed", Paint("Emergency stop red", new Color(.82f, .04f, .04f), .55f)),
                ("StartGreen", Paint("Start button green", new Color(.10f, .62f, .22f), .5f)),
                ("Lamp", Mat("Machine running light", 0xff9735, 0, "Unlit/Color")));
        }

        static void FrontLoader(Transform parent, Material enamel, Material trim, Material rim, Material glass)
        {
            Modelled(parent, "Appliance model", "FrontLoader", Vector3.zero,
                ("Enamel", enamel), ("Trim", trim), ("Rim", rim), ("DoorGlass", glass),
                ("Drum", Paint("Stainless drum", new Color(.70f, .71f, .72f), .6f, .8f)),
                ("Gasket", Paint("Door gasket rubber", new Color(.30f, .31f, .32f), .3f)));
        }

        static void ExtensionBlock(Transform parent, Vector3 at, Material body)
        {
            Modelled(parent, "Extension socket block", "ExtensionBlock", at,
                ("Plastic", body), ("Slot", dark),
                ("Rocker", Paint("Socket rocker switch", new Color(.95f, .95f, .93f), .4f)));
        }

        // The split section of the lead, laid along `direction` with its axis at `centre`.
        static void DamagedLead(Transform parent, Vector3 centre, Vector3 direction, Material sheath, Material copper, Material scorch)
        {
            var lead = Modelled(parent, "Damaged lead with exposed conductors", "DamagedLead", centre - Vector3.up * .0045f,
                ("Sheath", sheath),
                ("Brown", Paint("Live core brown", new Color(.40f, .22f, .10f), .45f)),
                ("Blue", Paint("Neutral core blue", new Color(.10f, .25f, .65f), .45f)),
                ("Green", Paint("Earth core green", new Color(.10f, .55f, .20f), .45f)),
                ("Yellow", Paint("Earth core yellow", new Color(.92f, .80f, .10f), .45f)),
                ("Copper", copper), ("Scorch", scorch));
            lead.localRotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        static void SnackPacket(Transform parent)
        {
            Modelled(parent, "Biscuit packet", "SnackPacket", Vector3.zero,
                ("Wrapper", Printed("Biscuit wrapper print", "SnackLabel", .6f)),
                ("WrapperInside", Paint("Wrapper inner film", new Color(.82f, .82f, .84f), .7f, .8f)));
        }
    }
}
