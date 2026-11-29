using System;
using System.IO;
using UnityEngine;

namespace FirstResponse
{
    [Serializable]
    public sealed class TrainingProgress
    {
        public string language = "";
        public TrainingDifficulty difficulty;
        public float volume = .8f;
        public float sensitivity = 2.2f;
        public bool[] finished = new bool[5];
        public int[] best = new int[5];
        public int[] attempts = new int[5];
        public int[] correct = new int[5];
        public int[] mistakes = new int[5];
        public string[] actions = new string[5];

        public bool Unlocked(int room) => room >= 0 && room < 5 && (room == 0 || finished[room - 1]);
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
                        Array.Resize(ref data.finished, 5);
                        Array.Resize(ref data.best, 5);
                        Array.Resize(ref data.attempts, 5);
                        Array.Resize(ref data.correct, 5);
                        Array.Resize(ref data.mistakes, 5);
                        Array.Resize(ref data.actions, 5);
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
