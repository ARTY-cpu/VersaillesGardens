using UnityEngine;

namespace Versailles
{
    /// <summary>
    /// All sounds in the project are synthesised at runtime (no third-party audio):
    /// a looping water/splash noise, a valve ratchet and a small success chime.
    /// </summary>
    public static class ProceduralAudio
    {
        const int Rate = 44100;
        static AudioClip water, ratchet, chime, bigChime;

        public static AudioClip Water => water ? water : (water = MakeWater());
        public static AudioClip Ratchet => ratchet ? ratchet : (ratchet = MakeRatchet());
        public static AudioClip Chime => chime ? chime : (chime = MakeChime(new[] { 659.25f, 783.99f, 1046.5f }, 0.12f));
        public static AudioClip BigChime => bigChime ? bigChime : (bigChime = MakeChime(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f, 1568f }, 0.14f));

        static AudioClip MakeWater()
        {
            int len = Rate * 3;
            var data = new float[len];
            var rng = new System.Random(7);
            float lp1 = 0, lp2 = 0, hpPrev = 0, hpOut = 0;
            for (int i = 0; i < len; i++)
            {
                float white = (float)(rng.NextDouble() * 2 - 1);
                // soft band-pass noise = rushing water
                lp1 += 0.25f * (white - lp1);
                lp2 += 0.25f * (lp1 - lp2);
                hpOut = 0.97f * (hpOut + lp2 - hpPrev);
                hpPrev = lp2;
                // random bubbling amplitude
                float mod = 0.75f + 0.25f * Mathf.Sin(i * 0.0021f) * Mathf.Sin(i * 0.00037f + 1.3f);
                data[i] = hpOut * 1.6f * mod;
            }
            // cross-fade the end into the start so the loop is seamless
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[i] = data[i] * t + data[len - fade + i] * (1 - t);
            }
            var trimmed = new float[len - fade];
            System.Array.Copy(data, trimmed, trimmed.Length);
            var clip = AudioClip.Create("Water (procedural)", trimmed.Length, 1, Rate, false);
            clip.SetData(trimmed, 0);
            return clip;
        }

        static AudioClip MakeRatchet()
        {
            int len = (int)(Rate * 1.2f);
            var data = new float[len];
            var rng = new System.Random(3);
            int clicks = 14;
            for (int c = 0; c < clicks; c++)
            {
                int start = (int)(c / (float)clicks * len * 0.95f);
                int clen = Rate / 60;
                float pitch = 900 + c * 25;
                for (int i = 0; i < clen && start + i < len; i++)
                {
                    float env = Mathf.Exp(-i / (clen * 0.18f));
                    float n = (float)(rng.NextDouble() * 2 - 1);
                    data[start + i] += env * (0.55f * Mathf.Sin(2 * Mathf.PI * pitch * i / Rate) + 0.45f * n) * 0.6f;
                }
            }
            var clip = AudioClip.Create("Valve ratchet (procedural)", len, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip MakeChime(float[] notes, float step)
        {
            float dur = step * notes.Length + 1.2f;
            int len = (int)(Rate * dur);
            var data = new float[len];
            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(n * step * Rate);
                for (int i = start; i < len; i++)
                {
                    float t = (i - start) / (float)Rate;
                    float env = Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t * 200);
                    float f = notes[n];
                    data[i] += env * 0.22f * (Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * f * t));
                }
            }
            var clip = AudioClip.Create("Chime (procedural)", len, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
