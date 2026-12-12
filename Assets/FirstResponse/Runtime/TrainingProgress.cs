using System;
using System.IO;
using UnityEngine;

namespace FirstResponse
{
    [Serializable]
    public sealed class TrainingProgress
    {
        public string language = "";
        public float volume = .8f;
        public float sensitivity = 2.2f;
        // Seven rooms since the electric shock and anaphylaxis cases were added; saves from the
        // five-room release are extended on load, keeping every earlier result.
        public const int RoomCount = 7;
        public bool[] finished = new bool[RoomCount];
        public int[] best = new int[RoomCount];
        public int[] attempts = new int[RoomCount];
        public int[] correct = new int[RoomCount];
        public int[] mistakes = new int[RoomCount];
        public string[] actions = new string[RoomCount];

        public bool Unlocked(int room) => room >= 0 && room < RoomCount && (room == 0 || finished[room - 1]);
        public bool Complete => Array.TrueForAll(finished, value => value);
        static string Pathname
        {
            get
            {
                string[] args = Environment.GetCommandLineArgs();
                int profile = Array.IndexOf(args, "-fr-profile");
                string isolated = profile >= 0 && profile + 1 < args.Length ? Path.GetFullPath(args[profile + 1]) : null;
                return Path.Combine(StandaloneVerification.OutputDirectory ?? isolated ?? Application.persistentDataPath, "training.json");
            }
        }

        public static TrainingProgress Load()
        {
            try
            {
                if (File.Exists(Pathname))
                {
                    var data = JsonUtility.FromJson<TrainingProgress>(File.ReadAllText(Pathname));
                    if (data != null)
                    {
                        Array.Resize(ref data.finished, RoomCount);
                        Array.Resize(ref data.best, RoomCount);
                        Array.Resize(ref data.attempts, RoomCount);
                        Array.Resize(ref data.correct, RoomCount);
                        Array.Resize(ref data.mistakes, RoomCount);
                        Array.Resize(ref data.actions, RoomCount);
                        return data;
                    }
                }
            }
            catch (Exception error) { Debug.LogWarning(error.Message); }
            return new TrainingProgress();
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Pathname));
                string temporary = Pathname + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(this, true));
                if (File.Exists(Pathname)) File.Replace(temporary, Pathname, null);
                else File.Move(temporary, Pathname);
            }
            catch (Exception error) { Debug.LogWarning(error.Message); }
        }

        public void Record(int room, Attempt attempt)
        {
            finished[room] = true;
            best[room] = Math.Max(best[room], attempt.Score);
            attempts[room]++;
            correct[room] = attempt.Actions.Count;
            mistakes[room] = attempt.Mistakes;
            actions[room] = string.Join(",", attempt.Actions);
            Save();
        }
    }
}
