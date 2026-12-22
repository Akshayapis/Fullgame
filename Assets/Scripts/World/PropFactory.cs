using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// Shared meshes + a static batcher. The whole map's buildings/trees/props
    /// are merged into a handful of meshes (one per material) so a low-end
    /// phone draws the world in a few dozen draw calls. Colliders are added
    /// separately as cheap boxes/capsules.
    /// </summary>
    public static class MeshLib
    {
        private static Mesh cube, cylinder, cone, sphere, prism;
        private static Mesh Extract(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var mf = go.GetComponent<MeshFilter>();
            var m = mf.sharedMesh;
            UnityEngine.Object.Destroy(go);
            return m;
        }
        public static Mesh Cube => cube != null ? cube : (cube = Extract(PrimitiveType.Cube));
        // Unit cylinder/cone are generated (diameter 1, height 1, centred at origin)
        // because Unity's primitive cone/cylinder heights differ from 1.
        public static Mesh Cylinder => cylinder != null ? cylinder : (cylinder = BuildCylinder());
        public static Mesh Cone => cone != null ? cone : (cone = BuildCone());
        public static Mesh Sphere => sphere != null ? sphere : (sphere = Extract(PrimitiveType.Sphere));

        private static Mesh BuildCylinder()
        {
            const int seg = 12;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            // side (non-indexed quads)
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * 2f * Mathf.PI / seg, a1 = (i + 1) * 2f * Mathf.PI / seg;
                var p00 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                var p01 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                var p10 = new Vector3(Mathf.Cos(a0) * 0.5f, 0.5f, Mathf.Sin(a0) * 0.5f);
                var p11 = new Vector3(Mathf.Cos(a1) * 0.5f, 0.5f, Mathf.Sin(a1) * 0.5f);
                int b = verts.Count;
                verts.AddRange(new[] { p00, p01, p11, p10 });
                uvs.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
                tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            // caps
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * 2f * Mathf.PI / seg, a1 = (i + 1) * 2f * Mathf.PI / seg;
                var t0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0.5f, Mathf.Sin(a0) * 0.5f);
                var t1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0.5f, Mathf.Sin(a1) * 0.5f);
                int b = verts.Count;
                verts.AddRange(new[] { Vector3.up * 0.5f, t1, t0 });
                uvs.AddRange(new[] { new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(1, 0) });
                tris.AddRange(new[] { b, b + 1, b + 2 });
                var b0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                var b1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                b = verts.Count;
                verts.AddRange(new[] { Vector3.down * 0.5f, b0, b1 });
                uvs.AddRange(new[] { new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(1, 0) });
                tris.AddRange(new[] { b, b + 1, b + 2 });
            }
            var m = new Mesh { name = "UnitCylinder" };
            m.vertices = verts.ToArray(); m.uv = uvs.ToArray(); m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        private static Mesh BuildCone()
        {
            const int seg = 12;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var apex = new Vector3(0, 0.5f, 0);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * 2f * Mathf.PI / seg, a1 = (i + 1) * 2f * Mathf.PI / seg;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);
                int b = verts.Count;
                verts.AddRange(new[] { p0, p1, apex });
                uvs.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1) });
                tris.AddRange(new[] { b, b + 1, b + 2 });
                b = verts.Count;
                verts.AddRange(new[] { Vector3.down * 0.5f, p1, p0 });
                uvs.AddRange(new[] { new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(1, 0) });
                tris.AddRange(new[] { b, b + 1, b + 2 });
            }
            var m = new Mesh { name = "UnitCone" };
            m.vertices = verts.ToArray(); m.uv = uvs.ToArray(); m.triangles = tris.ToArray();
            m.RecalculateNormals();
            return m;
        }

        /// <summary>Triangular prism (house roof / tent) centred at origin, base at y=0..h.</summary>
        public static Mesh Prism
        {
            get
            {
                if (prism != null) return prism;
                // cross-section in XZ? Build ridge along Z: profile triangle in XY.
                var v = new Vector3[]
                {
                    new Vector3(-0.5f,0,-0.5f), new Vector3(0.5f,0,-0.5f), new Vector3(0,1,-0.5f),
                    new Vector3(-0.5f,0,0.5f),  new Vector3(0.5f,0,0.5f),  new Vector3(0,1,0.5f),
                };
                var tris = new int[]
                {
                    0,2,1, 3,4,5,          // end caps
                    0,1,4, 0,4,3,          // bottom
                    1,2,5, 1,5,4,          // right slope
                    2,0,3, 2,3,5,          // left slope
                };
                var uvs = new Vector2[] { new(0,0),new(1,0),new(0.5f,1), new(0,0),new(1,0),new(0.5f,1) };
                prism = new Mesh { name = "Prism" };
                prism.vertices = v;
                prism.uv = uvs;
                prism.triangles = tris;
                prism.RecalculateNormals();
                return prism;
            }
        }
    }

    /// <summary>Collects transformed primitives per material, merges into few meshes.</summary>
    public class StaticBatcher
    {
        private class Entry { public Mesh mesh; public Matrix4x4 mat; }
        private readonly Dictionary<Material, List<Entry>> byMat = new Dictionary<Material, List<Entry>>();

        private void Add(Material mat, Mesh mesh, Matrix4x4 m)
        {
            if (!byMat.TryGetValue(mat, out var list)) { list = new List<Entry>(); byMat[mat] = list; }
            list.Add(new Entry { mesh = mesh, mat = m });
        }

        public void Box(Material mat, Vector3 pos, Vector3 size, float rotY = 0f)
        {
            var m = Matrix4x4.TRS(pos, Quaternion.Euler(0, rotY, 0), size);
            Add(mat, MeshLib.Cube, m);
        }

        public void Box(Material mat, Vector3 pos, Vector3 size, Quaternion rot)
        {
            Add(mat, MeshLib.Cube, Matrix4x4.TRS(pos, rot, size));
        }

        public void Mesh(Material mat, Mesh mesh, Vector3 pos, Vector3 scale, Quaternion rot)
        {
            Add(mat, mesh, Matrix4x4.TRS(pos, rot, scale));
        }

        public void Build(GameObject parent, string namePrefix)
        {
            foreach (var kv in byMat)
            {
                var entries = kv.Key == null ? null : byMat[kv.Key];
                if (entries == null || entries.Count == 0) continue;
                var go = new GameObject(namePrefix + "_" + kv.Key.name);
                go.transform.SetParent(parent);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = Merge(entries);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = kv.Key;
                mr.receiveShadows = true;
                mr.castShadows = true;
            }
            byMat.Clear();
        }

        private static Mesh Merge(List<Entry> entries)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (var e in entries)
            {
                int baseIdx = verts.Count;
                var srcV = e.mesh.vertices;
                var srcN = e.mesh.normals;
                var srcU = e.mesh.uv;
                var normalMat = e.mat.inverse; // cheap approx: transform normals then normalize
                for (int i = 0; i < srcV.Length; i++)
                {
                    verts.Add(e.mat.MultiplyPoint3x4(srcV[i]));
                    Vector3 n = srcN != null && i < srcN.Length ? srcN[i] : Vector3.up;
                    Vector3 tn = e.mat.MultiplyVector(n);
                    norms.Add(tn.sqrMagnitude > 0.0001f ? tn.normalized : n);
                    uvs.Add(srcU != null && i < srcU.Length ? srcU[i] : Vector2.zero);
                    _ = normalMat;
                }
                var srcT = e.mesh.triangles;
                for (int i = 0; i < srcT.Length; i++) tris.Add(baseIdx + srcT[i]);
            }
            var mesh = new Mesh();
            mesh.vertices = verts.ToArray();
            mesh.normals = norms.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = tris.ToArray();
            return mesh;
        }
    }

    /// <summary>Helpers for dynamic (non-batched) objects: actors, vehicles, loot.</summary>
    public static class Dyn
    {
        public static GameObject Box(GameObject parent, Material mat, Vector3 localPos, Vector3 size, string name = "Box")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = MeshLib.Cube;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.castShadows = true; mr.receiveShadows = true;
            return go;
        }

        public static GameObject Mesh(GameObject parent, Material mat, Mesh mesh, Vector3 localPos, Vector3 scale, string name = "Mesh")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.castShadows = true; mr.receiveShadows = true;
            return go;
        }

        public static BoxCollider AddBoxCollider(GameObject go, Vector3 size, Vector3 center, int layer = -1)
        {
            var c = go.AddComponent<BoxCollider>();
            c.size = size; c.center = center;
            if (layer >= 0) go.layer = layer;
            return c;
        }

        public static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform ch in t) SetLayerRecursive(ch, layer);
        }
    }
}
