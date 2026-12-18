using System;
using System.Collections.Generic;

namespace BlackMarket.Model
{
    /// <summary>Where things stand around the vendor, in his own frame (feet at the origin, he faces +Z).</summary>
    internal static class Layout
    {
        public static readonly V3 Trunk = new V3(0f, 0f, 0.7f);       // centre of the display trunk, on the floor
        public const float TrunkTop = 0.62f;                           // height of the velvet
        public const float TrunkWidth = 1.04f, TrunkDepth = 0.36f;
        public static readonly V3 Hinge = new V3(0f, TrunkTop, 0.7f - TrunkDepth / 2f);
        public const float LidOpen = -102f;                            // lid rotation around X
        public static readonly V3 Tray = new V3(0f, 0f, 1.5f);        // the drop tray, on the floor
        public const float TrayRadius = 0.46f;
        public static readonly V3 LanternHook = new V3(-0.74f, 1.36f, 1.0f); // hangs from a crooked pole clamped to the trunk
        public const int Slots = 5;                                    // one per GoodsCategory

        /// <summary>Slot of each goods category (enum order: Grenade, Health, Drone, Weapon, Other).
        /// The four main goods stand in one row on the trunk, the weapon lying flat at his right hand end (the customer's left).
        /// "Other" (off by default) hangs flat inside the lid.</summary>
        public static V3 SlotBase(int cat)
        {
            switch (cat)
            {
                case 0: return new V3(-0.38f, TrunkTop, 0.73f);
                case 1: return new V3(-0.13f, TrunkTop, 0.73f);
                case 2: return new V3(0.12f, TrunkTop, 0.73f);
                case 3: return new V3(0.37f, TrunkTop, 0.70f);
                default: return LidPoint(new V3(0f, -0.035f, 0.185f)); // other: on the inside of the lid
            }
        }

        /// <summary>The slot that hangs inside the lid instead of standing on the trunk.</summary>
        public const int LidSlot = 4;
        /// <summary>The slot whose goods lie flat along the trunk's depth (long items).</summary>
        public const int LongSlot = 3;

        /// <summary>Largest size of the goods model in a slot.</summary>
        public static float SlotSize(int cat) => cat == LongSlot ? 0.3f : cat == LidSlot ? 0.3f : 0.2f;

        /// <summary>Point to aim at to pick a slot (centre of the goods).</summary>
        public static V3 SlotAim(int cat) => cat == LidSlot ? SlotBase(cat) : SlotBase(cat) + new V3(0f, cat == LongSlot ? 0.05f : 0.08f, 0f);

        public static V3 LidPoint(V3 local) => Hinge + M3.AxisX(LidOpen) * local;
        public static M3 LidRot => M3.AxisX(LidOpen);
    }

    /// <summary>Builds the shady vendor: a hunched merchant in a patched hooded robe with a sack on his back, long pale
    /// fingers, amber eyes in a black void, a display trunk on legs, a floor lantern and a brass-rimmed drop tray.</summary>
    internal static class VendorModel
    {
        public static readonly Dictionary<string, MatSpec> Materials = new Dictionary<string, MatSpec>
        {
            ["robe"] = new MatSpec { Albedo = Col.Hex("241d24"), Gloss = 0.05f, Tex = "fabric", Tile = 2.2f },
            ["mantle"] = new MatSpec { Albedo = Col.Hex("1a161b"), Gloss = 0.05f, Tex = "fabric", Tile = 2.6f },
            ["patch"] = new MatSpec { Albedo = Col.Hex("4a3b27"), Gloss = 0.05f, Tex = "patch", Tile = 1f },
            ["patch2"] = new MatSpec { Albedo = Col.Hex("3a2430"), Gloss = 0.05f, Tex = "patch", Tile = 1f },
            ["void"] = new MatSpec { Albedo = new Col(0f, 0f, 0f), Gloss = 0f },
            ["hoodIn"] = new MatSpec { Albedo = Col.Hex("070508"), Gloss = 0f },
            ["eye"] = new MatSpec { Albedo = Col.Hex("ffa020"), Gloss = 0.6f, Emission = new Col(4f, 2.1f, 0.3f), Dynamic = true },
            ["grin"] = new MatSpec { Albedo = new Col(0f, 0f, 0f), Gloss = 0.3f, Emission = new Col(1.4f, 1.0f, 0.55f), Dynamic = true },
            ["skin"] = new MatSpec { Albedo = Col.Hex("737b60"), Gloss = 0.25f, Tex = "skin", Tile = 4f },
            ["nail"] = new MatSpec { Albedo = Col.Hex("1d1a12"), Gloss = 0.55f },
            ["leather"] = new MatSpec { Albedo = Col.Hex("50301a"), Gloss = 0.3f, Tex = "leather", Tile = 2f },
            ["strap"] = new MatSpec { Albedo = Col.Hex("2c1a0e"), Gloss = 0.3f, Tex = "leather", Tile = 3f },
            ["wood"] = new MatSpec { Albedo = Col.Hex("5b3a20"), Gloss = 0.2f, Tex = "wood", Tile = 1.6f },
            ["woodDark"] = new MatSpec { Albedo = Col.Hex("33231a"), Gloss = 0.15f, Tex = "wood", Tile = 2f },
            ["velvet"] = new MatSpec { Albedo = Col.Hex("5c0a17"), Gloss = 0.05f, Tex = "velvet", Tile = 2f },
            ["brass"] = new MatSpec { Albedo = Col.Hex("a8843a"), Gloss = 0.7f, Metal = 0.35f, Tex = "brass", Tile = 3f },
            ["iron"] = new MatSpec { Albedo = Col.Hex("2a2c2f"), Gloss = 0.5f, Metal = 0.3f, Tex = "grime", Tile = 3f },
            ["glass"] = new MatSpec { Albedo = Col.Hex("ffcf7a"), Gloss = 0.9f, Emission = new Col(2.4f, 1.45f, 0.5f), Dynamic = true },
            ["flame"] = new MatSpec { Albedo = Col.Hex("ffd27a"), Gloss = 0f, Emission = new Col(6f, 3.2f, 0.9f), Dynamic = true },
            ["paper"] = new MatSpec { Albedo = Col.Hex("d8c7a0"), Gloss = 0.05f, Tex = "paper", Tile = 1f },
            ["lamp"] = new MatSpec { Albedo = Col.Hex("2a1e0c"), Gloss = 0.8f, Emission = new Col(3.6f, 1.7f, 0.25f), Dynamic = true },
            ["pick"] = new MatSpec { Albedo = Col.Hex("0e2a26"), Gloss = 0.6f, Emission = new Col(0.35f, 2.6f, 2.0f), Dynamic = true },
            ["spot"] = new MatSpec { Albedo = Col.Hex("2a1e0c"), Gloss = 0.6f, Emission = new Col(2.6f, 1.3f, 0.2f), Dynamic = true },
            ["sack"] = new MatSpec { Albedo = Col.Hex("6a573a"), Gloss = 0.05f, Tex = "fabric", Tile = 4f },
            ["rope"] = new MatSpec { Albedo = Col.Hex("8a744d"), Gloss = 0.1f, Tex = "fabric", Tile = 6f },
            ["mote"] = new MatSpec { Albedo = Col.Hex("ffcc80"), Gloss = 0f, Emission = new Col(1.4f, 0.9f, 0.45f), Dynamic = true },
            ["atlas"] = new MatSpec { Albedo = new Col(1f, 1f, 1f), Gloss = 0.12f, Tex = "@atlas" },
            ["dial"] = new MatSpec { Albedo = Col.Hex("e3d6b5"), Gloss = 0.4f, Tex = "paper", Tile = 1f },
            // fallback goods
            ["gGreen"] = new MatSpec { Albedo = Col.Hex("2e7266"), Gloss = 0.35f, Tex = "grime", Tile = 4f },
            ["gPotion"] = new MatSpec { Albedo = Col.Hex("3fd65a"), Gloss = 0.85f, Emission = new Col(0.15f, 0.6f, 0.2f) },
            ["gBlue"] = new MatSpec { Albedo = Col.Hex("3f5a9a"), Gloss = 0.5f },
            ["gLight"] = new MatSpec { Albedo = Col.Hex("66ccff"), Gloss = 0.9f, Emission = new Col(0.3f, 0.9f, 1.4f) },
            ["gRed"] = new MatSpec { Albedo = Col.Hex("7a1c14"), Gloss = 0.3f },
            ["gYellow"] = new MatSpec { Albedo = Col.Hex("d9b326"), Gloss = 0.5f },
        };

