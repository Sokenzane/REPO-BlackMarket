using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BlackMarket.Model;

static class Program
{
    static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        string outDir = args[0];
        if (args.Length > 1 && args[1] == "rest")
        {
            Directory.CreateDirectory(outDir);
            var r = VendorModel.Build();
            var sbr = new StringBuilder("{");
            bool f1 = true;
            foreach (var n in r.All())
            {
                if (n.Parent == null) continue;
                V3 o = n.ToRoot(V3.Zero); M3 R = n.RootRot();
                if (!f1) sbr.Append(',');
                f1 = false;
                sbr.Append($"\"{n.Name}\":[{o.x},{o.y},{o.z},{R.X.x},{R.X.y},{R.X.z},{R.Y.x},{R.Y.y},{R.Y.z},{R.Z.x},{R.Z.y},{R.Z.z}]");
            }
            sbr.Append("}");
            File.WriteAllText(Path.Combine(outDir, "rest.json"), sbr.ToString());
            Console.WriteLine("rest ok");
            return;
        }
        if (args.Length > 1 && args[1] == "clip") { Clip.Run(); return; }
        int selected = args.Length > 1 ? int.Parse(args[1]) : -1;
        float tray = args.Length > 2 ? float.Parse(args[2], CultureInfo.InvariantCulture) : -1f;
        float snicker = args.Length > 3 ? float.Parse(args[3], CultureInfo.InvariantCulture) : 99f;
        float time = args.Length > 4 ? float.Parse(args[4], CultureInfo.InvariantCulture) : 2f;
        Directory.CreateDirectory(outDir);
        BakedModel sculpt = null;
        string sd = Environment.GetEnvironmentVariable("BK_SCULPT");
        if (!string.IsNullOrEmpty(sd))
            using (var a = File.OpenRead(Path.Combine(sd, "vendor_mesh.bin.gz"))) using (var b = File.OpenRead(Path.Combine(sd, "vendor_atlas.bin.gz"))) sculpt = BakedModel.Load(a, b);
        var root = VendorModel.Build(7, sculpt);
        var rig = new VendorRig(root);
        var inp = new RigInput { HasLook = true, LookAt = new V3(0.5f, 1.35f, 3.2f), Selected = selected, TrayProgress = tray, TrayTarget = selected, SnickerAge = snicker, Near = Environment.GetEnvironmentVariable("BK_NEAR") != "0" };
        string[] prices = { "$2.1K", "$5.4K", "$11K", "$7.8K", "$3.3K" };
        for (int c = 0; c < 5; c++) { inp.Stocked[c] = true; inp.Prices[c] = prices[c]; }
        // settle animation
        for (int f = 0; f < 240; f++) { inp.Time = time - (240 - f) / 60f; inp.SnickerAge = snicker - (240 - f) / 60f; if (inp.SnickerAge < 0) inp.SnickerAge = 99f; rig.Update(inp); }
        inp.SnickerAge = snicker; inp.Time = time; rig.Update(inp);

