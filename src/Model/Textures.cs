using System;

namespace BlackMarket.Model
{
    /// <summary>Small tileable procedural textures (albedo multipliers around 1, so the material colour stays in charge).</summary>
    internal static class Textures
    {
        public const int Size = 128;

        /// <summary>Returns Size*Size colours, row by row from the bottom (Unity's SetPixels order).</summary>
        public static Col[] Make(string kind)
        {
            var px = new Col[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    px[y * Size + x] = Sample(kind, u, v, x, y);
                }
            return px;
        }

        private static float T(float u, float v, int cells, int seed) => Mathx.NoiseTiled(u * cells, v * cells, cells, cells, seed);

        private static float Fbm(float u, float v, int cells, int seed, int oct = 4)
        {
            float s = 0f, a = 0.5f, n = 0f;
            for (int i = 0; i < oct; i++) { s += T(u, v, cells << i, seed + 17 * i) * a; n += a; a *= 0.5f; }
            return s / n;
        }

        private static Col Sample(string kind, float u, float v, int x, int y)
        {
            switch (kind)
            {
                case "fabric":
                {
                    // coarse wool: weave + blotches + vertical folds darkening
                    float weave = 0.92f + 0.08f * (((x + y) / 2 % 2 == 0) ? 1f : 0f) * (((x / 2) % 2 == 0) ? 1f : 0.6f);
                    float blot = 0.75f + 0.5f * Fbm(u, v, 4, 11);
                    float streak = 0.9f + 0.2f * T(u * 1f, v * 0.15f, 8, 3);
                    float k = weave * blot * streak;
                    return new Col(k, k * 0.97f, k * 1.02f);
                }
                case "patch":
                {
                    // the robe's patches: rougher, stitched border
                    float blot = 0.8f + 0.4f * Fbm(u, v, 8, 21);
                    bool stitch = (x < 6 || x > Size - 7 || y < 6 || y > Size - 7) && ((x + y) / 5 % 2 == 0);
                    float k = stitch ? 1.6f : blot;
                    return new Col(k, k * 0.95f, k * 0.85f);
                }
                case "wood":
                {
                    // planks with grain along U
                    float plank = (float)Math.Floor(v * 4f);
                    float seam = (v * 4f - plank) < 0.04f ? 0.45f : 1f;
                    float grain = 0.75f + 0.25f * Mathx.Sin((u * 26f + T(u, v, 4, (int)plank + 5) * 6f) * Mathx.Tau / 3f);
                    float tone = 0.85f + 0.3f * Mathx.Hash((int)plank, 7);
                    float dirt = 0.8f + 0.25f * Fbm(u, v, 4, 9);
                    float k = seam * grain * tone * dirt;
                    return new Col(k, k * 0.9f, k * 0.8f);
                }
                case "leather":
                {
                    float cells = T(u, v, 32, 41);
                    float wear = Fbm(u, v, 4, 13);
                    float k = (0.8f + 0.25f * cells) * (0.75f + 0.5f * wear);
                    return new Col(k, k * 0.92f, k * 0.85f);
                }
                case "brass":
                {
                    float tarnish = Fbm(u, v, 4, 51);
                    float k = 0.75f + 0.45f * tarnish;
                    float green = tarnish < 0.38f ? 0.25f : 0f;
                    return new Col(k - green, k, k - green * 0.5f);
                }
                case "velvet":
                {
                    float k = 0.8f + 0.35f * Fbm(u, v, 8, 61) + 0.05f * Mathx.Hash(x, y, 3);
                    return new Col(k, k, k);
                }
                case "paper":
                {
                    float k = 0.85f + 0.2f * Fbm(u, v, 8, 71);
                    float stain = Fbm(u, v, 2, 72) > 0.62f ? 0.8f : 1f;
                    return new Col(k * stain, k * stain * 0.96f, k * stain * 0.86f);
                }
                case "skin":
                {
                    float k = 0.8f + 0.3f * Fbm(u, v, 8, 81);
                    return new Col(k, k * 1.02f, k * 0.95f);
                }
                case "grime":
                {
                    float k = 0.7f + 0.45f * Fbm(u, v, 4, 91);
                    return new Col(k, k, k);
                }
                default:
                    return new Col(1f, 1f, 1f);
            }
        }
    }
}