        public static Node Build(int seed = 7, BakedModel sculpt = null)
        {
            var root = new Node("Vendor");
            BuildFigure(root, seed);
            BuildTrunk(root);
            BuildLantern(root);
            BuildTray(root);
            if (sculpt != null) ApplySculpt(root, sculpt);
            root.SaveRest();
            return root;
        }

        /// <summary>Puts the sculpted meshes on the rig and moves the face lights onto the sculpted hood's black interior.</summary>
        private static void ApplySculpt(Node root, BakedModel sculpt)
        {
            sculpt.ApplyTo(root);
            void Z(string name, float z) { var n = root.Find(name); if (n != null) n.Pos = new V3(n.Pos.x, n.Pos.y, z); }
            Z("EyeL", 0.198f); Z("EyeR", 0.198f); Z("Grin", 0.212f); Z("EyeGlow", 0.32f);
            // round glowing eyes, a little wider apart, like the reference sheets
            foreach (var e in new[] { "EyeL", "EyeR" })
            {
                var n = root.Find(e);
                if (n == null) continue;
                n.Pos = new V3(Math.Sign(n.Pos.x) * 0.058f, 0.005f, n.Pos.z);
                n.Rot = M3.Id;
                n.Scale = new V3(0.024f, 0.024f, 0.008f);
            }
        }

        // =====================================================================
        //  The figure
        // =====================================================================

