using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace VendingMachines
{
    internal static class Model
    {
        static readonly Dictionary<string, (Mesh mesh, Material mat)> Parts = new Dictionary<string, (Mesh, Material)>();
        static bool tried;
        static Shader shader;

        internal static Shader Lit
        {
            get
            {
                if (shader) return shader;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shader = cube.GetComponent<Renderer>().sharedMaterial.shader;
                UnityEngine.Object.DestroyImmediate(cube);
                return shader;
            }
        }

        static BinaryReader Open(string key)
        {
            var stream = typeof(Plugin).Assembly.GetManifestResourceStream("VendingMachines." + key + ".bin.gz");
            return stream == null ? null : new BinaryReader(new GZipStream(stream, CompressionMode.Decompress));
        }

        internal static void Load()
        {
            if (tried) return;
            Parts.Clear();
            LoadPair("machine");
            LoadPair("items");
            tried = true;
        }

        static void LoadPair(string prefix)
        {
            using var atlas = Open(prefix + "_atlas");
            using var r = Open(prefix + "_mesh");
            if (atlas == null || r == null) throw new InvalidDataException(prefix);
            if (Encoding.ASCII.GetString(atlas.ReadBytes(4)) != "BMA1") throw new InvalidDataException("atlas");
            int size = atlas.ReadInt32();
            var pixels = new Color32[size * size];
            byte[] bytes = atlas.ReadBytes(pixels.Length * 3);
            for (int i = 0, j = 0; i < pixels.Length; i++) pixels[i] = new Color32(bytes[j++], bytes[j++], bytes[j++], 255);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "VendingAtlas", hideFlags = HideFlags.HideAndDontSave };
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 12;
            tex.mipMapBias = -.65f;
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            var mat = new Material(Lit) { mainTexture = tex, hideFlags = HideFlags.HideAndDontSave };
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", .21f);
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BMV1") throw new InvalidDataException("mesh");
            int nodes = r.ReadInt32();
            for (int g = 0; g < nodes; g++)
            {
                string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                int n = r.ReadInt32(), count = r.ReadInt32();
                var pos = new Vector3[n]; var norms = new Vector3[n]; var uv = new Vector2[n]; var tris = new int[count];
                Vector3 V() => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                for (int j = 0; j < n; j++) { pos[j] = V(); norms[j] = V(); uv[j] = new Vector2(r.ReadSingle(), r.ReadSingle()); }
                for (int j = 0; j < count; j++) tris[j] = r.ReadInt32();
                if (name == nameof(Product.Change)) TornTicket = Tear(pos, norms, uv, tris);
                var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
                if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = pos; mesh.normals = norms; mesh.uv = uv; mesh.triangles = tris;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                Parts.Add(name, (mesh, mat));
            }
        }

        internal static Mesh TornTicket;
        internal static float TornShift;

        // The rip runs through the word CHANGE, above the box with the amount. Left to right, in metres.
        static readonly Vector2[] Rip =
        {
            new Vector2(-.07f, .030f), new Vector2(-.047f, .037f), new Vector2(-.039f, .031f), new Vector2(-.021f, .046f),
            new Vector2(-.012f, .039f), new Vector2(.006f, .047f), new Vector2(.015f, .042f), new Vector2(.034f, .060f),
            new Vector2(.042f, .053f), new Vector2(.07f, .066f)
        };

        static Mesh Tear(Vector3[] pos, Vector3[] norms, Vector2[] uv, int[] tris)
        {
            var p = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<Vector2>(); var index = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
                for (int s = 0; s + 1 < Rip.Length; s++)
                {
                    Vector2 a = Rip[s], b = Rip[s + 1];
                    var shape = new List<(Vector3 p, Vector3 n, Vector2 t)>();
                    for (int k = 0; k < 3; k++) { int v = tris[i + k]; shape.Add((pos[v], norms[v], uv[v])); }
                    shape = Clip(shape, v => v.x - a.x);
                    shape = Clip(shape, v => b.x - v.x);
                    shape = Clip(shape, v => a.y + (b.y - a.y) * (v.x - a.x) / (b.x - a.x) - v.y);
                    int first = p.Count;
                    foreach (var v in shape) { p.Add(v.p); n.Add(v.n); t.Add(v.t); }
                    for (int k = 2; k < shape.Count; k++) { index.Add(first); index.Add(first + k - 1); index.Add(first + k); }
                }
            float low = float.MaxValue, high = float.MinValue;
            foreach (var v in p) { low = Math.Min(low, v.y); high = Math.Max(high, v.y); }
            TornShift = (low + high) / 2;
            for (int i = 0; i < p.Count; i++) p[i] -= new Vector3(0, TornShift, 0);
            var mesh = new Mesh { name = "Torn ticket", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetUVs(0, t); mesh.SetTriangles(index, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The part of a flat polygon where side is positive.</summary>
        static List<(Vector3 p, Vector3 n, Vector2 t)> Clip(List<(Vector3 p, Vector3 n, Vector2 t)> shape, Func<Vector3, float> side)
        {
            var kept = new List<(Vector3, Vector3, Vector2)>();
            for (int i = 0; i < shape.Count; i++)
            {
                var a = shape[i]; var b = shape[(i + 1) % shape.Count];
                float x = side(a.p), y = side(b.p);
                if (x >= 0) kept.Add(a);
                if (x >= 0 == y >= 0) continue;
                float f = x / (x - y);
                kept.Add((a.p + (b.p - a.p) * f, a.n + (b.n - a.n) * f, a.t + (b.t - a.t) * f));
            }
            return kept;
        }

        internal static Transform Node(string name, Transform parent, Vector3 pos)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = pos;
            if (name == nameof(Product.Kibble))
            {
                // Company Pet's own bag, travel size.
                var bag = new GameObject("Bag").transform;
                bag.SetParent(node, false);
                bag.localPosition = Vector3.down * (Kibble.y / 2);
                bag.localScale = Vector3.one * (Kibble.y / .30f);
                if (PetLink.Build(bag)) return node;
                name = nameof(Product.Can);
            }
            if (Parts.TryGetValue(name, out var p))
            {
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = p.mat;
            }
            return node;
        }
        static readonly Vector3 Kibble = new Vector3(.126f, .21f, .084f);
        internal static Vector3 Size(Product p) => p == Product.Kibble ? Kibble : Parts[p.ToString()].mesh.bounds.size;
    }
}
