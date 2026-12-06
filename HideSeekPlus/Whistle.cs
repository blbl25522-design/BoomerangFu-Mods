using System;
using System.IO;

namespace HideSeekPlus
{
    /// <summary>
    /// Procedural human-like whistles (pure C#, no Unity dependency so it can be previewed offline).
    /// A human whistle is close to a pure sine at 1-3 kHz with pitch glides, a little vibrato,
    /// a soft attack/release and some breath noise.
    /// </summary>
    public static class Whistle
    {
        public const int SampleRate = 44100;

        public static readonly string[] Names = { "wolf", "heyyou", "phweet", "tweets" };

        /// <summary>One note: frequency glides through the given points over its duration.</summary>
        private struct Note
        {
            public float Duration;
            public float[] Freqs;
            public float Gap; // silence after the note
        }

        public static float[] Generate(string name, int seed)
        {
            Note[] notes;
            switch (name)
            {
                case "wolf": // classic "wheet-wheeoo"
                    notes = new[]
                    {
                        new Note { Duration = 0.26f, Freqs = new[] { 1150f, 2700f }, Gap = 0.09f },
                        new Note { Duration = 0.50f, Freqs = new[] { 1100f, 2500f, 1250f }, Gap = 0f },
                    };
                    break;
                case "heyyou": // two-tone call
                    notes = new[]
                    {
                        new Note { Duration = 0.22f, Freqs = new[] { 1950f, 2050f }, Gap = 0.07f },
                        new Note { Duration = 0.32f, Freqs = new[] { 1550f, 1450f }, Gap = 0f },
                    };
                    break;
                case "phweet": // single rising whistle
                    notes = new[]
                    {
                        new Note { Duration = 0.38f, Freqs = new[] { 950f, 1300f, 2300f }, Gap = 0f },
                    };
                    break;
                default: // "tweets": three short bird-like chirps
                    notes = new[]
                    {
                        new Note { Duration = 0.09f, Freqs = new[] { 2300f, 2900f }, Gap = 0.06f },
                        new Note { Duration = 0.09f, Freqs = new[] { 2300f, 2900f }, Gap = 0.06f },
                        new Note { Duration = 0.14f, Freqs = new[] { 2400f, 3000f, 2600f }, Gap = 0f },
                    };
                    break;
            }

            Random rng = new Random(seed);
            int total = 0;
            foreach (Note n in notes)
            {
                total += (int)((n.Duration + n.Gap) * SampleRate);
            }
            total += (int)(0.05f * SampleRate);
            float[] buf = new float[total];

            int pos = 0;
            double phase = 0;
            float vibRate = 5.5f + (float)rng.NextDouble();
            float noiseLp = 0f;
            foreach (Note n in notes)
            {
                int len = (int)(n.Duration * SampleRate);
                float attack = Math.Min(0.025f * SampleRate, len * 0.3f);
                float release = Math.Min(0.06f * SampleRate, len * 0.4f);
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / len;
                    float f = Glide(n.Freqs, t);
                    // vibrato (stronger towards the end of long notes, like a real whistle)
                    float vib = 1f + 0.012f * (0.4f + 0.6f * t) * (float)Math.Sin(2 * Math.PI * vibRate * (pos + i) / SampleRate);
                    phase += 2 * Math.PI * f * vib / SampleRate;

                    float env = 1f;
                    if (i < attack) env = i / attack;
                    else if (i > len - release) env = (len - i) / release;
                    env = env * env * (3 - 2 * env); // smoothstep

                    // slow amplitude wobble of the lips
                    float wobble = 0.9f + 0.1f * (float)Math.Sin(2 * Math.PI * 3.1 * (pos + i) / SampleRate);

                    float tone = (float)Math.Sin(phase) + 0.06f * (float)Math.Sin(2 * phase);
                    float white = (float)(rng.NextDouble() * 2 - 1);
                    noiseLp += 0.25f * (white - noiseLp); // soft low-passed breath
                    float breath = noiseLp * 0.18f;

                    buf[pos + i] = (tone * 0.75f * wobble + breath) * env;
                }
                pos += len + (int)(n.Gap * SampleRate);
            }

            // normalise to -1 dBFS-ish
            float peak = 0f;
            foreach (float s in buf) peak = Math.Max(peak, Math.Abs(s));
            if (peak > 0f)
            {
                float k = 0.85f / peak;
                for (int i = 0; i < buf.Length; i++) buf[i] *= k;
            }
            return buf;
        }

        private static float Glide(float[] pts, float t)
        {
            if (pts.Length == 1) return pts[0];
            float x = t * (pts.Length - 1);
            int i = Math.Min((int)x, pts.Length - 2);
            float u = x - i;
            u = u * u * (3 - 2 * u); // ease between points
            return pts[i] + (pts[i + 1] - pts[i]) * u;
        }

        /// <summary>16-bit mono PCM WAV file in memory.</summary>
        public static byte[] ToWav(float[] samples)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter w = new BinaryWriter(ms))
            {
                int dataLen = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataLen);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(SampleRate);
                w.Write(SampleRate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataLen);
                foreach (float s in samples)
                {
                    w.Write((short)(Math.Max(-1f, Math.Min(1f, s)) * 32767));
                }
                w.Flush();
                return ms.ToArray();
            }
        }
    }
}