        private static void BuildFigure(Node root, int seed)
        {
            var body = root.Empty("Body", V3.Zero);

            // ---- robe: a draped bell with deep folds and a ragged hem, leaning toward his goods ----
            float[] ys = { 0f, 0.05f, 0.18f, 0.38f, 0.6f, 0.8f, 0.95f, 1.06f };
            float[] rs = { 0.41f, 0.42f, 0.385f, 0.325f, 0.275f, 0.255f, 0.25f, 0.21f };
            var robe = Geo.Lathe(ys, rs, 40, (ring, th, p) =>
            {
                float h = p.y / 1.06f;
                float fold = 1f + 0.075f * Mathx.Sin(9f * th + 1.4f * Mathx.Sin(3f * th)) * (float)Math.Pow(1f - h, 1.4f);
                p.x *= fold; p.z *= fold * 0.82f;
                if (ring == 0) p.y += 0.05f * Mathx.Hash((int)(th * 40f / Mathx.Tau), seed) + 0.02f * Mathx.Sin(5f * th);
                p.z += 0.07f * h * h;            // leaning forward
                if (Mathx.Cos(th) < 0f) p.z -= 0.04f * h * (-Mathx.Cos(th)); // rounder back
                return p;
            }, uTile: 2.4f);
            body.Part("Robe", robe, "robe", V3.Zero);
            // inner dark layer under the hem, so you never see through the ragged edge
            body.Part("RobeInner", Geo.Lathe(new[] { 0.01f, 0.4f }, new[] { 0.36f, 0.27f }, 20).Flipped(), "hoodIn", V3.Zero, scale: new V3(1f, 1f, 0.82f));

            // pointed boot tips peeking out
            var boot = Geo.Sphere(1f, 10, 6).Warp(p => new V3(p.x * 0.055f, Math.Max(p.y, -0.2f) * 0.045f, p.z * 0.11f + (p.z > 0 ? p.z * p.z * 0.05f : 0f)));
            body.Part("BootL", boot, "strap", new V3(-0.12f, 0.035f, 0.34f), new V3(0f, -14f, 0f));
            body.Part("BootR", boot, "strap", new V3(0.13f, 0.035f, 0.32f), new V3(0f, 18f, 0f));

            // patches sewn on the robe
            body.Part("Patch1", Geo.Box(new V3(0.13f, 0.11f, 0.012f)), "patch", new V3(0.19f, 0.33f, 0.24f), new V3(-12f, 38f, 8f));
            body.Part("Patch2", Geo.Box(new V3(0.1f, 0.12f, 0.012f)), "patch2", new V3(-0.24f, 0.55f, 0.13f), new V3(-6f, -55f, -10f));

            // belt with pouches and keys
            var belt = Geo.Lathe(new[] { 0f, 0.055f }, new[] { 0.265f, 0.262f }, 32, (r, th, p) => { p.z *= 0.82f; p.z += 0.07f * 0.72f * 0.72f; return p; });
            body.Part("Belt", belt, "strap", new V3(0f, 0.74f, 0f));
            body.Part("Buckle", Geo.Box(new V3(0.07f, 0.06f, 0.015f)), "brass", new V3(0.02f, 0.77f, 0.26f), new V3(0f, 0f, 0f));
            var pouch = Geo.Sphere(1f, 12, 8).Warp(p => new V3(p.x * 0.07f, p.y * 0.08f - Math.Max(0f, -p.y) * 0.02f, p.z * 0.045f));
            body.Part("Pouch1", pouch, "leather", new V3(0.22f, 0.7f, 0.17f), new V3(0f, 45f, 0f));
            body.Part("Pouch2", pouch, "leather", new V3(-0.2f, 0.69f, 0.18f), new V3(0f, -40f, 6f), new V3(0.8f, 1.1f, 1f));
            var keys = body.Empty("Keys", new V3(0.08f, 0.73f, 0.255f), new V3(0f, 0f, 0f));
            keys.Part("Ring", Geo.Arc(0.022f, 0.0035f, 0f, 360f, 14, 4), "brass", V3.Zero);
            keys.Part("Key1", KeyMesh(), "brass", new V3(0f, -0.03f, 0.003f), new V3(0f, 0f, 8f));
            keys.Part("Key2", KeyMesh(), "iron", new V3(0.01f, -0.028f, -0.003f), new V3(0f, 0f, -18f), new V3(0.85f, 0.85f, 0.85f));

            // ---- chest: mantle, sack, arms, head (pivot at the waist so he can hunch and shake) ----
            var chest = body.Empty("Chest", new V3(0f, 1.12f, 0.02f), new V3(20f, 0f, 0f));
            var mantle = Geo.Lathe(new[] { -0.3f, -0.16f, -0.02f, 0.12f, 0.21f, 0.27f, 0.31f },
                                    new[] { 0.37f, 0.375f, 0.35f, 0.3f, 0.2f, 0.11f, 0.06f }, 36, (ring, th, p) =>
            {
                p.z *= 0.86f;
                float back = Math.Max(0f, -Mathx.Cos(th));
                float hump = 1f + 0.16f * back * Mathx.Smooth(1f - Math.Abs(p.y - 0.05f) / 0.25f);
                p.x *= hump; p.z *= hump;
                if (ring == 0)
                {
                    int s = (int)Math.Round(th / Mathx.Tau * 36f);
                    p.y -= (s % 2 == 0 ? 0.075f : 0.015f) * (0.6f + 0.8f * Mathx.Hash(s, seed + 1)); // tattered edge
                }
                return p;
            }, uTile: 2.2f);
            chest.Part("Mantle", mantle, "mantle", V3.Zero);
            chest.Part("MantleInner", Geo.Lathe(new[] { -0.36f, 0.1f }, new[] { 0.34f, 0.26f }, 20).Flipped(), "hoodIn", V3.Zero, scale: new V3(1f, 1f, 0.86f));
            chest.Part("Patch3", Geo.Box(new V3(0.1f, 0.09f, 0.012f)), "patch", new V3(-0.2f, 0.06f, 0.24f), new V3(-30f, -35f, 12f));

            // sack on his back, with a rolled blanket and a strap across the chest
            var sack = Geo.Sphere(1f, 18, 12).Warp(p =>
            {
                float lump = 1f + 0.12f * (Mathx.Noise(p.x * 3f + 5f, p.y * 3f + p.z * 2f, seed) - 0.5f) * 2f;
                return new V3(p.x * 0.24f * lump, p.y * 0.3f * lump - (p.y < 0 ? 0.04f * p.y : 0f), p.z * 0.17f * lump);
            });
            chest.Part("Sack", sack, "sack", new V3(0.02f, 0.02f, -0.36f), new V3(-8f, 6f, 4f));
            chest.Part("SackTie", Geo.Cylinder(0.05f, 0.05f, 12, true, 0.035f), "rope", new V3(0.02f, 0.31f, -0.38f), new V3(-12f, 0f, 0f));
            chest.Part("Bedroll", Geo.Cylinder(0.075f, 0.46f, 16), "patch2", new V3(-0.23f, 0.3f, -0.33f), new V3(0f, 0f, -84f));
            chest.Part("Strap", Geo.Tube(new[] { new V3(0.2f, 0.2f, -0.2f), new V3(0.26f, 0.15f, 0.05f), new V3(0.12f, 0.0f, 0.29f), new V3(-0.12f, -0.2f, 0.31f), new V3(-0.3f, -0.3f, 0.05f) },
                new[] { 0.016f, 0.016f, 0.016f, 0.016f, 0.016f }, 6, true, 1f, 0.35f), "strap", V3.Zero);

            // ---- head: deep pointed hood, black void, almond amber eyes, a grin that shows when he snickers ----
            var neck = chest.Empty("Neck", new V3(0f, 0.25f, 0.14f), new V3(-10f, 0f, 0f));
            var head = neck.Empty("Head", new V3(0f, 0.13f, 0.05f));
            BuildHood(head, seed);

            // ---- arms ----
            BuildArm(chest, "R", new V3(0.27f, 0.12f, 0.04f));
            BuildArm(chest, "L", new V3(-0.27f, 0.12f, 0.04f));
        }

