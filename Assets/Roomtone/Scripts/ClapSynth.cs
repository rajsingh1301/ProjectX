using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roomtone
{
    /// <summary>
    /// Renders a hand clap as heard from the listening seat: the direct sound, each first
    /// reflection at its real delay and level, then a diffuse tail that decays at the room's
    /// RT60. Treated reflections are attenuated, so the user hears the difference panels make.
    /// </summary>
    public static class ClapSynth
    {
        const int SampleRate = 48000;

        public static AudioClip Render(List<SoundPath> paths, float treatedEnergy,
            Func<SoundPath, bool> isTreatable, float rt60)
        {
            float lengthSeconds = Mathf.Clamp(rt60 * 1.3f + 0.1f, 0.3f, 4f);
            int samples = Mathf.CeilToInt(lengthSeconds * SampleRate);
            var data = new float[samples];
            var rng = new System.Random(1234);

            // Direct sound and first reflections, one short noise burst each.
            foreach (var p in paths)
            {
                float gainDb = p.LevelDb;
                float gain = Mathf.Pow(10f, gainDb / 20f);
                if (p.SurfaceIndex >= 0)
                {
                    gain *= 0.8f; // typical wall reflection coefficient (pressure)
                    if (isTreatable(p)) gain *= Mathf.Sqrt(treatedEnergy);
                }
                gain *= 0.5f; // two speakers share the headroom
                int start = Mathf.RoundToInt(p.DelayMs / 1000f * SampleRate);
                AddBurst(data, start, gain, rng);
            }

            // Diffuse reverberant tail from 20 ms on: -60 dB after RT60 seconds.
            int tailStart = Mathf.RoundToInt(0.02f * SampleRate);
            float decay = 6.91f / Mathf.Max(0.05f, rt60);
            for (int i = tailStart; i < samples; i++)
            {
                float t = (i - tailStart) / (float)SampleRate;
                float env = 0.12f * Mathf.Exp(-decay * t);
                data[i] += env * (float)(rng.NextDouble() * 2.0 - 1.0);
            }

            float peak = 0f;
            for (int i = 0; i < samples; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            if (peak > 0.95f)
                for (int i = 0; i < samples; i++) data[i] *= 0.95f / peak;

            var clip = AudioClip.Create("Roomtone clap", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void AddBurst(float[] data, int start, float gain, System.Random rng)
        {
            int length = SampleRate / 200; // 5 ms
            for (int k = 0; k < length; k++)
            {
                int i = start + k;
                if (i < 0 || i >= data.Length) continue;
                float env = Mathf.Exp(-k / (length * 0.25f));
                data[i] += gain * env * (float)(rng.NextDouble() * 2.0 - 1.0);
            }
        }
    }
}
