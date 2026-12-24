using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        static CasualtyActor MakeCasualty(Transform room, int index, Vector3 position)
        {
            var person = Node(room, "Adult casualty", position);
            var actor = person.gameObject.AddComponent<CasualtyActor>();
            actor.room = index;
            actor.animator = person.GetComponent<Animator>();
            actor.animator.runtimeAnimatorController = poses;
            actor.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            actor.sound = Spatial(person, 5);
            bool standing = Standing(index);
            actor.observationView = Node(room, "Assessment viewpoint", position + Spot(standing ? .88f : .95f, 1.15f, standing ? -1.12f : .95f));
            actor.observationTarget = Node(room, "Assessment gaze", position + Spot(0, standing ? 1.23f : .28f, standing ? 0 : 1.02f));
            actor.treatmentView = Node(room, "Treatment viewpoint", position + Spot(-.83f, 1.04f, .97f));
            var rig = Node(person, "Rig", Vector3.zero);
            actor.rig = rig;
            var skin = Mat("Skin " + index, new[] { 0xd49d75, 0x935f46, 0xbc815b, 0xa47053, 0xc8936a, 0x8a5a40, 0xb88763 }[index]);
            var shirt = Mat("Casualty shirt " + index, new[] { 0xb9a982, 0x3c6d80, 0xad6e70, 0x8b8eaa, 0x586977, 0x8c8577, 0x7d2a33 }[index]);
            var pants = Mat("Casualty trousers " + index, new[] { 0x485259, 0x637073, 0x374d55, 0x51615b, 0x3a424c, 0x5c5850, 0x3e5878 }[index]);
            var hair = Mat("Casualty hair " + index, new[] { 0x302629, 0x241f1e, 0x382920, 0x322d26, 0x242427, 0x1a1716, 0x241a16 }[index]);
            var torso = Node(rig, "Torso", Spot(0, 1.03f, 0));
            Ellipsoid(torso, "Shirt body", Spot(0, .19f, 0), Size(.43f, .57f, .24f), shirt);
            Ellipsoid(torso, "Shoulder taper", Spot(0, .374f, .004f), Size(.48f, .25f, .239f), shirt);
            Ellipsoid(torso, "Neck", Spot(0, .49f, 0), Size(.125f, .18f, .125f), skin);
            Ellipsoid(rig, "Waist", Spot(0, .94f, .012f), Size(.34f, .28f, .22f), pants);
            var head = Node(torso, "Head", Spot(0, .60f, 0));
            Ellipsoid(head, "Head", Spot(0, .041f, 0), Size(.225f, .302f, .225f), skin);
            Ellipsoid(head, "Jaw", Spot(0, -.009f, -.018f), Size(.193f, .189f, .192f), skin);
            Ellipsoid(head, "Hair", Spot(0, .105f, .023f), Size(.233f, .185f, .214f), hair);
            Ellipsoid(head, "Hairline", Spot(-.053f, .12f, -.055f), Size(.122f, .13f, .11f), hair);
            Ellipsoid(head, "Nose", Spot(0, .027f, -.111f), Size(.039f, .057f, .051f), skin);
            Ellipsoid(head, "Mouth", Spot(0, -.027f, -.113f), Size(.055f, .011f, .009f), hair);
            foreach (float s in new[] { -1f, 1f })
            {
                Ellipsoid(head, "Ear", Spot(.109f * s, .031f, .002f), Size(.045f, .069f, .05f), skin);
                Ellipsoid(head, "Brow", Spot(s * .046f, .067f, -.098f), Size(.046f, .012f, .012f), hair);
                if (standing)
                {
                    Ellipsoid(head, "Eye", Spot(s * .046f, .047f, -.102f), Size(.038f, .019f, .014f), paper);
                    Ellipsoid(head, "Iris", Spot(s * .046f, .047f, -.11f), Size(.016f, .016f, .009f), hair);
                }
                else Ellipsoid(head, "Closed eye", Spot(s * .046f, .047f, -.105f), Size(.039f, .009f, .010f), hair);
                string side = s < 0 ? "L" : "R";
                var shoulder = Node(torso, side + "Arm", Spot(.228f * s, .382f, 0));
                Ellipsoid(shoulder, "Shirt sleeve", Spot(0, -.07f, 0), Size(.15f, .24f, .16f), shirt);
                Ellipsoid(shoulder, "Upper arm", Spot(0, -.17f, 0), Size(.123f, .26f, .129f), skin);
                var elbow = Node(shoulder, "Elbow", Spot(0, -.28f, 0));
                Ellipsoid(elbow, "Forearm", Spot(0, -.116f, 0), Size(.105f, .26f, .11f), skin);
                Node(elbow, "Wrist pivot", Spot(0, -.255f, 0));
                Ellipsoid(elbow, "Hand", Spot(0, -.26f, 0), Size(.085f, .135f, .09f), skin);
                if (s > 0 && (index < 2 || index == 5))
                {
                    actor.upperArm = shoulder;
                    actor.forearm = elbow;
                    actor.wrist = Node(elbow, "Wrist contact", Spot(0, -.255f, 0));
                    actor.injuryContact = Node(elbow, "Injury contact", Spot(0, -.116f, -.05f));
                    if (index == 0)
                    {
                        // The skinned toothpaste smear is added with the wounds (AnatomyBuilder).
                        actor.consequenceProp = Node(actor.injuryContact, "Toothpaste on skin preview", Vector3.zero).gameObject;
                        actor.consequenceProp.SetActive(false);
                    }
                    else if (index == 1)
                    {
                        actor.bleeding = TreatmentParticles(actor.injuryContact, "Small blood droplets", .012f, .32f,
                            Fluid("Training blood droplets", 0x761e2c, .86f, true), 2.4f);
                        actor.bloodPool = FloorDecal(room, "Pooled blood on floor", Vector3.zero, Vector2.one, DecalMaterial("BloodPool", .9f));
                        actor.bloodPool.gameObject.SetActive(false);
                    }
                    // The skinned gauze wrap is added once the skinned body exists (SkinOverlays.WrapDressing).
                    actor.dressing = Node(actor.injuryContact, index == 1 ? "Pressure dressing and bandage" : "Burn dressing under loose gauze", Vector3.zero);
                    actor.dressing.gameObject.SetActive(false);
                    if (index == 1)
                    {
                        var hands = Node(actor.injuryContact, "Direct pressure responder", Spot(0, 0, -.02f));
                        actor.pressureHands = hands;
                        PressureHands(hands);
                        hands.gameObject.SetActive(false);
                    }
                }
                var hip = Node(rig, side + "Leg", Spot(.108f * s, .89f, 0));
                Ellipsoid(hip, "Trouser thigh", Spot(0, -.20f, 0), Size(.184f, .515f, .188f), pants);
                var knee = Node(hip, "Knee", Spot(0, -.44f, 0));
                Ellipsoid(knee, "Knee fabric", Spot(0, -.012f, .003f), Size(.145f, .17f, .152f), pants);
                Ellipsoid(knee, "Trouser calf", Spot(0, -.20f, .01f), Size(.140f, .457f, .146f), pants);
                Node(knee, "Ankle pivot", Spot(0, -.410f, 0));
                Ellipsoid(knee, "Shoe", Spot(0, -.405f, -.067f), Size(.149f, .113f, .266f), dark);
            }

            if (index is 2 or 4) SetSternum(actor, room, position, index);
            SetSkin(actor, index);
            if (!standing) rig.localRotation = Quaternion.Euler(90, 0, 0);
            else if (index == 1) rig.localRotation = Quaternion.Euler(0, -6, 0);
            return actor;
        }

        // The shoe mesh includes socks that poke through the trouser cuffs: keep only the part up to the ankle.
        static void TrimSocks(SkinnedMeshRenderer shoes, int index)
        {
            var baked = new Mesh();
            shoes.BakeMesh(baked);
            var height = baked.vertices.Select(point => (shoes.transform.position + shoes.transform.rotation * point).y).ToArray();
            UnityEngine.Object.DestroyImmediate(baked);
            float top = height.Min() + .115f;
            var trimmed = UnityEngine.Object.Instantiate(shoes.sharedMesh);
            for (int sub = 0; sub < trimmed.subMeshCount; sub++)
            {
                var triangles = trimmed.GetTriangles(sub);
                var kept = new System.Collections.Generic.List<int>();
                for (int i = 0; i < triangles.Length; i += 3)
                    if (height[triangles[i]] <= top || height[triangles[i + 1]] <= top || height[triangles[i + 2]] <= top)
                        kept.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
                trimmed.SetTriangles(kept, sub, false);
            }
            string path = Generated + "/Trimmed shoes " + index + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing)
            {
                EditorUtility.CopySerialized(trimmed, existing);
                UnityEngine.Object.DestroyImmediate(trimmed);
                trimmed = existing;
            }
            else AssetDatabase.CreateAsset(trimmed, path);
            shoes.sharedMesh = trimmed;
        }

        static void SetSkin(CasualtyActor actor, int index)
        {
            const string folder = "Assets/FirstResponse/Art/Casualties/";
            // Rooms 6 and 7 reuse body meshes 3 and 4 with their own skin, hair and clothing textures.
            int mesh = index == 5 ? 3 : index == 6 ? 4 : index + 1;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Casualty" + mesh + ".fbx");
            if (!asset) return;
            var rig = actor.rig;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, rig);
            model.name = "Skinned adult";
            var bones = model.GetComponentsInChildren<Transform>().GroupBy(x => x.name).ToDictionary(x => x.Key, x => x.First());
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (renderers.Length == 0 || !bones.TryGetValue("head", out var head) ||
                !bones.TryGetValue("upperarm_l", out var leftShoulder))
                throw new InvalidOperationException("Incomplete imported adult skeleton " + (index + 1));

            SkinnedMeshRenderer body = null, outfit = null;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                renderer.updateWhenOffscreen = true;
                bounds.Encapsulate(renderer.bounds);
                string part = renderer.name.ToLowerInvariant();
                string map = part.Contains("casualsuit") || part.Contains("worksuit") ? "outfit" + (index + 1) :
                    part.Contains("short0") || part.Contains("bob01") ? "hair" + (index + 1) :
                    part.Contains("shoes") ? "shoes" : part.Contains("low-poly") ? "eyes" : "skin" + (index + 1);
                if (map.StartsWith("skin") && (!body || renderer.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = renderer;
                if (map.StartsWith("outfit")) outfit = renderer;
                if (map == "shoes") actor.shoes = renderer;
                Material appearance = Mat("Human appearance " + map, 0xffffff, map == "eyes" ? .55f : .15f);
                string texturePath = folder + "Textures/" + map;
                var image = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath + ".png") ??
                    AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath + ".jpg");
                appearance.mainTexture = image;
                appearance.color = image ? Color.white : Color32From(map.StartsWith("skin") ? 0xbb846a : map.StartsWith("hair") ? 0x382823 : 0x667d7e);
                if (map.StartsWith("hair"))
                {
                    appearance.SetFloat("_Mode", 1);
                    appearance.EnableKeyword("_ALPHATEST_ON");
                    appearance.SetFloat("_Cutoff", .42f);
                    appearance.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
                EditorUtility.SetDirty(appearance);
                renderer.sharedMaterials = Enumerable.Repeat(appearance, renderer.sharedMaterials.Length).ToArray();
            }
            float factor = 1.77f / bounds.size.y;
            model.transform.localScale = Vector3.one * factor;
            model.transform.localPosition = Vector3.up * ((rig.position.y - bounds.min.y) * factor - .04f);
            // Standardize the direction of the face independently of FBX conversion.
            if (bones.TryGetValue("ball_l", out var toes) && bones.TryGetValue("foot_l", out var ankle) &&
                (toes.position - ankle.position).z > .02f)
                model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            if (actor.shoes) TrimSocks(actor.shoes, index);

            foreach (var renderer in rig.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform.IsChildOf(model.transform)) continue;
                if (actor.injuryContact && renderer.transform.IsChildOf(actor.injuryContact)) continue;
                if (actor.padLeft && renderer.transform.IsChildOf(actor.padLeft)) continue;
                if (actor.padRight && renderer.transform.IsChildOf(actor.padRight)) continue;
                renderer.enabled = false;
            }
            var follower = actor.model = actor.gameObject.AddComponent<CasualtyModel>();
            follower.space = rig;
            var joints = new List<CasualtyModel.Joint>();
            Quaternion inverse = Quaternion.Inverse(rig.rotation);
            Transform Skin(string name) => bones.TryGetValue(name, out var value) ? value : null;
            void Map(string controlPath, string boneName, string controlEnd = null, string boneEnd = null)
            {
                var control = rig.Find(controlPath);
                var skin = Skin(boneName);
                if (!control || !skin) return;
                Transform skinTip = boneEnd != null ? Skin(boneEnd) : null;
                Transform controlTip = controlEnd != null ? control.Find(controlEnd) : null;
                joints.Add(new CasualtyModel.Joint
                {
                    control = control, skin = skin, controlTip = controlTip, skinTip = skinTip,
                    restControl = inverse * control.rotation, restSkin = inverse * skin.rotation,
                    bindDirection = skinTip ? inverse * (skinTip.position - skin.position) : Vector3.zero
                });
            }
            Map("Torso", "spine_01");
            Map("Torso/Head", "head");
            bool leftIsPositive = rig.InverseTransformPoint(leftShoulder.position).x > 0;
            foreach (string controlSide in new[] { "L", "R" })
            {
                string boneSide = (controlSide == "R") == leftIsPositive ? "_l" : "_r";
                string arm = "Torso/" + controlSide + "Arm";
                string leg = controlSide + "Leg";
                Map(arm, "upperarm" + boneSide, "Elbow", "lowerarm" + boneSide);
                Map(arm + "/Elbow", "lowerarm" + boneSide, "Wrist pivot", "hand" + boneSide);
                Map(leg, "thigh" + boneSide, "Knee", "calf" + boneSide);
                Map(leg + "/Knee", "calf" + boneSide, "Ankle pivot", "foot" + boneSide);
                if (controlSide != "R" || !actor.injuryContact) continue;
                actor.upperArm = Skin("upperarm" + boneSide);
                actor.forearm = Skin("lowerarm" + boneSide);
                actor.wrist = Skin("hand" + boneSide);
                Vector3 mark = actor.room == 5 ? HandCentre(actor) - rig.forward * .02f :
                    Vector3.Lerp(actor.forearm.position, actor.wrist.position, .46f) - rig.forward * .044f;
                actor.injuryContact.SetParent(actor.forearm, true);
                actor.injuryContact.SetPositionAndRotation(mark, rig.rotation * Quaternion.Euler(0, 0, 90));
                if (actor.room == 0) WearJewelry(actor, body, Skin("ring_01" + boneSide), Skin("ring_02" + boneSide));
            }
            follower.joints = joints.ToArray();
            if (actor.room == 6)
            {
                // Outer mid-thigh of the casualty's right leg, on the trouser surface, following the thigh bone.
                string boneSide = leftIsPositive ? "_l" : "_r";
                var thigh = Skin("thigh" + boneSide);
                var calf = Skin("calf" + boneSide);
                var otherThigh = Skin("thigh" + (boneSide == "_r" ? "_l" : "_r"));
                Vector3 mid = Vector3.Lerp(thigh.position, calf.position, .45f);
                Vector3 outward = Vector3.ProjectOnPlane(thigh.position - otherThigh.position, (calf.position - thigh.position).normalized).normalized;
                actor.thighContact = Node(thigh, "Outer mid-thigh injection site", Vector3.zero);
                actor.thighContact.position = mid + outward * .085f;
                actor.thighContact.rotation = Quaternion.LookRotation(calf.position - thigh.position, outward);
            }
            Require(body && outfit, "skinned casualty materials " + index);
            BindAnatomy(actor, body, leftShoulder, Skin("upperarm_r"), outfit);
            if (index == 2) ChokingHands(actor);
        }

        static Vector3 HandCentre(CasualtyActor actor) =>
            actor.wrist.position + (actor.wrist.position - actor.forearm.position).normalized * .055f;

        static void SetSternum(CasualtyActor actor, Transform room, Vector3 position, int index)
        {
            actor.sternum = Node(room, "Lower sternum placement target", position + Spot(0, .18f, 1.13f));
            actor.treatmentView.localPosition = actor.sternum.localPosition + Spot(.77f, .90f, -.23f);
            var outline = actor.placementOutline = Node(actor.sternum, "Assisted placement outline", Spot(0, .013f, 0));
            Material highlight = Mat("Treatment guide", 0x42ddcc, 0, "Unlit/Color");
            foreach (int side in new[] { -1, 1 })
            {
                Box(outline, "Short bracket", side * .072f, 0, 0, .009f, .008f, .135f, highlight);
                Box(outline, "Long bracket", 0, 0, side * .069f, .143f, .008f, .009f, highlight);
            }
            outline.gameObject.SetActive(false);
            var hands = actor.rescuerHands = Node(actor.sternum, "Stacked responder hands", Spot(0, .023f, 0));
            CompressionHands(hands, .023f);
            hands.gameObject.SetActive(false);
        }

        static Material Fluid(string name, int color, float alpha, bool particle)
        {
            var material = Mat(name, color, 0, "FirstResponse/Training Fluid");
            Color tint = Color32From(color);
            tint.a = alpha;
            material.color = tint;
            if (particle) material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FirstResponse/Art/Surfaces/FluidMask.png");
            EditorUtility.SetDirty(material);
            return material;
        }

        static ParticleSystem TreatmentParticles(Transform parent, string name, float size, float lifetime, Material mat, float rate)
        {
            var particles = Node(parent, name, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSpeed = .15f;
            main.startSize = size;
            main.gravityModifier = .53f;
            var emission = particles.emission;
            emission.rateOverTime = rate;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .009f;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return particles;
        }

        static Transform AddPad(Transform torso, string name, Vector3 position)
        {
            var t = Node(torso, name, position);
            Box(t, "Adhesive pad", 0, 0, 0, .12f, .14f, .017f, paper);
            Box(t, "Pad electrode marking", 0, 0, -.011f, .067f, .033f, .007f, teal);
            t.gameObject.SetActive(false);
            return t;
        }

        static Transform EllipsoidTransform(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
            => Shape(parent, name, pos, scale, material, PrimitiveType.Sphere);
        static void Ellipsoid(Transform parent, string name, Vector3 pos, Vector3 scale, Material material)
            => EllipsoidTransform(parent, name, pos, scale, material);

        static RuntimeAnimatorController BuildAnimator()
        {
            string path = Generated + "/Casualty.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
            foreach (var child in machine.states) machine.RemoveState(child.state);
            while (controller.parameters.Length > 0) controller.RemoveParameter(0);
            controller.AddParameter("Pose", AnimatorControllerParameterType.Int);
            controller.AddParameter("Distress", AnimatorControllerParameterType.Float);
            controller.AddParameter("Intervention", AnimatorControllerParameterType.Trigger);
            foreach (CasualtyPose pose in Enum.GetValues(typeof(CasualtyPose)))
            {
                var state = machine.AddState(pose.ToString());
                state.motion = SaveMotion(pose, false);
                var entry = machine.AddAnyStateTransition(state);
                entry.canTransitionToSelf = false;
                entry.duration = .21f;
                entry.hasExitTime = false;
                entry.AddCondition(AnimatorConditionMode.Equals, (int)pose, "Pose");
                if (pose == CasualtyPose.Alert) machine.defaultState = state;
                if (pose != CasualtyPose.Arrest && pose != CasualtyPose.Choking) continue;

                var gesture = machine.AddState(pose + " intervention");
                gesture.motion = SaveMotion(pose, true);
                var impact = state.AddTransition(gesture);
                impact.hasExitTime = false;
                impact.duration = .025f;
                impact.AddCondition(AnimatorConditionMode.If, 0, "Intervention");
                // Explicit transitions avoid Any State interrupting an intervention immediately.
                machine.RemoveAnyStateTransition(entry);
                foreach (var other in machine.states)
                {
                    if (other.state == state || other.state == gesture) continue;
                    var enter = other.state.AddTransition(state);
                    enter.duration = .15f;
                    enter.hasExitTime = false;
                    enter.AddCondition(AnimatorConditionMode.Equals, (int)pose, "Pose");
                }
                var reset = gesture.AddTransition(state);
                reset.hasExitTime = true;
                reset.exitTime = .92f;
                reset.duration = .055f;
            }
            // Add transitions to interactive base states from states authored after them.
            var all = machine.states;
            foreach (var child in all)
            {
                foreach (CasualtyPose pose in new[] { CasualtyPose.Choking, CasualtyPose.Arrest })
                {
                    string name = pose.ToString();
                    if (child.state.name.StartsWith(name, StringComparison.Ordinal)) continue;
                    var dest = Array.Find(all, item => item.state.name == name).state;
                    if (Array.Exists(child.state.transitions, transition => transition.destinationState == dest)) continue;
                    var enter = child.state.AddTransition(dest);
                    enter.duration = .15f;
                    enter.hasExitTime = false;
                    enter.AddCondition(AnimatorConditionMode.Equals, (int)pose, "Pose");
                }
            }
            return controller;
        }

        static AnimationClip SaveMotion(CasualtyPose pose, bool gesture)
        {
            string name = pose + (gesture ? " action" : " loop");
            string path = Generated + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                clip = new AnimationClip { name = name, frameRate = 30 };
                AssetDatabase.CreateAsset(clip, path);
            }
            float duration = gesture ? .32f : pose is CasualtyPose.Breathing or CasualtyPose.Recovery ? 3.5f :
                pose == CasualtyPose.Wheeze ? 1.1f : 1.65f;
            bool lying = pose is CasualtyPose.Arrest or CasualtyPose.Breathing or CasualtyPose.Recovery;
            bool side = pose == CasualtyPose.Recovery;
            bool injured = pose is CasualtyPose.Burn or CasualtyPose.Bleeding;
            bool choke = pose == CasualtyPose.Choking;
            bool treat = pose == CasualtyPose.Treatment;
            // Anaphylaxis: leaning forward with a hand at the chest and throat, breathing fast; then sat on the floor, legs out.
            bool wheeze = pose == CasualtyPose.Wheeze;
            bool seated = pose == CasualtyPose.Seated;
            float breath = pose is CasualtyPose.Breathing or CasualtyPose.Recovery ? 1.7f : wheeze ? 3.6f : seated ? 2.2f : lying ? 0f : 2.4f;
            var body = Quaternion.AngleAxis(lying ? 90 : 0, Vector3.right);
            if (side) body = Quaternion.AngleAxis(-68, Vector3.forward) * body;
            euler(clip, "Rig", body.eulerAngles, 0, duration);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Rig", typeof(Transform), "m_LocalPosition.y"),
                AnimationCurve.Constant(0, duration, side ? .03f : 0));
            euler(clip, "Rig/Torso", new Vector3(choke ? -9 : wheeze ? -14 : seated ? 3 : injured ? -5 : 0, 0, injured ? 5 : 0),
                gesture ? (choke ? -12 : 7) : breath, duration);
            euler(clip, "Rig/Torso/Head", new Vector3(choke ? -12 : wheeze ? 6 : seated ? 2 : injured ? -13 : 1, side ? -16 : 0, injured ? -7 : 0), lying ? 0 : 2, duration);
            // Arm and elbow angles per pose. Hands must rest against the body, never inside it.
            Vector3 lArm = new(3, -4, -8), rArm = new(3, 5, 8), lElbow = new(8, 8, 0), rElbow = new(8, 0, 0);
            if (injured) { lArm = new(33, -4, -8); rArm = new(47, 5, 8); lElbow = new(98, 34, 0); rElbow = new(82, -23, 0); }
            else if (choke) { lArm = new(14, -49.2f, -37); rArm = new(22, 53.3f, 40.3f); lElbow = new(136, 0, 0); rElbow = new(139, 0, 0); }
            else if (wheeze) { lArm = new(-.9f, -41.4f, -34.1f); rArm = new(12, 5, 14); lElbow = new(132.5f, 0, 0); rElbow = new(28, 0, 0); }
            else if (side) { lArm = new(45, -75.7f, -51.7f); rArm = new(63.8f, -32.7f, -24); lElbow = new(115, 0, 0); rElbow = new(115.6f, 0, 0); }
            else if (lying) { lArm = new(-6, -4, -14); rArm = new(-6, 5, 12); lElbow = rElbow = Vector3.zero; }
            else if (treat) { lArm = new(8, -4, -10); rArm = new(66, 5, 8); lElbow = new(14, 8, 0); rElbow = new(15, 0, 0); }
            else if (seated) { lArm = new(24, -4, -12); rArm = new(22, 5, 12); lElbow = new(38, 8, 0); rElbow = new(36, 0, 0); }
            euler(clip, "Rig/Torso/LArm", lArm, 0, duration);
            euler(clip, "Rig/Torso/RArm", rArm, 0, duration);
            euler(clip, "Rig/Torso/LArm/Elbow", lElbow, choke ? 2 : 0, duration);
            euler(clip, "Rig/Torso/RArm/Elbow", rElbow, choke ? 2 : 0, duration);
            euler(clip, "Rig/LLeg", new Vector3(side ? 42 : seated ? 86 : 0, 0, seated ? -6 : -3), 0, duration);
            euler(clip, "Rig/RLeg", new Vector3(side ? -18 : seated ? 82 : 0, 0, seated ? 6 : 3), 0, duration);
            euler(clip, "Rig/LLeg/Knee", new Vector3(side ? -56 : seated ? -14 : 0, 0, 0), 0, duration);
            euler(clip, "Rig/RLeg/Knee", new Vector3(seated ? -22 : 0, 0, 0), 0, duration);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = !gesture;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static void euler(AnimationClip clip, string path, Vector3 value, float pulse, float duration)
        {
            string[] channels = { "x", "y", "z" };
            for (int i = 0; i < 3; i++)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw." + channels[i]),
                    new AnimationCurve(new Keyframe(0, value[i]),
                        new Keyframe(duration / 2, value[i] + (i == 0 ? pulse : 0)),
                        new Keyframe(duration, value[i])));
        }
    }
}