        private static Func<int, float, V3, V3> HoodWarp()
        {
            return (ring, th, p) =>
            {
                float h = Mathx.Clamp01((p.y + 0.2f) / 0.52f);
                p.z *= 1.12f;
                p.z -= 0.16f * h * h * h;     // the tip droops back
                p.x *= 1f - 0.1f * h;
                p.z += 0.03f;
                return p;
            };
        }

        private static readonly float[] HoodYs = { -0.2f, -0.1f, 0.02f, 0.12f, 0.2f, 0.26f, 0.32f };
        private static readonly float[] HoodRs = { 0.2f, 0.215f, 0.215f, 0.19f, 0.14f, 0.075f, 0.008f };

        private static float HoodR(float y)
        {
            for (int i = 1; i < HoodYs.Length; i++)
                if (y <= HoodYs[i])
                    return Mathx.Lerp(HoodRs[i - 1], HoodRs[i], (y - HoodYs[i - 1]) / (HoodYs[i] - HoodYs[i - 1]));
            return HoodRs[HoodRs.Length - 1];
        }

        /// <summary>Half-width (degrees) of the face opening at height y: a pointed arch.</summary>
        private static float OpeningHalf(float y)
        {
            float k = (y + 0.2f) / 0.36f;
            if (k < 0f || k > 1f) return 0f;
            return 50f * (float)Math.Pow(1f - k * k, 0.55f);
        }

        private static void BuildHood(Node head, int seed)
        {
            const int rings = 22, seg = 40;
            var ys = new float[rings];
            var rs = new float[rings];
            for (int i = 0; i < rings; i++)
            {
                ys[i] = Mathx.Lerp(-0.2f, 0.32f, i / (float)(rings - 1));
                rs[i] = HoodR(ys[i]);
            }
            var warp = HoodWarp();
            bool Keep(int ring, int s)
            {
                float th = (s + 0.5f) / seg * Mathx.Tau;
                float a = Math.Abs(th > Mathx.Tau / 2f ? th - Mathx.Tau : th) / Mathx.Deg; // 0 = front
                float y = (ys[ring] + ys[ring + 1]) * 0.5f;
                return a > OpeningHalf(y);
            }
            var hood = Geo.Lathe(ys, rs, seg, warp, Keep, uTile: 1.6f);
            head.Part("Hood", hood, "mantle", V3.Zero);
            head.Part("HoodIn", Geo.Lathe(ys, rs, seg, warp, Keep).Flipped(), "hoodIn", V3.Zero, scale: new V3(0.97f, 0.99f, 0.97f));

            // thick rolled brim around the face opening
            var brimPts = new List<V3>();
            V3 OnHood(float y, float deg)
            {
                float th = deg * Mathx.Deg;
                float r = HoodR(y) + 0.006f;
                return warp(0, th, new V3(Mathx.Sin(th) * r, y, Mathx.Cos(th) * r));
            }
            const int half = 12;
            for (int i = 0; i <= half; i++) { float y = Mathx.Lerp(-0.2f, 0.158f, i / (float)half); brimPts.Add(OnHood(y, -OpeningHalf(y) - 3f)); }
            for (int i = half - 1; i >= 0; i--) { float y = Mathx.Lerp(-0.2f, 0.158f, i / (float)half); brimPts.Add(OnHood(y, OpeningHalf(y) + 3f)); }
            var radii = new float[brimPts.Count];
            for (int i = 0; i < radii.Length; i++) radii[i] = 0.02f;
            head.Part("Brim", Geo.Tube(brimPts.ToArray(), radii, 8), "mantle", V3.Zero);

            // the void inside, and what lives in it
            head.Part("Face", Geo.Sphere(1f, 16, 10), "void", new V3(0f, -0.04f, -0.02f), default, new V3(0.165f, 0.19f, 0.14f));
            var eyeMesh = Geo.Sphere(1f, 12, 8);
            head.Part("EyeL", eyeMesh, "eye", new V3(-0.056f, 0.0f, 0.112f), new V3(0f, -18f, -13f), new V3(0.03f, 0.011f, 0.008f)).CastShadows = false;
            head.Part("EyeR", eyeMesh, "eye", new V3(0.056f, 0.0f, 0.112f), new V3(0f, 18f, 13f), new V3(0.03f, 0.011f, 0.008f)).CastShadows = false;
            var glow = head.Empty("EyeGlow", new V3(0f, 0f, 0.26f));
            glow.Light = new LightSpec { Color = new Col(1f, 0.55f, 0.1f), Range = 0.8f, Intensity = 0.9f };

            var grin = head.Empty("Grin", new V3(0f, -0.08f, 0.1f));
            grin.Part("Smile", Geo.Arc(0.07f, 0.004f, 200f, 340f, 18, 4), "grin", V3.Zero).CastShadows = false;
            for (int i = 0; i < 7; i++)
            {
                float a = Mathx.Lerp(212f, 328f, i / 6f) * Mathx.Deg;
                var tooth = grin.Part("Tooth" + i, Geo.Box(new V3(0.008f, 0.016f, 0.004f)), "grin",
                    new V3(Mathx.Cos(a) * 0.07f, Mathx.Sin(a) * 0.07f + 0.009f, 0.002f), new V3(0f, 0f, a / Mathx.Deg - 270f));
                tooth.CastShadows = false;
            }
        }

