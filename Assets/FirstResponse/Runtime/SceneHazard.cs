using UnityEngine;

namespace FirstResponse
{
    public sealed class SceneHazard : MonoBehaviour
    {
        public Transform prop;
        public Transform clearedPosition;
        public GameObject warning;
        Vector3 start;
        Quaternion rotation;
        bool cleared;
        Collider contact;

        void Awake()
        {
            contact = GetComponent<Collider>();
            if (!prop) return;
            start = prop.localPosition;
            rotation = prop.localRotation;
        }

        public bool Clear()
        {
            if (cleared) return false;
            cleared = true;
            contact.enabled = false;
            if (prop && clearedPosition) prop.SetPositionAndRotation(clearedPosition.position, clearedPosition.rotation);
            if (warning) warning.SetActive(false);
            return true;
        }

        public void ResetHazard()
        {
            cleared = false;
            contact.enabled = true;
            if (prop) { prop.localPosition = start; prop.localRotation = rotation; }
            if (warning) warning.SetActive(true);
        }
    }
}
