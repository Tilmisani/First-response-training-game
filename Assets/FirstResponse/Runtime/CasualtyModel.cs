using UnityEngine;

namespace FirstResponse
{
    // The authored Animator drives an anatomical control rig. Imported skin bones
    // follow its orientation and limb directions so gameplay anchors remain stable.
    public sealed class CasualtyModel : MonoBehaviour
    {
        [System.Serializable]
        public struct Joint
        {
            public Transform control;
            public Transform skin;
            public Transform controlTip;
            public Transform skinTip;
            public Quaternion restControl;
            public Quaternion restSkin;
            public Vector3 bindDirection;
        }

        public Transform space;
        public Joint[] joints;

        public void Apply()
        {
            Quaternion inverse = Quaternion.Inverse(space.rotation);
            foreach (var joint in joints)
            {
                if (!joint.control || !joint.skin) continue;
                if (joint.controlTip && joint.skinTip)
                {
                    Vector3 wanted = joint.controlTip.position - joint.control.position;
                    joint.skin.rotation = space.rotation * joint.restSkin;
                    Vector3 bind = space.rotation * joint.bindDirection;
                    joint.skin.rotation = Quaternion.FromToRotation(bind, wanted) * joint.skin.rotation;
                }
                else
                {
                    Quaternion delta = inverse * joint.control.rotation * Quaternion.Inverse(joint.restControl);
                    joint.skin.rotation = space.rotation * delta * joint.restSkin;
                }
            }
        }
    }
}
