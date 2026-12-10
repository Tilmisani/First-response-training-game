using UnityEngine;

namespace FirstResponse
{
    // Mains supply in the electric shock room: the consumer-unit main switch, the faulty
    // appliance's lit indicators, its hum and the occasional arc at the damaged lead.
    public sealed class PowerIsolation : MonoBehaviour
    {
        public Transform mainSwitch;
        public Renderer[] indicators;
        public AudioSource hum;
        public ParticleSystem arc;
        public AudioSource crackle;
        public bool Live { get; private set; } = true;
        float nextArc;
        static AudioClip humClip, crackleClip;

        public void SetLive(bool live)
        {
            Live = live;
            if (mainSwitch) mainSwitch.localRotation = Quaternion.Euler(live ? -28 : 28, 0, 0);
            foreach (var light in indicators) if (light) light.enabled = live;
            if (hum)
            {
                hum.clip = humClip ??= SoundBank.Load("MainsHum") ?? Hum();
                hum.loop = true;
                if (live && !hum.isPlaying) hum.Play();
                if (!live) hum.Stop();
            }
            if (!live && arc) arc.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            nextArc = Time.time + 1.2f;
        }

        void Update()
        {
            if (!Live || !arc || Time.time < nextArc) return;
            nextArc = Time.time + Random.Range(1.6f, 3.4f);
            arc.Emit(Random.Range(9, 18));
            if (crackle) crackle.PlayOneShot(crackleClip ??= SoundBank.Load("ElectricCrackle") ?? Crackle(), .55f);
        }

        // 60 Hz mains hum with its harmonics, as a faulty appliance would buzz.
        static AudioClip Hum()
        {
            const int rate = 22050;
            var data = new float[rate];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                data[i] = .16f * Mathf.Sin(2 * Mathf.PI * 120 * t) + .07f * Mathf.Sin(2 * Mathf.PI * 240 * t) +
                          .04f * Mathf.Sin(2 * Mathf.PI * 360 * t) + .02f * Mathf.Sin(2 * Mathf.PI * 60 * t);
            }
            var clip = AudioClip.Create("Mains hum", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // A short burst of sharp clicks: an arcing contact.
        static AudioClip Crackle()
        {
            const int rate = 22050;
            var data = new float[rate / 3];
            var random = new System.Random(17);
            float level = 0;
            for (int i = 0; i < data.Length; i++)
            {
                if (random.NextDouble() < .006) level = .9f;
                level *= .992f;
                data[i] = (float)(random.NextDouble() * 2 - 1) * level * (1 - i / (float)data.Length);
            }
            var clip = AudioClip.Create("Electrical arc", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
