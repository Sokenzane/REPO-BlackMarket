using UnityEngine;

namespace BlackMarket
{
    /// <summary>Small procedural sounds: the gauge tick, the coin "ka-ching" of a deal and the thud of a refusal.</summary>
    internal static class Sfx
    {
        private const int Rate = 44100;
        private static AudioClip _tick, _coin, _thud;

        private static AudioClip Make(string name, float[] data)
        {
            float peak = 0f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0f) for (int i = 0; i < data.Length; i++) data[i] *= 0.8f / peak;
            var clip = AudioClip.Create("BlackMarket." + name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clip;
        }

        /// <summary>A dry mechanical tick (clock escapement).</summary>
        public static AudioClip Tick()
        {
            if (_tick != null) return _tick;
            int n = (int)(0.06f * Rate);
            var d = new float[n];
            var rng = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 140f);
                d[i] = env * (0.6f * Mathf.Sin(2f * Mathf.PI * 2350f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 3900f * t) + 0.25f * (float)(rng.NextDouble() * 2 - 1));
            }
            return _tick = Make("Tick", d);
        }

        /// <summary>Two bright metallic hits with inharmonic partials: a cash bell.</summary>
        public static AudioClip Coin()
        {
            if (_coin != null) return _coin;
            int n = (int)(0.9f * Rate);
            var d = new float[n];
            float[] ratios = { 1f, 2.76f, 5.4f, 8.93f };
            float[] amps = { 1f, 0.55f, 0.3f, 0.15f };
            void Hit(float start, float f0, float gain)
            {
                int s0 = (int)(start * Rate);
                for (int i = s0; i < n; i++)
                {
                    float t = (i - s0) / (float)Rate;
                    float sum = 0f;
                    for (int k = 0; k < ratios.Length; k++)
                        sum += amps[k] * Mathf.Exp(-t * (5f + 4f * k)) * Mathf.Sin(2f * Mathf.PI * f0 * ratios[k] * t);
                    d[i] += sum * gain * Mathf.Clamp01(t * 800f);
                }
            }
            Hit(0f, 1320f, 0.7f);
            Hit(0.09f, 1760f, 1f);
            return _coin = Make("Coin", d);
        }

        /// <summary>A low wooden knock: "no".</summary>
        public static AudioClip Thud()
        {
            if (_thud != null) return _thud;
            int n = (int)(0.35f * Rate);
            var d = new float[n];
            var rng = new System.Random(3);
            for (int k = 0; k < 2; k++)
            {
                int s0 = (int)(k * 0.14f * Rate);
                for (int i = s0; i < n; i++)
                {
                    float t = (i - s0) / (float)Rate;
                    float env = Mathf.Exp(-t * 30f);
                    d[i] += env * (Mathf.Sin(2f * Mathf.PI * (180f - 60f * t) * t) + 0.2f * (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 90f));
                }
            }
            return _thud = Make("Thud", d);
        }
    }
}
