using UnityEngine;

namespace FirstResponse
{
    // A responder's hand model: bare skin, or blue nitrile once gloves are on.
    public sealed class HandSkin : MonoBehaviour
    {
        public Renderer[] renderers;
        public int slot;
        public Material bare, glove;
        int worn = -1;

        public void Wear(bool gloves)
        {
            int state = gloves ? 1 : 0;
            if (state == worn) return;
            worn = state;
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                if (slot >= materials.Length) continue;
                materials[slot] = gloves ? glove : bare;
                renderer.sharedMaterials = materials;
            }
        }
    }
}