        private static void BuildArm(Node chest, string side, V3 shoulderPos)
        {
            float sx = side == "R" ? 1f : -1f;
            var shoulder = chest.Empty("Shoulder" + side, shoulderPos);
            var upper = shoulder.Empty("Upper" + side, V3.Zero);
            float ul = VendorRig.UpperLen, fl = VendorRig.ForeLen;
            upper.Part("Sleeve" + side + "U", Geo.Tube(new[] { new V3(0, 0, -0.04f), new V3(0, -0.005f, ul * 0.5f), new V3(0, 0, ul + 0.02f) },
                new[] { 0.085f, 0.075f, 0.07f }, 14, true, 2f), "mantle", V3.Zero);
            var fore = upper.Empty("Fore" + side, new V3(0f, 0f, VendorRig.UpperLen));
            // bell sleeve: flares and frays at the wrist
            var sleeve = Geo.Tube(new[] { new V3(0, 0, -0.02f), new V3(0, 0, fl * 0.4f), new V3(0, 0, fl * 0.68f), new V3(0, 0, fl * 0.88f) },
                new[] { 0.068f, 0.07f, 0.08f, 0.088f }, 16, false, 2f);
            sleeve.Warp(p => p.z > fl * 0.85f ? new V3(p.x, p.y, p.z + 0.03f * Mathx.Hash((int)(Math.Atan2(p.y, p.x) * 5f + 20f), side == "R" ? 3 : 4)) : p);
            fore.Part("Sleeve" + side + "F", sleeve, "robe", V3.Zero);
            fore.Part("Sleeve" + side + "In", sleeve.Flipped(), "mantle", V3.Zero, scale: new V3(0.96f, 0.96f, 1f));
            var wrist = fore.Empty("Hand" + side, new V3(0f, 0f, VendorRig.ForeLen));
            BuildHand(wrist, side, sx);
        }

