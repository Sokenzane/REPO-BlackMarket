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