        var sb = new StringBuilder();
        sb.Append("{\"objects\":[");
        bool first = true;
        foreach (var n in root.All())
        {
            if (!VisibleChain(n)) continue;
            if (n.Mesh == null && n.Light == null && n.Text == null) continue;
            // world matrix
            V3 o = n.ToRoot(V3.Zero), ex = n.ToRoot(V3.Right) - o, ey = n.ToRoot(V3.Up) - o, ez = n.ToRoot(V3.Fwd) - o;
            if (!first) sb.Append(',');
            first = false;
            sb.Append("{\"name\":\"").Append(n.Name).Append("\",");
            sb.Append($"\"m\":[{o.x},{o.y},{o.z},{ex.x},{ex.y},{ex.z},{ey.x},{ey.y},{ey.z},{ez.x},{ez.y},{ez.z}],");
            sb.Append($"\"glow\":{n.Glow},\"shadow\":{(n.CastShadows ? "true" : "false")},");
            if (n.Mesh != null)
            {
                sb.Append("\"mat\":\"").Append(n.Mat).Append("\",\"smooth\":").Append(n.Mesh.Smooth ? "true" : "false").Append(',');
                sb.Append("\"v\":[").Append(string.Join(",", n.Mesh.V.Select(v => $"{v.x:0.#####},{v.y:0.#####},{v.z:0.#####}"))).Append("],");
                sb.Append("\"uv\":[").Append(string.Join(",", n.Mesh.UV.Select(u => u.ToString("0.####")))).Append("],");
                sb.Append("\"t\":[").Append(string.Join(",", n.Mesh.T)).Append("],");
                if (n.Mesh.N != null) sb.Append("\"n\":[").Append(string.Join(",", n.Mesh.N.Select(v => $"{v.x:0.####},{v.y:0.####},{v.z:0.####}"))).Append("],");
            }
            if (n.Light != null) sb.Append($"\"light\":[{n.Light.Color.r},{n.Light.Color.g},{n.Light.Color.b},{n.Light.Range},{n.Light.Intensity}],");
            if (n.Text != null) sb.Append($"\"text\":\"{n.Text.Text}\",\"tsize\":{n.Text.Size},\"tcol\":[{n.Text.Color.r},{n.Text.Color.g},{n.Text.Color.b}],");
            sb.Append("\"x\":0}");
        }
        sb.Append("],\"mats\":{");
        sb.Append(string.Join(",", VendorModel.Materials.Select(kv =>
            $"\"{kv.Key}\":{{\"a\":[{kv.Value.Albedo.r},{kv.Value.Albedo.g},{kv.Value.Albedo.b}],\"g\":{kv.Value.Gloss},\"m\":{kv.Value.Metal},\"e\":[{kv.Value.Emission.r},{kv.Value.Emission.g},{kv.Value.Emission.b}],\"tex\":\"{kv.Value.Tex}\",\"tile\":{kv.Value.Tile},\"dyn\":{(kv.Value.Dynamic ? "true" : "false")}}}")));
        sb.Append("}}");
        File.WriteAllText(Path.Combine(outDir, "scene.json"), sb.ToString());
        if (sculpt != null) File.WriteAllBytes(Path.Combine(outDir, "@atlas.raw"), sculpt.AtlasRgb);
        foreach (var kind in VendorModel.Materials.Values.Select(m => m.Tex).Where(x => x != null && x != "@atlas").Distinct())
        {
            var px = Textures.Make(kind);
            using var fs = File.Create(Path.Combine(outDir, kind + ".raw"));
            foreach (var c in px) { fs.WriteByte(B(c.r)); fs.WriteByte(B(c.g)); fs.WriteByte(B(c.b)); }
        }
        Console.WriteLine("ok");
    }
    static byte B(float v) => (byte)Math.Max(0, Math.Min(255, (int)(v * 0.6f * 255)));
    static bool VisibleChain(Node n) { for (; n != null; n = n.Parent) if (!n.Visible) return false; return true; }
}

/// <summary>Checks that the arms never go through the trunk lid or the trunk body, in every pose the rig can take.</summary>
static class Clip
{
    static bool Skip(Node n)
    {
        for (var p = n; p != null; p = p.Parent)
            if (p.Name.StartsWith("Goods") || p.Name.StartsWith("Fallback") || p.Name.StartsWith("Ring") || p.Name.StartsWith("Tag")) return true;
        return n.Text != null;
    }
    static bool Under(Node n, string prefix) { for (var p = n; p != null; p = p.Parent) if (p.Name.StartsWith(prefix)) return true; return false; }

