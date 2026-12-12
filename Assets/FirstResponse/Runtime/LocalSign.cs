using UnityEngine;

namespace FirstResponse
{
    public sealed class LocalSign : MonoBehaviour
    {
        public string key;
        public int room = -1;
        public bool showStatus;
        public bool showCount;
        public Renderer surface;

        public string Content(Localization text, TrainingProgress progress)
        {
            string value = text.Get(key);
            if (showCount)
                value += "\n" + text.Get("completed") + "  " + System.Array.FindAll(progress.finished, finished => finished).Length + "/" + TrainingProgress.RoomCount;
            if (showStatus)
                value += "\n" + text.Get(progress.finished[room] ? "completed" : progress.Unlocked(room) ? "available" : "locked");
            return value;
        }
    }
}
