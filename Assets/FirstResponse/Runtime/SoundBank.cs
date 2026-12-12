using System;
using UnityEngine;

namespace FirstResponse
{
    public static class SoundBank
    {
        static readonly AudioClip[] Clips = new AudioClip[9];

        static readonly AudioClip[] Airway = new AudioClip[2];

        static readonly System.Collections.Generic.Dictionary<string, AudioClip> Recorded = new();

        // CC0 field recordings in Resources (see ASSET_CREDITS.md), loaded once.
        public static AudioClip Load(string name)
        {
            if (Recorded.TryGetValue(name, out var clip) && clip) return clip;
            return Recorded[name] = Resources.Load<AudioClip>(name);
        }

        public static AudioClip Breathing(bool normal)
        {
            int index = normal ? 0 : 1;
            if (Airway[index]) return Airway[index];
            return Airway[index] = Resources.Load<AudioClip>(normal ? "RegularAirway" : "AgonalAirway");
        }

        public static AudioClip Get(int index)
        {
            if (Clips[index]) return Clips[index];
            if (index == 0 || index == 3 || index == 5)
                return Clips[index] = Resources.Load<AudioClip>(index == 0 ? "DoorHinge" : index == 3 ? "TapWater" : "Cough");
            const int sampleRate = 22050;
            if (index >= 7) return Clips[index] = Tone(index == 7, sampleRate);
            float duration = index == 3 || index == 6 ? 2f : index == 0 ? .46f : .19f;
            var samples = new float[(int)(sampleRate * duration)];
            var noise = new System.Random(991 + index);
            double smooth = 0;
            float hz = new[] { 115, 620, 870, 70, 1050, 160, 55 }[index];
            for (var i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                double random = noise.NextDouble() * 2 - 1;
                smooth = .88 * smooth + .12 * random;
                double gain = index == 3 || index == 6 ? Math.Pow(Math.Sin(Math.PI * time / duration), .15) : Math.Exp(-time * 15) * Math.Min(time * 600, 1);
                double tone = Math.Sin(Math.PI * 2 * hz * time);
                samples[i] = (float)(gain * (index == 3 ? (smooth + .23 * random) * .36 : index == 6 ? (smooth + .07 * tone) * .13 : (tone + smooth * .6) * .24));
            }
            var clip = AudioClip.Create("Training cue " + index, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return Clips[index] = clip;
        }

        // 7: rising two-note confirmation when an objective completes. 8: soft low caution.
        static AudioClip Tone(bool success, int sampleRate)
        {
            float duration = success ? .34f : .22f;
            var samples = new float[(int)(sampleRate * duration)];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                float hz = success ? (time < .13f ? 660 : 880) : 196;
                float local = success && time >= .13f ? time - .13f : time;
                double envelope = Math.Min(local * 400, 1) * Math.Exp(-local * (success ? 11 : 16));
                samples[i] = (float)(envelope * (Math.Sin(Math.PI * 2 * hz * time) + .25 * Math.Sin(Math.PI * 4 * hz * time)) * .22);
            }
            var clip = AudioClip.Create(success ? "Objective confirmation" : "Caution cue", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
