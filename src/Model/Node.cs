using System.Collections.Generic;

namespace BlackMarket.Model
{
    internal sealed class LightSpec
    {
        public Col Color;
        public float Range = 5f;
        public float Intensity = 1f;
        public bool Shadows;
    }

    internal sealed class TextSpec
    {
        public string Text = "";
        public float Size = 0.05f;     // character height in metres
        public Col Color = new Col(0.1f, 0.08f, 0.06f);
        public bool Bold;
    }

    internal sealed class MatSpec
    {
        public Col Albedo = new Col(1f, 1f, 1f);
        public float Gloss = 0.15f;
        public float Metal;
        public Col Emission = new Col(0f, 0f, 0f);
        public string Tex;             // procedural texture kind (Textures.Make), null = flat colour
        public float Tile = 1f;        // texture repeats per UV unit (UVs are roughly in metres)
        public bool Dynamic;           // emission changes at run time (per-node Glow)
        public bool HasEmission => Emission.r + Emission.g + Emission.b > 0f;
    }

    /// <summary>
    /// One part of the vendor: transform relative to its parent, optional mesh, light or text. The game copies these
    /// into GameObjects; the rig moves them every frame. Pure data, no UnityEngine.
    /// </summary>
    internal sealed class Node
    {
        public string Name;
        public V3 Pos;
        public M3 Rot = M3.Id;
        public V3 Scale = V3.One;
        public MeshData Mesh;
        public string Mat;
        public bool CastShadows = true;
        public LightSpec Light;
        public TextSpec Text;
        public bool Visible = true;
        public float Glow = 1f;        // emission multiplier for Dynamic materials, light intensity multiplier
        public Node Parent;
        public readonly List<Node> Children = new List<Node>();

        // rest pose, so the rig can animate relative to it
        public V3 RestPos;
        public M3 RestRot = M3.Id;
        public V3 RestScale = V3.One;

        public Node(string name) { Name = name; }

        public Node Add(Node c) { c.Parent = this; Children.Add(c); return c; }

        public Node Empty(string name, V3 pos, V3 euler = default)
        {
            return Add(new Node(name) { Pos = pos, Rot = M3.Euler(euler) });
        }

        public Node Part(string name, MeshData mesh, string mat, V3 pos, V3 euler = default, V3? scale = null)
        {
            return Add(new Node(name) { Pos = pos, Rot = M3.Euler(euler), Scale = scale ?? V3.One, Mesh = mesh, Mat = mat });
        }

        public Node Find(string name)
        {
            if (Name == name) return this;
            foreach (var c in Children)
            {
                var f = c.Find(name);
                if (f != null) return f;
            }
            return null;
        }

        public void SaveRest()
        {
            RestPos = Pos; RestRot = Rot; RestScale = Scale;
            foreach (var c in Children) c.SaveRest();
        }

        public IEnumerable<Node> All()
        {
            yield return this;
            foreach (var c in Children)
                foreach (var n in c.All()) yield return n;
        }

        /// <summary>World (vendor-root) position of a local point.</summary>
        public V3 ToRoot(V3 local)
        {
            V3 p = local;
            for (var n = this; n != null && n.Parent != null; n = n.Parent)
                p = n.Rot * V3.Mul(p, n.Scale) + n.Pos;
            return p;
        }

        /// <summary>Rotation of this node in the vendor-root frame (ignores scale).</summary>
        public M3 RootRot()
        {
            M3 r = M3.Id;
            for (var n = this; n != null && n.Parent != null; n = n.Parent) r = n.Rot * r;
            return r;
        }
    }
}
