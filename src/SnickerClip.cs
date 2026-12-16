using UnityEngine;

namespace BlackMarket
{
    /// <summary>
    /// A low "heh-heh-heh-heh" made at runtime with a tiny formant synthesizer (pulse train + breath noise through
    /// vowel resonators), so the mod ships no audio file.
    /// </summary>
    internal static class SnickerClip
    {
        private static AudioClip _clip;

        private struct Resonator
        {
            private readonly float _a0, _b1, _b2;
            private float _y1, _y2;

            public Resonator(float freq, float bandwidth, int rate)
            {
                float r = Mathf.Exp(-Mathf.PI * bandwidth / rate);
                _b1 = 2f * r * Mathf.Cos(2f * Mathf.PI * freq / rate);
                _b2 = -r * r;
                _a0 = 1f - r;
                _y1 = _y2 = 0f;
            }

            public float Step(float x)
            {
                float y = _a0 * x + _b1 * _y1 + _b2 * _y2;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

        public static AudioClip Get()
        {
            if (_clip != null) return _clip;

            const int rate = 44100;
            // syllable start, length, pitch (Hz), loudness: quick, then a longer trailing one
            var syl = new (float start, float len, float f0, float amp)[]
            {
                (0.00f, 0.12f, 150f, 0.85f),
                (0.17f, 0.11f, 142f, 1.00f),
                (0.33f, 0.11f, 135f, 0.90f),
                (0.49f, 0.20f, 118f, 0.75f),
            };
            float total = 0.78f;
            int n = Mathf.CeilToInt(total * rate);
            var data = new float[n];
            var rng = new System.Random(1337);

            var f1 = new Resonator(560f, 110f, rate);  // "eh"
            var f2 = new Resonator(1750f, 160f, rate);
            var f3 = new Resonator(2600f, 220f, rate);
            float phase = 0f;
            float peak = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float voice = 0f, breath = 0f;
                float pitch = 120f;
                foreach (var s in syl)
                {
                    float u = (t - s.start) / s.len;
                    if (u < 0f || u > 1f) continue;
                    pitch = s.f0 * (1f - 0.12f * u);
                    // "h" breath at the start, then the voiced vowel with a soft decay
                    float h = u < 0.3f ? (1f - u / 0.3f) : 0f;
                    float v = Mathf.Clamp01((u - 0.12f) / 0.1f) * Mathf.Pow(1f - u, 1.4f);
                    breath += h * s.amp;
                    voice += v * s.amp;
                }

                // glottal pulses with a bit of rasp (jitter)
                float jitter = 1f + 0.06f * (float)(rng.NextDouble() - 0.5);
                phase += pitch * jitter / rate;
                float pulse = 0f;
                if (phase >= 1f) { phase -= 1f; pulse = 1f; }
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

                float src = pulse * voice * 2.2f + noise * (breath * 0.35f + voice * 0.05f);
                float y = f1.Step(src) * 1.0f + f2.Step(src) * 0.55f + f3.Step(src) * 0.25f;
                data[i] = y;
                if (Mathf.Abs(y) > peak) peak = Mathf.Abs(y);
            }

            float gain = peak > 0f ? 0.8f / peak : 1f;
            for (int i = 0; i < n; i++) data[i] *= gain;

            _clip = AudioClip.Create("BlackMarket.Snicker", n, 1, rate, false);
            _clip.SetData(data, 0);
            _clip.hideFlags = HideFlags.HideAndDontSave;
            return _clip;
        }
    }
}
