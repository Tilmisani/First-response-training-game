using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FirstResponse
{
    // First-person responder hands. Tools/responder_hands.py cuts the hand and forearm out of the CC0
    // MakeHuman casualty mesh, poses the finger bones for each action and adds a navy uniform sleeve.
    // Every model shares one frame: origin at the palm centre, +Z along the fingers, +Y the back of the
    // hand, thumb on -X (a right hand; mirror X for the left). The palm surface lies 3 cm below the origin.
    public static partial class GameBuilder
    {
        const string HandsFolder = "Assets/FirstResponse/Art/ResponderHands";
        const float PalmDepth = .030f;
        static Material bareHand, nitrileHand, uniformSleeve;

        static void HandMaterials()
        {
            bareHand = Mat("Responder skin", 0xffffff, .32f);
            bareHand.color = new Color(.96f, .90f, .86f);
            bareHand.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FirstResponse/Art/Casualties/Textures/skin7.png");
            bareHand.SetFloat("_Glossiness", .32f);
            EditorUtility.SetDirty(bareHand);
            // Blue nitrile examination glove: saturated blue with a soft sheen.
            nitrileHand = Mat("Responder nitrile glove", 0x3a6fd0, .62f);
            nitrileHand.color = new Color(.22f, .42f, .84f);
            nitrileHand.SetFloat("_Glossiness", .62f);
            EditorUtility.SetDirty(nitrileHand);
            uniformSleeve = Paint("Responder uniform navy", new Color(.07f, .10f, .19f), .14f);
        }

        // A static prop modelled in Blender (Art/Props), with each FBX material slot mapped to a builder material.
        static Transform AuthoredProp(Transform parent, string name, string file, Vector3 at, System.Func<string, Material> slot)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FirstResponse/Art/Props/" + file + ".fbx");
            Require(source, "authored prop " + file);
            var model = Object.Instantiate(source, parent, false);
            model.name = name;
            model.transform.localPosition = at;
            model.transform.localRotation = Quaternion.identity;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++) slots[i] = slot(slots[i] ? slots[i].name : "");
                renderer.sharedMaterials = slots;
            }
            return model.transform;
        }

        // One posed hand with its sleeve. gloved: null follows the attempt (HandSkin), true/false is fixed.
        static Transform ResponderHand(Transform parent, string name, string pose, bool left, Vector3 at, Quaternion rotation, bool? gloved = null)
        {
            if (!bareHand) HandMaterials();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(HandsFolder + "/Hand" + pose + ".fbx");
            Require(source, "responder hand model " + pose);
            var holder = Node(parent, name, at);
            holder.localRotation = rotation;
            var model = Object.Instantiate(source, holder, false);
            model.name = "Hand model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            int skinSlot = 0;
            foreach (var renderer in renderers)
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    bool sleeve = slots[i] && slots[i].name.Contains("Sleeve");
                    if (!sleeve) skinSlot = i;
                    slots[i] = sleeve ? uniformSleeve : gloved == true ? nitrileHand : bareHand;
                }
                renderer.sharedMaterials = slots;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            if (left) holder.localScale = new Vector3(-1, 1, 1);
            if (gloved == null)
            {
                var skin = holder.gameObject.AddComponent<HandSkin>();
                skin.renderers = renderers;
                skin.slot = skinSlot;
                skin.bare = bareHand;
                skin.glove = nitrileHand;
            }
            return holder;
        }

        // Confirms the import kept the shared hand frame (fingers +Z, sleeve -Z, palm below the origin).
        static void CheckHandFrame()
        {
            var probe = ResponderHand(null, "Hand frame probe", "Flat", false, Vector3.zero, Quaternion.identity, false);
            var bounds = new Bounds();
            bool first = true;
            foreach (var renderer in probe.GetComponentsInChildren<MeshRenderer>())
            {
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                foreach (var v in mesh.vertices)
                {
                    var p = probe.InverseTransformPoint(renderer.transform.TransformPoint(v));
                    if (first) { bounds = new Bounds(p, Vector3.zero); first = false; }
                    else bounds.Encapsulate(p);
                }
            }
            Object.DestroyImmediate(probe.gameObject);
            Debug.Log("Responder hand frame: " + bounds.min.ToString("F3") + " to " + bounds.max.ToString("F3"));
            Require(bounds.max.z > .07f && bounds.max.z < .16f && bounds.min.z < -.30f && bounds.min.y > -.12f && bounds.min.y < -.02f,
                "responder hand frame " + bounds.min.ToString("F3") + " " + bounds.max.ToString("F3"));
        }

        // Direct pressure: two flat hands stacked on the dressing, forearms rising toward the responder.
        static void PressureHands(Transform node)
        {
            const float dressing = .008f;
            ResponderHand(node, "Lower responder hand", "Press", false, new Vector3(0, PalmDepth + dressing, .01f), Quaternion.identity);
            ResponderHand(node, "Upper responder hand", "Press", true, new Vector3(-.004f, PalmDepth * 2 + dressing + .022f, -.004f),
                Quaternion.Euler(-4, -14, 0));
        }

        // CPR: heel of the lower hand on the lower sternum, the upper hand on top with fingers wrapped down.
        static void CompressionHands(Transform node, float above)
        {
            const float heel = .036f;
            ResponderHand(node, "Lower responder hand", "CprLower", false, new Vector3(0, PalmDepth + .003f - above, heel), Quaternion.identity);
            ResponderHand(node, "Upper responder hand", "CprUpper", true, new Vector3(.004f, PalmDepth * 2 + .016f - above, heel - .004f),
                Quaternion.Euler(0, 16, 0));
        }

        // Fist around a pen whose axis is the parent's +Y; the little finger faces the needle end.
        static void PenGripHand(Transform pen, float along)
        {
            var rotation = Quaternion.LookRotation(Vector3.left, Vector3.forward);
            Vector3 grip = new(0, -.021f, .032f);
            ResponderHand(pen, "Responder hand on pen", "PenGrip", false, new Vector3(0, along, 0) - rotation * grip, rotation);
        }

        // Electrode held by its top edge between thumb and index finger.
        static void PadHand(Transform pad)
        {
            // The forearm comes in from the rescuer's side so it does not hide the chest.
            var rotation = Quaternion.LookRotation(new Vector3(-1, -.45f, 0), new Vector3(-.45f, 1, 0));
            Vector3 pinch = new(-.036f, -.075f, .050f);
            ResponderHand(pad, "Responder hand holding pad", "Pinch", false, new Vector3(.048f, .004f, 0) - rotation * pinch, rotation);
        }

        // Back blows with the heel of the hand and abdominal thrusts with a fist and covering hand.
        static void ChokingHands(CasualtyActor actor)
        {
            // Parented to the rig: skin landmarks are re-aligned at run time and do not keep the surface normal.
            Vector3 up = actor.rig.forward;   // out of the casualty's back (the body faces -rig.forward)
            Vector3 fingers = Vector3.ProjectOnPlane(actor.rig.up, up).normalized;
            var blow = Node(actor.rig, "Back blow responder", actor.rig.InverseTransformPoint(actor.backContact.position));
            blow.rotation = Quaternion.LookRotation(fingers, up);
            ResponderHand(blow, "Striking hand", "CprLower", false, new Vector3(0, PalmDepth + .004f, .035f), Quaternion.identity);
            actor.backBlowHand = blow.gameObject;
            blow.gameObject.SetActive(false);

            Vector3 front = -actor.rig.forward;
            Vector3 point = actor.breathingContact.position - actor.rig.up * .21f + front * .01f;
            var thrust = Node(actor.rig, "Abdominal thrust responder", actor.rig.InverseTransformPoint(point));
            thrust.rotation = Quaternion.LookRotation(Vector3.Cross(front, actor.rig.up), actor.rig.up);
            // Thumb side of the fist against the abdomen, just above the navel; the other hand wraps over it.
            ResponderHand(thrust, "Fist", "Fist", false, new Vector3(.068f, 0, -.03f), Quaternion.Euler(0, 30, 0));
            ResponderHand(thrust, "Covering hand", "Handle", true, new Vector3(.075f, .035f, -.05f), Quaternion.Euler(0, 150, 0));
            actor.thrustHands = thrust.gameObject;
            thrust.gameObject.SetActive(false);
        }

        // The responder's hand around the jug handle while pouring.
        static void JugHand(Transform jug, Vector3 handle)
        {
            var rotation = Quaternion.LookRotation(Vector3.right, Vector3.back);
            Vector3 grip = new(0, -.029f, .035f);
            ResponderHand(jug, "Responder hand on jug", "Handle", false, handle - rotation * grip, rotation);
        }
    }
}
