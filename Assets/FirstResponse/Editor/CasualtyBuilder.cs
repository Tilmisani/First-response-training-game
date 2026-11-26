using System;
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
            if (index == 0) actor.coolingAngle = -50;
            var rig = Node(person, "Rig", Vector3.zero);
            actor.rig = rig;
            var skin = Mat("Skin " + index, new[] { 0xd49d75, 0x935f46, 0xbc815b, 0xa47053, 0xc8936a }[index]);
            var shirt = Mat("Casualty shirt " + index, new[] { 0xb9a982, 0x3c6d80, 0xad6e70, 0x8b8eaa, 0x586977 }[index]);
            var pants = Mat("Casualty trousers " + index, new[] { 0x485259, 0x637073, 0x374d55, 0x51615b, 0x3a424c }[index]);
            var hair = Mat("Casualty hair " + index, new[] { 0x302629, 0x241f1e, 0x382920, 0x322d26, 0x242427 }[index]);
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
                if (index < 3)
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
                Ellipsoid(elbow, "Hand", Spot(0, -.26f, 0), Size(.085f, .135f, .09f), skin);
                if (s > 0 && index < 2)
                {
                    Ellipsoid(elbow, "Injury cue", Spot(0, -.115f, -.048f), Size(.067f, .11f, .022f), ruby);
                    actor.dressing = EllipsoidTransform(elbow, "Applied dressing", Spot(0, -.115f, -.029f), Size(.113f, .135f, .105f), paper);
                    actor.dressing.gameObject.SetActive(false);
                }
                var hip = Node(rig, side + "Leg", Spot(.108f * s, .89f, 0));
                Ellipsoid(hip, "Trouser thigh", Spot(0, -.20f, 0), Size(.184f, .515f, .188f), pants);
                var knee = Node(hip, "Knee", Spot(0, -.44f, 0));
                Ellipsoid(knee, "Knee fabric", Spot(0, -.012f, .003f), Size(.145f, .17f, .152f), pants);
                Ellipsoid(knee, "Trouser calf", Spot(0, -.20f, .01f), Size(.140f, .457f, .146f), pants);
                Ellipsoid(knee, "Shoe", Spot(0, -.405f, -.067f), Size(.149f, .113f, .266f), dark);
            }

            if (index == 4)
            {
                actor.padRight = AddPad(torso, "Upper right AED pad", Spot(-.124f, .295f, -.115f));
                actor.padLeft = AddPad(torso, "Lower left AED pad", Spot(.144f, .102f, -.090f));
            }
            if (index >= 3) rig.localRotation = Quaternion.Euler(90, 0, 0);
            else if (index == 1) rig.localRotation = Quaternion.Euler(0, -6, 0);
            var initial = (CasualtyPose)(index + 1);
            actor.animator.SetInteger("Pose", (int)initial);
            return actor;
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
            float duration = gesture ? .32f : pose is CasualtyPose.Breathing or CasualtyPose.Recovery ? 3.5f : 1.65f;
            bool lying = pose is CasualtyPose.Arrest or CasualtyPose.Breathing or CasualtyPose.Recovery;
            bool side = pose == CasualtyPose.Recovery;
            bool injured = pose is CasualtyPose.Burn or CasualtyPose.Bleeding;
            bool choke = pose == CasualtyPose.Choking;
            bool treat = pose == CasualtyPose.Treatment;
            float breath = pose is CasualtyPose.Breathing or CasualtyPose.Recovery ? 1.7f : lying ? 0f : 2.4f;
            var body = Quaternion.AngleAxis(lying ? 90 : 0, Vector3.right);
            if (side) body = Quaternion.AngleAxis(-68, Vector3.forward) * body;
            euler(clip, "Rig", body.eulerAngles, 0, duration);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Rig", typeof(Transform), "m_LocalPosition.y"),
                AnimationCurve.Constant(0, duration, side ? .03f : 0));
            euler(clip, "Rig/Torso", new Vector3(choke ? -9 : injured ? -5 : 0, 0, injured ? 5 : 0),
                gesture ? (choke ? -12 : 7) : breath, duration);
            euler(clip, "Rig/Torso/Head", new Vector3(choke ? -12 : injured ? -13 : 1, side ? -16 : 0, injured ? -7 : 0), lying ? 0 : 2, duration);
            euler(clip, "Rig/Torso/LArm", new Vector3(choke ? 48 : injured ? 33 : treat ? 55 : side ? 39 : 3, -4, side ? 39 : -8), 0, duration);
            euler(clip, "Rig/Torso/RArm", new Vector3(choke ? 55 : injured ? 47 : treat ? 66 : side ? 24 : 3, 5, side ? -28 : 8), 0, duration);
            euler(clip, "Rig/Torso/LArm/Elbow", new Vector3(choke ? 119 : injured ? 98 : treat ? 11 : side ? 72 : 8, injured ? 34 : 8, 0), choke ? 6 : 0, duration);
            euler(clip, "Rig/Torso/RArm/Elbow", new Vector3(choke ? 111 : injured ? 82 : treat ? 15 : side ? 54 : 8, injured ? -23 : 0, 0), choke ? 5 : 0, duration);
            euler(clip, "Rig/LLeg", new Vector3(side ? 42 : 0, 0, -3), 0, duration);
            euler(clip, "Rig/RLeg", new Vector3(side ? -18 : 0, 0, 3), 0, duration);
            euler(clip, "Rig/LLeg/Knee", new Vector3(side ? -56 : 0, 0, 0), 0, duration);
            euler(clip, "Rig/RLeg/Knee", Vector3.zero, 0, duration);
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