    public static void Run()
    {
        float Env(string k, float d) { var v = Environment.GetEnvironmentVariable(k); return string.IsNullOrEmpty(v) ? d : float.Parse(v, CultureInfo.InvariantCulture); }
        VendorRig.PointLift = Env("BK_LIFT", VendorRig.PointLift); VendorRig.PointReach = Env("BK_REACH", VendorRig.PointReach); VendorRig.PoleUp = Env("BK_POLE", VendorRig.PoleUp); VendorRig.RestLift = Env("BK_REST_LIFT", VendorRig.RestLift);
        string sd = Environment.GetEnvironmentVariable("BK_SCULPT");
        BakedModel sculpt = null;
        if (!string.IsNullOrEmpty(sd))
            using (var a = File.OpenRead(Path.Combine(sd, "vendor_mesh.bin.gz"))) using (var b = File.OpenRead(Path.Combine(sd, "vendor_atlas.bin.gz"))) sculpt = BakedModel.Load(a, b);
        var root = VendorModel.Build(7, sculpt);
        var lid = root.Find("Lid");
        var trunk = root.Find("Trunk");
        // lid box in the lid frame, trunk box (without the lid) in the trunk frame
        V3 lmin = new V3(1e9f, 1e9f, 1e9f), lmax = new V3(-1e9f, -1e9f, -1e9f), tmin = lmin, tmax = lmax;
        M3 lidR = lid.RootRot(); V3 lidO = lid.ToRoot(V3.Zero);
        M3 trR = trunk.RootRot(); V3 trO = trunk.ToRoot(V3.Zero);
        foreach (var n in trunk.All())
        {
            if (n.Mesh == null || Skip(n)) continue;
            bool inLid = Under(n, "Lid");
            foreach (var v in n.Mesh.V)
            {
                V3 w = n.ToRoot(v);
                if (inLid) { V3 l = lidR.T * (w - lidO); lmin = Min(lmin, l); lmax = Max(lmax, l); }
                else { V3 l = trR.T * (w - trO); tmin = Min(tmin, l); tmax = Max(tmax, l); }
            }
        }
        if (Environment.GetEnvironmentVariable("BK_LIST") == "1")
            foreach (var n in trunk.All())
            {
                if (n.Mesh == null || Skip(n)) continue;
                V3 a = new V3(1e9f, 1e9f, 1e9f), b = new V3(-1e9f, -1e9f, -1e9f);
                foreach (var v in n.Mesh.V) { V3 w = n.ToRoot(v); a = Min(a, w); b = Max(b, w); }
                Console.WriteLine($"  {n.Name} parent {n.Parent?.Name}: {a} .. {b}");
            }
        // the trunk sculpt also holds the legs and the lantern pole: use the case itself from the layout
        tmin = new V3(-Layout.TrunkWidth / 2f, 0.12f, -Layout.TrunkDepth / 2f); tmax = new V3(Layout.TrunkWidth / 2f, Layout.TrunkTop - 0.01f, Layout.TrunkDepth / 2f);
        Console.WriteLine($"lid box {lmin} .. {lmax}   trunk box {tmin} .. {tmax}");
        var arms = root.All().Where(n => n.Mesh != null && (Under(n, "UpperR") || Under(n, "UpperL"))).ToList();
        Console.WriteLine($"arm meshes: {arms.Count}, verts {arms.Sum(a => a.Mesh.V.Count)}");

        int worstAll = 0;
        foreach (int sel in new[] { -1, 0, 1, 2, 3, 4 })
        foreach (float tray in new[] { -1f, 0.5f })
        foreach (float deal in new[] { 99f, 0f })
        {
            var r2 = VendorModel.Build(7, sculpt);
            var rig = new VendorRig(r2);
            var armN = r2.All().Where(n => n.Mesh != null && (Under(n, "UpperR") || Under(n, "UpperL"))).ToList();
            var inp = new RigInput { HasLook = true, LookAt = new V3(0.5f, 1.35f, 3.2f), Selected = sel, TrayProgress = tray, TrayTarget = sel, SnickerAge = 99f, Near = true };
            for (int c = 0; c < 5; c++) { inp.Stocked[c] = true; inp.Prices[c] = "$1K"; }
            float worst = 0f; int hits = 0; string where = ""; float when = 0f;
            for (int f = 0; f < 60 * 12; f++)
            {
                inp.Time = f / 60f;
                inp.DealAge = deal < 50f ? (f / 60f) % 3f : 99f;
                inp.SnickerAge = (f / 60f) % 7f;
                rig.Update(inp);
                if (f < 60 || f % 3 != 0) continue;
                foreach (var n in armN)
                    foreach (var v in n.Mesh.V)
                    {
                        V3 w = n.ToRoot(v);
                        float d1 = Depth(lidR.T * (w - lidO), lmin, lmax);
                        float d2 = Depth(trR.T * (w - trO), tmin, tmax);
                        float d = Math.Max(d1, d2);
                        if (d > 0.004f) { hits++; if (d > worst) { worst = d; where = (d1 > d2 ? "lid " : "trunk ") + n.Name; when = inp.Time; } }
                    }
            }
            if (hits > 0) worstAll++;
            Console.WriteLine($"sel {sel,2} tray {tray,4} deal {(deal < 50f ? "yes" : "no ")}: {(hits == 0 ? "clear" : $"{hits} vertex hits, worst {worst * 100f:0.0} cm in {where} at t={when:0.00}")}");
        }
        Console.WriteLine(worstAll == 0 ? "ALL CLEAR" : $"{worstAll} scenario(s) clip");
    }
    static V3 Min(V3 a, V3 b) => new V3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
    static V3 Max(V3 a, V3 b) => new V3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
    static float Depth(V3 p, V3 mn, V3 mx)
    {
        float d = Math.Min(Math.Min(Math.Min(p.x - mn.x, mx.x - p.x), Math.Min(p.y - mn.y, mx.y - p.y)), Math.Min(p.z - mn.z, mx.z - p.z));
        return d;
    }
}
