using System;
using UnityEngine;

namespace NutCrown.Audio
{
    /// <summary>
    /// Synthesizes every sound effect and the background music loop at startup.
    /// All audio is generated from simple waveforms in code, so it is 100% original and
    /// needs no licensing. 22.05 kHz mono keeps memory small on mobile.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 22050;

        private static float Note(int semitonesFromA4) => 440f * Mathf.Pow(2f, semitonesFromA4 / 12f);

        private static AudioClip Make(string name, float seconds, Func<float, float> synth)
        {
            int length = Mathf.Max(1, Mathf.CeilToInt(seconds * SampleRate));
            var data = new float[length];
            float peak = 0.0001f;
            for (int i = 0; i < length; i++)
            {
                data[i] = synth(i / (float)SampleRate);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }
            // Normalize to a consistent loudness and fade the last few ms to avoid clicks.
            float gain = 0.8f / peak;
            int fade = Mathf.Min(length, SampleRate / 200);
            for (int i = 0; i < length; i++)
            {
                float f = i >= length - fade ? (length - i) / (float)fade : 1f;
                data[i] *= gain * f;
            }
            AudioClip clip = AudioClip.Create(name, length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sine(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);
        private static float Env(float t, float attack, float decay) =>
            t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);

        // Deterministic noise so clips sound the same every launch.
        private static float Noise(float t)
        {
            uint x = (uint)(t * SampleRate) * 747796405u + 2891336453u;
            x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
            x = (x >> 22) ^ x;
            return (x / (float)uint.MaxValue) * 2f - 1f;
        }

        public static AudioClip Click() => Make("sfx_click", 0.06f, t => Sine(1250f, t) * Env(t, 0.002f, 0.015f));

        public static AudioClip Select() => Make("sfx_select", 0.14f, t =>
            (Sine(Note(7), t) + 0.4f * Sine(Note(19), t)) * Env(t, 0.003f, 0.045f));

        public static AudioClip Drop() => Make("sfx_drop", 0.12f, t =>
            (Sine(Note(2) * (1f - t * 1.5f), t)) * Env(t, 0.003f, 0.04f));

        public static AudioClip Move() => Make("sfx_move", 0.22f, t =>
        {
            float sweep = Mathf.Lerp(600f, 1400f, t / 0.22f);
            return (0.6f * Noise(t) * Sine(sweep * 0.25f, t) + 0.3f * Sine(sweep, t)) * Env(t, 0.03f, 0.07f);
        });

        public static AudioClip Place() => Make("sfx_place", 0.16f, t =>
            (Sine(240f, t) * 0.8f + Sine(480f, t) * 0.3f + Noise(t) * 0.25f * Mathf.Exp(-t / 0.01f)) * Env(t, 0.001f, 0.045f));

        public static AudioClip Invalid() => Make("sfx_invalid", 0.26f, t =>
        {
            float sq = Mathf.Sign(Sine(130f, t)) * 0.5f + Sine(65f, t) * 0.5f;
            return sq * Env(t, 0.005f, 0.09f) * (1f + 0.3f * Sine(18f, t));
        });

        public static AudioClip BoltComplete() => Make("sfx_complete", 0.55f, t =>
        {
            float a = Sine(Note(3), t) * Env(t, 0.003f, 0.12f);
            float b = t > 0.08f ? Sine(Note(7), t) * Env(t - 0.08f, 0.003f, 0.12f) : 0f;
            float c = t > 0.16f ? Sine(Note(10), t) * Env(t - 0.16f, 0.003f, 0.2f) : 0f;
            return a + b + c;
        });

        public static AudioClip Coin() => Make("sfx_coin", 0.3f, t =>
        {
            float f = t < 0.07f ? Note(14) : Note(19);
            return (Sine(f, t) + 0.25f * Sine(f * 2f, t)) * Env(t, 0.002f, 0.09f);
        });

        public static AudioClip Star() => Make("sfx_star", 0.45f, t =>
        {
            float f = Mathf.Lerp(Note(12), Note(27), Mathf.Clamp01(t / 0.25f));
            return (Sine(f, t) + 0.3f * Sine(f * 1.5f, t)) * Env(t, 0.005f, 0.14f);
        });

        public static AudioClip Undo() => Make("sfx_undo", 0.2f, t =>
        {
            float f = Mathf.Lerp(Note(10), Note(3), t / 0.2f);
            return Sine(f, t) * Env(t, 0.004f, 0.06f);
        });

        public static AudioClip Victory() => Make("sfx_victory", 1.6f, t =>
        {
            int[] notes = { 3, 7, 10, 15 };
            float v = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * 0.11f;
                if (t > start) v += (Sine(Note(notes[i]), t) + 0.3f * Sine(Note(notes[i] + 12), t)) * Env(t - start, 0.004f, 0.35f);
            }
            if (t > 0.5f)
            {
                float ct = t - 0.5f;
                v += 0.5f * (Sine(Note(3), t) + Sine(Note(7), t) + Sine(Note(10), t)) * Env(ct, 0.02f, 0.5f);
            }
            return v;
        });

        /// <summary>
        /// 16-second relaxing loop: soft pad chords (I - vi - IV - V in C) plus a gentle
        /// plucked arpeggio. Seamless because every voice completes within its bar.
        /// </summary>
        public static AudioClip Music()
        {
            const float bpm = 90f;
            const float beat = 60f / bpm;
            const int bars = 6;
            float seconds = bars * 4 * beat; // 16 s
            int[][] chords =
            {
                new[] { -9, -5, -2, 2 },   // C maj7 (C E G B) relative to A4
                new[] { -12, -9, -5, -2 }, // A min7
                new[] { -16, -12, -9, -5 },// F maj7
                new[] { -14, -10, -7, -2 },// G
                new[] { -9, -5, -2, 2 },
                new[] { -16, -12, -9, -5 },
            };
            int[] arpPattern = { 0, 1, 2, 3, 2, 1, 2, 3 };

            return Make("music_loop", seconds, t =>
            {
                int bar = Mathf.Min(bars - 1, (int)(t / (4f * beat)));
                float barT = t - bar * 4f * beat;
                int[] chord = chords[bar];

                // Pad: detuned sines with slow swell, fades at bar end to loop cleanly.
                float padEnv = Mathf.Clamp01(barT / 0.6f) * Mathf.Clamp01((4f * beat - barT) / 0.4f);
                float pad = 0f;
                foreach (int n in chord)
                {
                    float f = Note(n);
                    pad += Sine(f, t) * 0.5f + Sine(f * 1.003f, t) * 0.5f;
                }
                pad *= 0.12f * padEnv;

                // Arpeggio: eighth notes, an octave up.
                float eighth = beat * 0.5f;
                int step = (int)(barT / eighth);
                float stepT = barT - step * eighth;
                float arpF = Note(chord[arpPattern[step % arpPattern.Length]] + 12);
                float arp = (Sine(arpF, t) + 0.2f * Sine(arpF * 2f, t)) * Env(stepT, 0.004f, 0.16f) * 0.22f;

                // Soft bass on beats 1 and 3.
                float half = beat * 2f;
                float bassT = barT % half;
                float bass = Sine(Note(chord[0] - 12), t) * Env(bassT, 0.01f, 0.35f) * 0.25f;

                return pad + arp + bass;
            });
        }
    }
}
