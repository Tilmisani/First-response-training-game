using System;
using UnityEngine;

namespace FirstResponse
{
    public static class SoundBank
    {
        static readonly AudioClip[] Clips = new AudioClip[7];

        static readonly AudioClip[] Airway = new AudioClip[2];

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
    }
}
