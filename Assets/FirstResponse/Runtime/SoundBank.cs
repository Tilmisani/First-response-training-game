using System;
using UnityEngine;

namespace FirstResponse
{
    public static class SoundBank
    {
        static readonly AudioClip[] Clips = new AudioClip[11];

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
            if (index >= 9) return Clips[index] = index == 9 ? Step(sampleRate) : Siren(sampleRate);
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

        // 9: a soft, muffled footfall.
        static AudioClip Step(int sampleRate)
        {
            var samples = new float[(int)(sampleRate * .14f)];
            var noise = new System.Random(17);
            double smooth = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                smooth = .93 * smooth + .07 * (noise.NextDouble() * 2 - 1);
                samples[i] = (float)(smooth * Math.Exp(-time * 38) * Math.Min(time * 500, 1) * 1.6);
            }
            var clip = AudioClip.Create("Footstep", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // 10: an ambulance arriving at handover, two tones fading in and out over three seconds.
        static AudioClip Siren(int sampleRate)
        {
            var samples = new float[sampleRate * 3];
            double phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                phase += Math.PI * 2 * (time % 1f < .5f ? 660 : 880) / sampleRate;
                samples[i] = (float)(Math.Sin(phase) * Math.Sin(Math.PI * time / 3) * .18);
            }
            var clip = AudioClip.Create("Arrival siren", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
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
