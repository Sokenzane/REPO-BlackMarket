using System;
using System.Collections.Generic;

// Pure C# geometry: no UnityEngine call in this folder, so the same code builds the vendor in game and in the
// offline preview renderer. The game side only converts the result into Unity meshes and transforms.
namespace BlackMarket.Model
{
    internal struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }

        public static readonly V3 Zero = new V3(0f, 0f, 0f);
        public static readonly V3 One = new V3(1f, 1f, 1f);
        public static readonly V3 Up = new V3(0f, 1f, 0f);
        public static readonly V3 Fwd = new V3(0f, 0f, 1f);
        public static readonly V3 Right = new V3(1f, 0f, 0f);

        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static V3 operator -(V3 a) => new V3(-a.x, -a.y, -a.z);
        public static V3 operator *(V3 a, float k) => new V3(a.x * k, a.y * k, a.z * k);
        public static V3 operator *(float k, V3 a) => new V3(a.x * k, a.y * k, a.z * k);
        public static V3 operator /(V3 a, float k) => new V3(a.x / k, a.y / k, a.z / k);

        public static float Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static V3 Cross(V3 a, V3 b) => new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static V3 Mul(V3 a, V3 b) => new V3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static V3 Lerp(V3 a, V3 b, float t) => a + (b - a) * t;
        public float Len => (float)Math.Sqrt(x * x + y * y + z * z);
        public V3 Norm { get { float l = Len; return l > 1e-6f ? this / l : Zero; } }
        public override string ToString() => $"({x:0.###}, {y:0.###}, {z:0.###})";
    }

    internal struct Col
    {
        public float r, g, b, a;
        public Col(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Col operator *(Col c, float k) => new Col(c.r * k, c.g * k, c.b * k, c.a);
        public static Col Lerp(Col a, Col b, float t) =>
            new Col(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        public static Col Hex(string h, float k = 1f)
        {
            int v = Convert.ToInt32(h.TrimStart('#'), 16);
            return new Col(((v >> 16) & 255) / 255f * k, ((v >> 8) & 255) / 255f * k, (v & 255) / 255f * k);
        }
    }

    /// <summary>3x3 rotation, columns = local X, Y, Z axes.</summary>
    internal struct M3
    {
        public V3 X, Y, Z;
        public M3(V3 x, V3 y, V3 z) { X = x; Y = y; Z = z; }
        public static readonly M3 Id = new M3(V3.Right, V3.Up, V3.Fwd);

        public static V3 operator *(M3 m, V3 v) => m.X * v.x + m.Y * v.y + m.Z * v.z;
        public static M3 operator *(M3 a, M3 b) => new M3(a * b.X, a * b.Y, a * b.Z);
        public M3 T => new M3(new V3(X.x, Y.x, Z.x), new V3(X.y, Y.y, Z.y), new V3(X.z, Y.z, Z.z));

        public static M3 AxisX(float deg) { float r = deg * Mathx.Deg, c = (float)Math.Cos(r), s = (float)Math.Sin(r); return new M3(V3.Right, new V3(0, c, s), new V3(0, -s, c)); }
        public static M3 AxisY(float deg) { float r = deg * Mathx.Deg, c = (float)Math.Cos(r), s = (float)Math.Sin(r); return new M3(new V3(c, 0, -s), V3.Up, new V3(s, 0, c)); }
        public static M3 AxisZ(float deg) { float r = deg * Mathx.Deg, c = (float)Math.Cos(r), s = (float)Math.Sin(r); return new M3(new V3(c, s, 0), new V3(-s, c, 0), V3.Fwd); }

        /// <summary>Same convention as Unity's Quaternion.Euler: Z first, then X, then Y.</summary>
        public static M3 Euler(float x, float y, float z) => AxisY(y) * AxisX(x) * AxisZ(z);
        public static M3 Euler(V3 e) => Euler(e.x, e.y, e.z);

        /// <summary>Same convention as Unity's Quaternion.LookRotation.</summary>
        public static M3 Look(V3 fwd, V3 up)
        {
            V3 z = fwd.Norm;
            V3 x = V3.Cross(up, z).Norm;
            if (x.Len < 1e-4f) x = V3.Cross(V3.Fwd, z).Norm;
            if (x.Len < 1e-4f) x = V3.Right;
            V3 y = V3.Cross(z, x);
            return new M3(x, y, z);
        }
    }

    internal static class Mathx
    {
        public const float Deg = (float)(Math.PI / 180.0);
        public const float Tau = (float)(Math.PI * 2.0);
        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);

        // Deterministic value noise (no UnityEngine.Mathf.PerlinNoise: it is a native call).
        public static float Hash(int x, int y = 0, int z = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        public static float Noise(float x, float y = 0f, int seed = 0)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed), c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return Lerp(Lerp(a, b, u), Lerp(c, d, u), v);
        }

        /// <summary>Tileable value noise: period px, py in noise cells.</summary>
        public static float NoiseTiled(float x, float y, int px, int py, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            int x0 = Mod(xi, px), x1 = Mod(xi + 1, px), y0 = Mod(yi, py), y1 = Mod(yi + 1, py);
            return Lerp(Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), u), Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), u), v);
        }

        public static float Fbm(float x, float y, int seed, int octaves = 4)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(x, y, seed + i * 31) * amp;
                norm += amp;
                x *= 2.03f; y *= 2.03f; amp *= 0.5f;
            }
            return sum / norm;
        }

        public static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }
    }

    /// <summary>Triangles + UVs. Normals are computed at the end (smooth meshes weld by position).</summary>
    internal sealed class MeshData
    {
        public readonly List<V3> V = new List<V3>();
        public readonly List<float> UV = new List<float>(); // u, v pairs
        public readonly List<int> T = new List<int>();
        public bool Smooth = true;
        public List<V3> N;                                  // explicit normals (sculpted meshes), else computed

        public int Add(V3 p, float u, float v) { V.Add(p); UV.Add(u); UV.Add(v); return V.Count - 1; }
        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Appends another mesh, moved by rot then offset.</summary>
        public MeshData Append(MeshData o, V3 offset, M3 rot, V3 scale)
        {
            int b = V.Count;
            for (int i = 0; i < o.V.Count; i++)
            {
                V.Add(rot * V3.Mul(o.V[i], scale) + offset);
                UV.Add(o.UV[2 * i]); UV.Add(o.UV[2 * i + 1]);
            }
            foreach (int t in o.T) T.Add(b + t);
            return this;
        }

        public MeshData Append(MeshData o) => Append(o, V3.Zero, M3.Id, V3.One);

        public MeshData Transformed(V3 offset, M3 rot, V3 scale) => new MeshData { Smooth = Smooth }.Append(this, offset, rot, scale);

        public MeshData Flipped()
        {
            var m = new MeshData { Smooth = Smooth }.Append(this);
            for (int i = 0; i < m.T.Count; i += 3) { int t = m.T[i]; m.T[i] = m.T[i + 1]; m.T[i + 1] = t; }
            return m;
        }

        public MeshData Warp(Func<V3, V3> f)
        {
            for (int i = 0; i < V.Count; i++) V[i] = f(V[i]);
            return this;
        }

        public V3[] Normals()
        {
            if (N != null && N.Count == V.Count) return N.ToArray();
            var n = new V3[V.Count];
            for (int i = 0; i < T.Count; i += 3)
            {
                V3 a = V[T[i]], b = V[T[i + 1]], c = V[T[i + 2]];
                V3 f = V3.Cross(b - a, c - a); // area weighted
                n[T[i]] += f; n[T[i + 1]] += f; n[T[i + 2]] += f;
            }
            if (Smooth)
            {
                // weld by position so UV seams stay smooth
                var acc = new Dictionary<long, V3>();
                var keys = new long[V.Count];
                for (int i = 0; i < V.Count; i++)
                {
                    long k = Key(V[i]);
                    keys[i] = k;
                    acc[k] = acc.TryGetValue(k, out var s) ? s + n[i] : n[i];
                }
                for (int i = 0; i < V.Count; i++) n[i] = acc[keys[i]];
            }
            for (int i = 0; i < n.Length; i++) n[i] = n[i].Len > 1e-9f ? n[i].Norm : V3.Up;
            return n;
        }

        private static long Key(V3 p)
        {
            long x = (long)Math.Round(p.x * 2000f) & 0x1FFFFF, y = (long)Math.Round(p.y * 2000f) & 0x1FFFFF, z = (long)Math.Round(p.z * 2000f) & 0x1FFFFF;
            return (x << 42) | (y << 21) | z;
        }
    }

    internal static class Geo
    {
        /// <summary>
        /// Surface of revolution around Y. Profile from bottom to top: (y, radius). warp(ring, theta, point) lets the
        /// caller add folds, hunch, ragged hems. keep(ring, segment) can cut holes (hood opening). theta 0 = +Z (front).
        /// </summary>
        public static MeshData Lathe(float[] ys, float[] rs, int seg, Func<int, float, V3, V3> warp = null,
            Func<int, int, bool> keep = null, bool capBottom = false, bool capTop = false, float uTile = 1f, float vScale = 1f)
        {
            var m = new MeshData();
            int rings = ys.Length;
            float vAcc = 0f;
            for (int r = 0; r < rings; r++)
            {
                if (r > 0) vAcc += (float)Math.Sqrt((ys[r] - ys[r - 1]) * (ys[r] - ys[r - 1]) + (rs[r] - rs[r - 1]) * (rs[r] - rs[r - 1]));
                for (int s = 0; s <= seg; s++)
                {
                    float th = s / (float)seg * Mathx.Tau;
                    var p = new V3(Mathx.Sin(th) * rs[r], ys[r], Mathx.Cos(th) * rs[r]);
                    if (warp != null) p = warp(r, th, p);
                    m.Add(p, s / (float)seg * uTile, vAcc * vScale);
                }
            }
            int w = seg + 1;
            for (int r = 0; r < rings - 1; r++)
                for (int s = 0; s < seg; s++)
                {
                    if (keep != null && !keep(r, s)) continue;
                    int a = r * w + s, b = a + 1, c = a + w + 1, d = a + w;
                    m.Quad(a, b, c, d); // outward facing
                }
            if (capBottom) Cap(m, 0, seg, false);
            if (capTop) Cap(m, (rings - 1) * w, seg, true);
            return m;
        }

        private static void Cap(MeshData m, int start, int seg, bool up)
        {
            V3 c = V3.Zero;
            for (int s = 0; s < seg; s++) c += m.V[start + s];
            c /= seg;
            int ci = m.Add(c, 0.5f, 0.5f);
            for (int s = 0; s < seg; s++)
            {
                int a = m.Add(m.V[start + s], 0.5f + 0.5f * Mathx.Sin(s * Mathx.Tau / seg), 0.5f + 0.5f * Mathx.Cos(s * Mathx.Tau / seg));
                int b = m.Add(m.V[start + s + 1], 0.5f + 0.5f * Mathx.Sin((s + 1) * Mathx.Tau / seg), 0.5f + 0.5f * Mathx.Cos((s + 1) * Mathx.Tau / seg));
                if (up) m.Tri(ci, a, b); else m.Tri(ci, b, a);
            }
        }

        public static MeshData Cylinder(float r, float h, int seg = 16, bool caps = true, float rTop = -1f)
        {
            if (rTop < 0f) rTop = r;
            var m = Lathe(new[] { 0f, h }, new[] { r, rTop }, seg, capBottom: caps, capTop: caps);
            return m;
        }

        public static MeshData Sphere(float r, int seg = 16, int rings = 10)
        {
            var ys = new float[rings + 1];
            var rs = new float[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathx.Tau / 4f + i / (float)rings * Mathx.Tau / 2f;
                ys[i] = Mathx.Sin(a) * r;
                rs[i] = Math.Max(Mathx.Cos(a) * r, 0f);
            }
            return Lathe(ys, rs, seg);
        }

        public static MeshData Box(V3 size, float uvScale = 1f)
        {
            var m = new MeshData { Smooth = false };
            V3 h = size / 2f;
            void Face(V3 n, V3 u, V3 v, float su, float sv)
            {
                V3 c = V3.Mul(n, h);
                int a = m.Add(c - u * su - v * sv, 0f, 0f);
                int b = m.Add(c + u * su - v * sv, 2f * su * uvScale, 0f);
                int d = m.Add(c + u * su + v * sv, 2f * su * uvScale, 2f * sv * uvScale);
                int e = m.Add(c - u * su + v * sv, 0f, 2f * sv * uvScale);
                m.Quad(a, b, d, e);
            }
            Face(V3.Right, V3.Fwd * -1f, V3.Up, h.z, h.y);
            Face(V3.Right * -1f, V3.Fwd, V3.Up, h.z, h.y);
            Face(V3.Up, V3.Right, V3.Fwd * -1f, h.x, h.z);
            Face(V3.Up * -1f, V3.Right, V3.Fwd, h.x, h.z);
            Face(V3.Fwd, V3.Right, V3.Up, h.x, h.y);
            Face(V3.Fwd * -1f, V3.Right * -1f, V3.Up, h.x, h.y);
            return m;
        }

        /// <summary>Tube along a path (parallel transport frames), radius per point, optional end caps.</summary>
        public static MeshData Tube(V3[] path, float[] radii, int seg = 10, bool caps = true, float vScale = 1f, float flatten = 1f)
        {
            var m = new MeshData();
            int n = path.Length;
            V3 prevT = (path[1] - path[0]).Norm;
            V3 nrm = Math.Abs(prevT.y) < 0.9f ? V3.Cross(prevT, V3.Up).Norm : V3.Cross(prevT, V3.Right).Norm;
            float vAcc = 0f;
            for (int i = 0; i < n; i++)
            {
                V3 t = i == 0 ? (path[1] - path[0]).Norm : i == n - 1 ? (path[n - 1] - path[n - 2]).Norm : (path[i + 1] - path[i - 1]).Norm;
                // transport the normal
                V3 axis = V3.Cross(prevT, t);
                if (axis.Len > 1e-5f)
                {
                    nrm = (nrm - t * V3.Dot(nrm, t)).Norm;
                }
                prevT = t;
                V3 bin = V3.Cross(t, nrm).Norm;
                if (i > 0) vAcc += (path[i] - path[i - 1]).Len;
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathx.Tau;
                    V3 off = nrm * (Mathx.Cos(a) * radii[i]) + bin * (Mathx.Sin(a) * radii[i] * flatten);
                    m.Add(path[i] + off, s / (float)seg, vAcc * vScale);
                }
            }
            int w = seg + 1;
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < seg; s++)
                {
                    int a = i * w + s, b = a + 1, c = a + w + 1, d = a + w;
                    m.Quad(a, b, c, d);
                }
            if (caps)
            {
                CapRing(m, 0, seg, path[0], false);
                CapRing(m, (n - 1) * w, seg, path[n - 1], true);
            }
            // make sure faces point outward: test the first quad against the path
            if (m.T.Count >= 3)
            {
                V3 a0 = m.V[m.T[0]], b0 = m.V[m.T[1]], c0 = m.V[m.T[2]];
                V3 fn = V3.Cross(b0 - a0, c0 - a0);
                if (V3.Dot(fn, a0 - path[0]) < 0f) return m.Flipped();
            }
            return m;
        }

        private static void CapRing(MeshData m, int start, int seg, V3 center, bool end)
        {
            int ci = m.Add(center, 0.5f, 0.5f);
            for (int s = 0; s < seg; s++)
            {
                if (end) m.Tri(ci, start + s, start + s + 1); else m.Tri(ci, start + s + 1, start + s);
            }
        }

        /// <summary>Arc of a torus in the XY plane (centre at origin), from a0 to a1 degrees (0 = +X, counter-clockwise).</summary>
        public static MeshData Arc(float radius, float tube, float a0, float a1, int seg = 16, int tubeSeg = 6)
        {
            var path = new V3[seg + 1];
            var radii = new float[seg + 1];
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathx.Lerp(a0, a1, i / (float)seg) * Mathx.Deg;
                path[i] = new V3(Mathx.Cos(a) * radius, Mathx.Sin(a) * radius, 0f);
                radii[i] = tube;
            }
            return Tube(path, radii, tubeSeg, true);
        }

        /// <summary>Flat disc facing +Y.</summary>
        public static MeshData Disc(float r, int seg = 24)
        {
            var m = new MeshData { Smooth = false };
            int c = m.Add(V3.Zero, 0.5f, 0.5f);
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathx.Tau;
                m.Add(new V3(Mathx.Sin(a) * r, 0f, Mathx.Cos(a) * r), 0.5f + 0.5f * Mathx.Sin(a), 0.5f + 0.5f * Mathx.Cos(a));
            }
            for (int s = 0; s < seg; s++) m.Tri(c, c + 1 + s, c + 2 + s);
            return m;
        }

        /// <summary>Flat quad in XY facing +Z (or -Z when back), size w x h, centred.</summary>
        public static MeshData Plane(float w, float h)
        {
            var m = new MeshData { Smooth = false };
            int a = m.Add(new V3(-w / 2, -h / 2, 0), 0, 0), b = m.Add(new V3(w / 2, -h / 2, 0), 1, 0);
            int c = m.Add(new V3(w / 2, h / 2, 0), 1, 1), d = m.Add(new V3(-w / 2, h / 2, 0), 0, 1);
            m.Quad(a, b, c, d);
            return m;
        }

        /// <summary>A thin flat shape from a 2D outline in XY (extruded along Z by depth), e.g. a tag or a blade.</summary>
        public static MeshData Extrude(float[] xy, float depth)
        {
            var m = new MeshData { Smooth = false };
            int n = xy.Length / 2;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                minX = Math.Min(minX, xy[2 * i]); maxX = Math.Max(maxX, xy[2 * i]);
                minY = Math.Min(minY, xy[2 * i + 1]); maxY = Math.Max(maxY, xy[2 * i + 1]);
            }
            float U(float x) => (x - minX) / Math.Max(1e-4f, maxX - minX);
            float W(float y) => (y - minY) / Math.Max(1e-4f, maxY - minY);
            // convex fan front and back (outlines used here are convex)
            int f0 = m.V.Count;
            for (int i = 0; i < n; i++) m.Add(new V3(xy[2 * i], xy[2 * i + 1], depth / 2), U(xy[2 * i]), W(xy[2 * i + 1]));
            for (int i = 1; i < n - 1; i++) m.Tri(f0, f0 + i + 1, f0 + i);
            int b0 = m.V.Count;
            for (int i = 0; i < n; i++) m.Add(new V3(xy[2 * i], xy[2 * i + 1], -depth / 2), 1f - U(xy[2 * i]), W(xy[2 * i + 1]));
            for (int i = 1; i < n - 1; i++) m.Tri(b0, b0 + i, b0 + i + 1);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                var p = new V3(xy[2 * i], xy[2 * i + 1], 0); var q = new V3(xy[2 * j], xy[2 * j + 1], 0);
                int a = m.Add(p + V3.Fwd * (depth / 2), 0, 0), b = m.Add(q + V3.Fwd * (depth / 2), 1, 0);
                int c = m.Add(q - V3.Fwd * (depth / 2), 1, 1), d = m.Add(p - V3.Fwd * (depth / 2), 0, 1);
                m.Quad(a, b, c, d);
            }
            // orient: front face must point +Z
            V3 a0 = m.V[m.T[0]], b1 = m.V[m.T[1]], c2 = m.V[m.T[2]];
            if (V3.Cross(b1 - a0, c2 - a0).z < 0f) return m.Flipped();
            return m;
        }
    }
}
