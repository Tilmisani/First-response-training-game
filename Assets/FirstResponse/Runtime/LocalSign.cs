using UnityEngine;

namespace FirstResponse
{
    [RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
    public sealed class LocalSign : MonoBehaviour
    {
        public string key;
        public int room = -1;
        public bool showStatus;
        public bool showCount;

        public void Refresh(Localization text, TrainingProgress progress, Font font)
        {
            var mesh = GetComponent<TextMesh>();
            mesh.font = font;
            GetComponent<MeshRenderer>().sharedMaterial = font.material;
            mesh.text = text.Visual(text.Get(key));
            if (showCount)
                mesh.text += "\n" + text.Visual(text.Get("completed") + "   " + System.Array.FindAll(progress.finished, value => value).Length + "/5");
            if (showStatus)
                mesh.text += "\n" + text.Visual(text.Get(progress.finished[room] ? "completed" : progress.Unlocked(room) ? "available" : "locked"));
        }
    }
}
