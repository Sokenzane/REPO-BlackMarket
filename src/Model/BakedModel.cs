using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace BlackMarket.Model
{
    /// <summary>
    /// The sculpted vendor made in Blender (tools/blender): one mesh per rig node, in that node's local space, all
    /// sharing one baked colour atlas. Pure data, no UnityEngine.
    /// Mesh file "BMV1": int count, then per node: name, vertex count, index count, 8 floats per vertex
    /// (position, normal, uv), indices. Atlas file "BMA1": int size, then size*size RGB bytes, bottom row first.
    /// Both are gzipped.
    /// </summary>
    internal sealed class BakedModel
    {
        public readonly Dictionary<string, MeshData> Meshes = new Dictionary<string, MeshData>();
        public int AtlasSize;
        public byte[] AtlasRgb;

        public static BakedModel Load(Stream meshGz, Stream atlasGz)
        {
            var b = new BakedModel();
            using (var r = new BinaryReader(new GZipStream(meshGz, CompressionMode.Decompress)))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMV1") throw new InvalidDataException("vendor mesh: bad header");
                int count = r.ReadInt32();
                for (int g = 0; g < count; g++)
                {
                    string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    int vc = r.ReadInt32(), ic = r.ReadInt32();
                    var m = new MeshData { N = new List<V3>(vc) };
                    for (int i = 0; i < vc; i++)
                    {
                        var p = new V3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        var n = new V3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        float u = r.ReadSingle(), v = r.ReadSingle();
                        m.Add(p, u, v);
                        m.N.Add(n);
                    }
                    for (int i = 0; i < ic; i++) m.T.Add(r.ReadInt32());
                    b.Meshes[name] = m;
                }
            }
            if (atlasGz != null)
            {
                using (var r = new BinaryReader(new GZipStream(atlasGz, CompressionMode.Decompress)))
                {
                    if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMA1") throw new InvalidDataException("vendor atlas: bad header");
                    b.AtlasSize = r.ReadInt32();
                    b.AtlasRgb = r.ReadBytes(b.AtlasSize * b.AtlasSize * 3);
                }
            }
            return b;
        }

        /// <summary>Parts the sculpted model does not replace: anything lit or animated in colour, the goods, the gauge needle.</summary>
        private static bool Keep(Node n)
        {
            if (n.Mat == null || !VendorModel.Materials.TryGetValue(n.Mat, out var spec)) return true;
            if (spec.Dynamic) return true;
            if (n.Name == "Wick" || n.Name == "Hub") return true;
            for (var p = n; p != null; p = p.Parent)
                if (p.Name == "Needle" || p.Name.StartsWith("Goods", StringComparison.Ordinal) || p.Name.StartsWith("Fallback", StringComparison.Ordinal))
                    return true;
            return false;
        }

        /// <summary>Swaps the procedural static meshes of a vendor tree for the sculpted ones. Returns the number of parts attached.</summary>
        public int ApplyTo(Node root)
        {
            int attached = 0;
            var all = new List<Node>(root.All());
            foreach (var n in all)
                if (n.Mesh != null && !Keep(n)) n.Mesh = null;
            foreach (var kv in Meshes)
            {
                var node = root.Find(kv.Key);
                if (node == null) continue;
                // the meshes were exported without node scale: undo any scale on the way down
                V3 s = V3.One;
                for (var p = node; p != null && p.Parent != null; p = p.Parent) s = V3.Mul(s, p.Scale);
                var part = node.Add(new Node(kv.Key + "_Sculpt") { Mesh = kv.Value, Mat = "atlas", Scale = new V3(1f / s.x, 1f / s.y, 1f / s.z) });
                attached++;
            }
            return attached;
        }
    }
}