        private static void BuildHand(Node hand, string side, float sx)
        {
            // bony palm, long fingers with dark nails. Hand frame: fingers along +Z, back of the hand +Y, thumb toward -X*sx.
            hand.Part("Wrist", Geo.Cylinder(0.022f, 0.06f, 10, true, 0.026f), "skin", new V3(0f, 0f, -0.04f), new V3(90f, 0f, 0f));
            var palm = Geo.Sphere(1f, 12, 8).Warp(p => new V3(p.x * 0.042f, p.y * 0.017f, p.z * 0.05f + (p.z > 0 ? 0.01f : 0f)));
            hand.Part("Palm", palm, "skin", new V3(0f, 0f, 0.035f));
            float[] lens = { 0.06f, 0.07f, 0.066f, 0.052f };
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.027f + i * 0.018f) * sx;
                var f = hand.Empty($"Finger{side}{i}", new V3(x, 0.002f, 0.075f), new V3(6f, (i - 1.5f) * 4f * sx, 0f));
                BuildFinger(f, lens[i], side, i);
            }
            var thumb = hand.Empty($"Finger{side}T", new V3(-0.035f * sx, -0.006f, 0.03f), new V3(18f, -48f * sx, 0f));
            BuildFinger(thumb, 0.048f, side, 9);
        }

        private static void BuildFinger(Node f, float len, string side, int i)
        {
            float a = len * 0.55f, b = len * 0.45f;
            f.Part("P1", Geo.Tube(new[] { V3.Zero, new V3(0, 0, a * 0.5f), new V3(0, 0, a) }, new[] { 0.0085f, 0.0075f, 0.0072f }, 7, true), "skin", V3.Zero);
            var j = f.Empty($"J{side}{i}", new V3(0f, 0f, a), new V3(18f, 0f, 0f));
            j.Part("P2", Geo.Tube(new[] { V3.Zero, new V3(0, 0, b * 0.6f), new V3(0, -0.001f, b) }, new[] { 0.0072f, 0.0064f, 0.0045f }, 7, true), "skin", V3.Zero);
            j.Part("Nail", Geo.Cylinder(0.0042f, 0.016f, 6, true, 0.0005f), "nail", new V3(0f, 0.001f, b - 0.002f), new V3(80f, 0f, 0f));
        }

        private static MeshData KeyMesh()
        {
            var m = Geo.Arc(0.009f, 0.0025f, 0f, 360f, 10, 4);
            m.Append(Geo.Box(new V3(0.004f, 0.045f, 0.003f)), new V3(0f, -0.03f, 0f), M3.Id, V3.One);
            m.Append(Geo.Box(new V3(0.01f, 0.006f, 0.003f)), new V3(0.006f, -0.048f, 0f), M3.Id, V3.One);
            m.Smooth = false;
            return m;
        }

        // =====================================================================
        //  The display trunk
        // =====================================================================

        private static void BuildTrunk(Node root)
        {
            var trunk = root.Empty("Trunk", Layout.Trunk);
            float w = Layout.TrunkWidth, d = Layout.TrunkDepth, top = Layout.TrunkTop;
            const float legH = 0.4f;
            float baseH = top - legH;

            // folding stand
            for (int sx = -1; sx <= 1; sx += 2)
            {
                trunk.Part("LegA" + sx, Geo.Box(new V3(0.035f, 0.46f, 0.035f)), "woodDark", new V3(sx * (w / 2f - 0.1f), legH / 2f, 0f), new V3(28f, 0f, 0f));
                trunk.Part("LegB" + sx, Geo.Box(new V3(0.035f, 0.46f, 0.035f)), "woodDark", new V3(sx * (w / 2f - 0.14f), legH / 2f, 0f), new V3(-28f, 0f, 0f));
                trunk.Part("Pin" + sx, Geo.Cylinder(0.012f, 0.08f, 8), "iron", new V3(sx * (w / 2f - 0.12f) - 0.04f, legH / 2f, 0f), new V3(0f, 0f, 90f));
            }
            trunk.Part("Bar", Geo.Box(new V3(w - 0.2f, 0.025f, 0.025f)), "woodDark", new V3(0f, 0.1f, 0.09f));

            // the case
            trunk.Part("Case", Geo.Box(new V3(w, baseH, d), 1f), "wood", new V3(0f, legH + baseH / 2f, 0f));
            trunk.Part("Velvet", Geo.Box(new V3(w - 0.06f, 0.01f, d - 0.06f), 2f), "velvet", new V3(0f, top - 0.002f, 0f));
            trunk.Part("RimF", Geo.Box(new V3(w + 0.01f, 0.03f, 0.03f)), "leather", new V3(0f, top - 0.012f, d / 2f - 0.012f));
            trunk.Part("RimB", Geo.Box(new V3(w + 0.01f, 0.03f, 0.03f)), "leather", new V3(0f, top - 0.012f, -d / 2f + 0.012f));
            trunk.Part("RimL", Geo.Box(new V3(0.03f, 0.03f, d)), "leather", new V3(-w / 2f + 0.012f, top - 0.012f, 0f));
            trunk.Part("RimR", Geo.Box(new V3(0.03f, 0.03f, d)), "leather", new V3(w / 2f - 0.012f, top - 0.012f, 0f));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    trunk.Part($"Corner{sx}{sz}", Geo.Box(new V3(0.05f, baseH + 0.01f, 0.05f)), "brass", new V3(sx * (w / 2f - 0.02f), legH + baseH / 2f, sz * (d / 2f - 0.02f)));
            trunk.Part("StrapL", Geo.Box(new V3(0.05f, baseH + 0.012f, d + 0.012f)), "strap", new V3(-0.3f, legH + baseH / 2f, 0f));
            trunk.Part("StrapR", Geo.Box(new V3(0.05f, baseH + 0.012f, d + 0.012f)), "strap", new V3(0.3f, legH + baseH / 2f, 0f));
            trunk.Part("Clasp", Geo.Box(new V3(0.06f, 0.07f, 0.02f)), "brass", new V3(0f, top - 0.05f, d / 2f + 0.005f));

            // gauge on the front: the needle counts down a deal
            var gauge = trunk.Empty("Gauge", new V3(0.3f, legH + baseH / 2f + 0.005f, d / 2f + 0.012f));
            gauge.Part("GaugeRim", Geo.Cylinder(0.075f, 0.018f, 24, true), "brass", V3.Zero, new V3(90f, 0f, 0f));
            gauge.Part("GaugeFace", Geo.Disc(0.064f, 24), "dial", new V3(0f, 0f, 0.0185f), new V3(90f, 0f, 0f));
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathx.Lerp(120f, -120f, i / 6f);
                var t = gauge.Empty("Tick" + i, new V3(0f, 0f, 0.019f), new V3(0f, 0f, a));
                t.Part("T", Geo.Box(new V3(0.004f, 0.012f, 0.002f)), i == 0 ? "gRed" : "iron", new V3(0f, 0.05f, 0f));
            }
            var needle = gauge.Empty("Needle", new V3(0f, 0f, 0.022f), new V3(0f, 0f, -120f));
            needle.Part("N", Geo.Box(new V3(0.005f, 0.055f, 0.003f)), "gRed", new V3(0f, 0.024f, 0f));
            needle.Part("Hub", Geo.Cylinder(0.008f, 0.006f, 10), "brass", V3.Zero, new V3(90f, 0f, 0f));
            var gaugeText = gauge.Empty("GaugeLabel", new V3(0f, -0.032f, 0.021f));
            gaugeText.Text = new TextSpec { Text = "DEAL", Size = 0.014f, Color = Col.Hex("2b1d10"), Bold = true };

            // the open lid, hinged at the back; its inside faces the customer
            var lid = trunk.Empty("Lid", Layout.Hinge - Layout.Trunk, new V3(Layout.LidOpen, 0f, 0f));
            lid.Part("LidBox", Geo.Box(new V3(w, 0.07f, d), 1f), "wood", new V3(0f, 0.035f, d / 2f));
            lid.Part("LidLining", Geo.Box(new V3(w - 0.06f, 0.008f, d - 0.06f), 2f), "velvet", new V3(0f, -0.002f, d / 2f));
            lid.Part("LidStrapL", Geo.Box(new V3(0.05f, 0.074f, d + 0.01f)), "strap", new V3(-0.3f, 0.035f, d / 2f));
            lid.Part("LidStrapR", Geo.Box(new V3(0.05f, 0.074f, d + 0.01f)), "strap", new V3(0.3f, 0.035f, d / 2f));
            for (int sx = -1; sx <= 1; sx += 2)
                lid.Part("LidCorner" + sx, Geo.Box(new V3(0.05f, 0.078f, 0.05f)), "brass", new V3(sx * (w / 2f - 0.02f), 0.035f, d - 0.02f));
            // painted sign on the inside of the lid
            var sign = lid.Empty("Sign", new V3(0f, -0.008f, d - 0.05f), new V3(90f, 0f, 0f));
            sign.Text = new TextSpec { Text = "NO REFUNDS", Size = 0.032f, Color = Col.Hex("8c6a2a"), Bold = true };
            // two iron hooks for the weapon
            lid.Part("HookA", Geo.Cylinder(0.006f, 0.04f, 6), "iron", new V3(-0.16f, -0.02f, 0.16f), new V3(0f, 0f, 0f));
            lid.Part("HookB", Geo.Cylinder(0.006f, 0.04f, 6), "iron", new V3(0.16f, -0.02f, 0.16f), new V3(0f, 0f, 0f));

            // goods slots (positions shared with the game rules through Layout)
            var goods = root.Empty("Goods", V3.Zero);
            for (int c = 0; c < Layout.Slots; c++)
            {
                var slot = goods.Empty("Slot" + c, Layout.SlotBase(c));
                if (c == Layout.LidSlot) slot.Rot = Layout.LidRot * M3.AxisX(180f);   // lies flat against the lid, facing the customer
                // brass ring under each item, glows when you pick it
                var ring = slot.Part("Spot" + c, Geo.Arc(0.075f, 0.006f, 0f, 360f, 24, 5), "spot", new V3(0f, 0.004f, 0f), new V3(90f, 0f, 0f));
                ring.CastShadows = false;
                if (c == Layout.LidSlot) ring.Scale = new V3(2.8f, 1f, 0.55f);
                if (c == Layout.LongSlot) ring.Scale = new V3(1f, 1f, 1.9f);
                // your pick: a second, teal ring and a small diamond spinning above the item
                var pick = slot.Part("Pick" + c, Geo.Arc(0.092f, 0.008f, 0f, 360f, 28, 5), "pick", new V3(0f, 0.006f, 0f), new V3(90f, 0f, 0f));
                pick.CastShadows = false;
                if (c == Layout.LidSlot) pick.Scale = new V3(2.6f, 1f, 0.6f);
                if (c == Layout.LongSlot) pick.Scale = new V3(1f, 1f, 1.75f);
                var mark = slot.Part("PickMark" + c, Geo.Sphere(1f, 4, 2), "pick", c == Layout.LidSlot ? new V3(0f, 0.04f, 0.0f) : new V3(0f, c == Layout.LongSlot ? 0.16f : 0.24f, 0f), default, new V3(0.018f, 0.03f, 0.018f));
                mark.CastShadows = false;
                var stand = slot.Empty("Goods" + c, new V3(0f, 0.008f, 0f));
                stand.Add(FallbackGoods(c));

                // price tag: a paper label on a string
                var tagPos = c == Layout.LidSlot ? Layout.LidPoint(new V3(-0.4f, -0.02f, 0.1f)) : Layout.SlotBase(c) + new V3(0.0f, 0.0f, c == Layout.LongSlot ? 0.16f : 0.12f);
                var tag = goods.Empty("Tag" + c, tagPos, c == Layout.LidSlot ? new V3(-12f, 0f, 8f) : new V3(-62f, 0f, (c % 2 == 0 ? 6f : -5f)));
                tag.Part("Card", Geo.Extrude(new[] { -0.045f, -0.024f, 0.045f, -0.024f, 0.045f, 0.024f, -0.03f, 0.024f, -0.052f, 0f }, 0.003f), "paper", V3.Zero);
                tag.Part("Hole", Geo.Arc(0.005f, 0.0015f, 0f, 360f, 8, 3), "brass", new V3(-0.037f, 0f, 0.002f));
                var txt = tag.Empty("Price" + c, new V3(0.006f, 0f, 0.0025f));
                txt.Text = new TextSpec { Text = "$0.0K", Size = 0.026f, Color = Col.Hex("2a1a0c"), Bold = true };
            }
        }

        /// <summary>Simple stand-in for each category, used when the real item model cannot be shown.</summary>
        public static Node FallbackGoods(int cat)
        {
            var n = new Node("Fallback" + cat);
            switch (cat)
            {
                case 0: // grenade
                    n.Part("G{cat}Body", Geo.Sphere(0.045f, 14, 10).Warp(p => new V3(p.x, p.y * 1.15f, p.z)), "gGreen", new V3(0f, 0.052f, 0f));
                    n.Part("G{cat}Cap", Geo.Cylinder(0.017f, 0.02f, 10), "iron", new V3(0f, 0.1f, 0f));
                    n.Part("G{cat}Lever", Geo.Box(new V3(0.008f, 0.05f, 0.014f)), "iron", new V3(0.022f, 0.088f, 0f), new V3(0f, 0f, -24f));
                    n.Part("G{cat}Pin", Geo.Arc(0.012f, 0.002f, 0f, 360f, 10, 3), "brass", new V3(-0.02f, 0.11f, 0f), new V3(0f, 90f, 0f));
                    break;
                case 1: // potion
                    n.Part("G{cat}Flask", Geo.Lathe(new[] { 0f, 0.01f, 0.05f, 0.08f, 0.1f, 0.13f }, new[] { 0.03f, 0.042f, 0.045f, 0.03f, 0.014f, 0.014f }, 16, capBottom: true), "gPotion", V3.Zero);
                    n.Part("G{cat}Cork", Geo.Cylinder(0.016f, 0.025f, 10), "leather", new V3(0f, 0.125f, 0f));
                    break;
                case 2: // drone
                    n.Part("G{cat}Hull", Geo.Box(new V3(0.09f, 0.03f, 0.09f)), "gBlue", new V3(0f, 0.03f, 0f), new V3(0f, 45f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        var a = M3.AxisY(45f + 90f * i) * new V3(0.075f, 0f, 0f);
                        n.Part("G{cat}Rotor" + i, Geo.Cylinder(0.032f, 0.004f, 14), "iron", a + new V3(0f, 0.05f, 0f));
                        n.Part("G{cat}Arm" + i, Geo.Box(new V3(0.07f, 0.008f, 0.01f)), "iron", a * 0.5f + new V3(0f, 0.04f, 0f), new V3(0f, -45f - 90f * i, 0f));
                    }
                    n.Part("G{cat}Lens", Geo.Sphere(0.014f, 10, 8), "gLight", new V3(0f, 0.03f, 0.05f));
                    break;
                case 3: // weapon: lies flat along the trunk's depth, head toward the customer
                    var w = n.Empty("G{cat}Flat", new V3(0f, 0.02f, 0f), new V3(0f, -90f, 0f));
                    w.Scale = new V3(0.5f, 0.5f, 0.5f);
                    w.Part("G{cat}Shaft", Geo.Cylinder(0.014f, 0.34f, 10), "woodDark", new V3(-0.18f, 0f, 0.015f), new V3(0f, 0f, -90f));
                    w.Part("G{cat}Head", Geo.Box(new V3(0.1f, 0.07f, 0.04f)), "iron", new V3(0.18f, 0f, 0.02f));
                    w.Part("G{cat}Grip", Geo.Cylinder(0.017f, 0.09f, 10), "gRed", new V3(-0.18f, 0f, 0.015f), new V3(0f, 0f, -90f));
                    break;
                default: // gadget
                    n.Part("G{cat}Box", Geo.Box(new V3(0.07f, 0.06f, 0.07f)), "gYellow", new V3(0f, 0.03f, 0f));
                    n.Part("G{cat}Led", Geo.Sphere(0.012f, 8, 6), "gLight", new V3(0f, 0.065f, 0f));
                    n.Part("G{cat}Ant", Geo.Cylinder(0.003f, 0.06f, 6), "iron", new V3(0.022f, 0.06f, 0.022f));
                    break;
            }
            return n;
        }

        // =====================================================================
        //  Lantern and tray
        // =====================================================================

        private static void BuildLantern(Node root)
        {
            // crooked iron pole clamped to the trunk's front corner
            V3 c0 = new V3(-0.5f, 0.42f, 0.86f);
            var pole = new[] { c0, c0 + new V3(-0.01f, 0.4f, 0.005f), new V3(-0.53f, 1.22f, 0.88f), new V3(-0.56f, 1.36f, 0.9f), new V3(-0.64f, 1.41f, 0.95f), Layout.LanternHook + new V3(0f, 0.03f, 0f) };
            root.Part("Pole", Geo.Tube(pole, new[] { 0.014f, 0.013f, 0.012f, 0.011f, 0.01f, 0.008f }, 8), "iron", V3.Zero);
            root.Part("Clamp1", Geo.Box(new V3(0.05f, 0.04f, 0.05f)), "iron", new V3(-0.5f, 0.5f, 0.86f));
            root.Part("Clamp2", Geo.Box(new V3(0.05f, 0.04f, 0.05f)), "iron", new V3(-0.505f, 0.6f, 0.862f));
            var pivot = root.Empty("LanternPivot", Layout.LanternHook);
            pivot.Part("Chain", Geo.Cylinder(0.003f, 0.07f, 5), "iron", new V3(0f, -0.07f, 0f));
            pivot.Part("Hook", Geo.Arc(0.012f, 0.003f, 180f, 520f, 10, 4), "iron", new V3(0f, 0.012f, 0f), new V3(0f, 90f, 0f));
            var l = pivot.Empty("Lantern", new V3(0f, -0.405f, 0f), new V3(0f, 25f, 0f));
            l.Part("Base", Geo.Cylinder(0.085f, 0.03f, 8, true, 0.075f), "iron", V3.Zero);
            l.Part("Glass", Geo.Cylinder(0.058f, 0.2f, 8, true), "glass", new V3(0f, 0.03f, 0f)).CastShadows = false;
            for (int i = 0; i < 4; i++)
            {
                var a = M3.AxisY(45f + 90f * i) * new V3(0.07f, 0f, 0f);
                l.Part("Post" + i, Geo.Box(new V3(0.012f, 0.22f, 0.012f)), "iron", a + new V3(0f, 0.14f, 0f));
            }
            for (int i = 0; i < 4; i++)
            {
                var r = l.Empty("Wire" + i, new V3(0f, 0.13f, 0f), new V3(0f, 90f * i, 0f));
                r.Part("W", Geo.Box(new V3(0.004f, 0.004f, 0.14f)), "iron", new V3(0.062f, 0f, 0f), new V3(0f, 0f, 0f));
            }
            l.Part("Roof", Geo.Cylinder(0.088f, 0.08f, 8, true, 0.02f), "iron", new V3(0f, 0.245f, 0f));
            l.Part("Cap", Geo.Cylinder(0.022f, 0.03f, 8), "iron", new V3(0f, 0.32f, 0f));
            l.Part("Handle", Geo.Arc(0.06f, 0.005f, 0f, 180f, 12, 4), "iron", new V3(0f, 0.335f, 0f));
            var flame = l.Empty("Flame", new V3(0f, 0.12f, 0f));
            flame.Part("Wick", Geo.Cylinder(0.006f, 0.02f, 6), "nail", new V3(0f, -0.04f, 0f));
            flame.Part("Fire", Geo.Sphere(1f, 10, 8).Warp(p => new V3(p.x * 0.014f, p.y * 0.03f + (p.y > 0 ? p.y * p.y * 0.012f : 0f), p.z * 0.014f)), "flame", V3.Zero).CastShadows = false;
            flame.Light = new LightSpec { Color = new Col(1f, 0.66f, 0.3f), Range = 6f, Intensity = 1.3f, Shadows = true };

            // dust motes drifting in the light
            var motes = root.Empty("Motes", Layout.LanternHook + new V3(0.35f, -0.35f, -0.1f));
            var moteMesh = Geo.Sphere(0.0035f, 6, 4);
            for (int i = 0; i < 12; i++)
                motes.Part("Mote" + i, moteMesh, "mote", V3.Zero).CastShadows = false;
        }

        private static void BuildTray(Node root)
        {
            var t = root.Empty("Tray", Layout.Tray);
            float r = Layout.TrayRadius;
            t.Part("Plate", Geo.Cylinder(r - 0.02f, 0.012f, 40), "woodDark", V3.Zero);
            t.Part("Felt", Geo.Disc(r - 0.05f, 40), "velvet", new V3(0f, 0.0125f, 0f));
            t.Part("Rim", Geo.Arc(r - 0.015f, 0.016f, 0f, 360f, 48, 6), "brass", new V3(0f, 0.016f, 0f), new V3(90f, 0f, 0f));
            // engraved coin in the middle
            t.Part("Coin", Geo.Cylinder(0.08f, 0.004f, 24), "brass", new V3(0f, 0.013f, 0f));
            t.Part("CoinMark", Geo.Box(new V3(0.012f, 0.002f, 0.09f)), "woodDark", new V3(0f, 0.0175f, 0f), new V3(0f, 0f, 0f));
            t.Part("CoinMark2", Geo.Box(new V3(0.05f, 0.002f, 0.012f)), "woodDark", new V3(0f, 0.0175f, 0.02f), new V3(0f, 0f, 0f));
            t.Part("CoinMark3", Geo.Box(new V3(0.05f, 0.002f, 0.012f)), "woodDark", new V3(0f, 0.0175f, -0.02f), new V3(0f, 0f, 0f));
            // the countdown lamps
            for (int i = 0; i < VendorRig.TrayLamps; i++)
            {
                float a = i / (float)VendorRig.TrayLamps * Mathx.Tau;
                var lamp = t.Part("Lamp" + i, Geo.Sphere(0.016f, 8, 6), "lamp", new V3(Mathx.Sin(a) * (r - 0.015f), 0.035f, Mathx.Cos(a) * (r - 0.015f)));
                lamp.CastShadows = false;
                t.Part("LampCup" + i, Geo.Cylinder(0.02f, 0.014f, 8), "brass", new V3(Mathx.Sin(a) * (r - 0.015f), 0.022f, Mathx.Cos(a) * (r - 0.015f)));
            }
            var tl = t.Empty("TrayGlow", new V3(0f, 0.25f, 0f));
            tl.Light = new LightSpec { Color = new Col(1f, 0.6f, 0.15f), Range = 1.6f, Intensity = 0f };
        }
    }
}
