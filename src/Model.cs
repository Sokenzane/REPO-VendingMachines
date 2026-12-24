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
                var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
                if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.vertices = pos; mesh.normals = norms; mesh.uv = uv; mesh.triangles = tris;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                Parts.Add(name, (mesh, mat));
            }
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
