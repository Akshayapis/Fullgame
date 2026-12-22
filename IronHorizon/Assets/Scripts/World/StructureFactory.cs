using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.World
{
    /// <summary>Accumulates box primitives into one combined mesh per material to keep Android draw calls low.</summary>
    public class GeometryBatch
    {
        private readonly List<Vector3> _verts = new List<Vector3>();
        private readonly List<Vector3> _norms = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _tris = new List<int>();

        public int TriangleCount { get { return _tris.Count / 3; } }

        public void AddBox(Vector3 center, Vector3 size, float rotY = 0f)
        {
            if (size.x <= 0.001f || size.y <= 0.001f || size.z <= 0.001f) return;
            Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
            Vector3 h = size * 0.5f;
            Vector3[] local =
            {
                new Vector3(-h.x,-h.y,-h.z), new Vector3( h.x,-h.y,-h.z),
                new Vector3( h.x,-h.y, h.z), new Vector3(-h.x,-h.y, h.z),
                new Vector3(-h.x, h.y,-h.z), new Vector3( h.x, h.y,-h.z),
                new Vector3( h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z)
            };
            Vector3[] world = new Vector3[8];
            for (int i = 0; i < 8; i++) world[i] = center + rot * local[i];

            // faces: (a,b,c,d), normal, uv tile dims
            AddFace(world[4], world[5], world[6], world[7], rot * Vector3.up, size.x, size.z);
            AddFace(world[3], world[2], world[1], world[0], rot * Vector3.down, size.x, size.z);
            AddFace(world[0], world[1], world[5], world[4], rot * Vector3.back, size.x, size.y);
            AddFace(world[2], world[3], world[7], world[6], rot * Vector3.forward, size.x, size.y);
            AddFace(world[3], world[0], world[4], world[7], rot * Vector3.left, size.z, size.y);
            AddFace(world[1], world[2], world[6], world[5], rot * Vector3.right, size.z, size.y);
        }

        private void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float uLen, float vLen)
        {
            int start = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
            for (int i = 0; i < 4; i++) _norms.Add(normal);
            float u = Mathf.Max(0.5f, uLen / 6f);
            float v = Mathf.Max(0.5f, vLen / 6f);
            _uvs.Add(new Vector2(0, 0)); _uvs.Add(new Vector2(u, 0));
            _uvs.Add(new Vector2(u, v)); _uvs.Add(new Vector2(0, v));
            _tris.Add(start); _tris.Add(start + 1); _tris.Add(start + 2);
            _tris.Add(start); _tris.Add(start + 2); _tris.Add(start + 3);
        }

        public GameObject Commit(string name, Material material, Transform parent, bool collider = true, int layer = GameConstants.LayerWorld)
        {
            if (_tris.Count == 0) return null;
            Mesh mesh = new Mesh();
            mesh.name = name + "_Mesh";
            mesh.vertices = _verts.ToArray();
            mesh.normals = _norms.ToArray();
            mesh.uv = _uvs.ToArray();
            mesh.triangles = _tris.ToArray();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = layer;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            if (collider)
            {
                MeshCollider mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
            }
            return go;
        }
    }

    public class StructureResult
    {
        public readonly List<Vector3> LootAnchors = new List<Vector3>();
        public readonly List<Vector3> CoverPoints = new List<Vector3>();
        public readonly List<Vector3> SpawnPoints = new List<Vector3>();
    }

    /// <summary>Procedural enterable houses, apartments, military hangars, bunkers, roads and bridges.</summary>
    public static class StructureFactory
    {
        public static void BuildHouse(GeometryBatch walls, GeometryBatch roof, GeometryBatch trim,
                                      Vector3 base, float rotY, float width, float depth, int floors,
                                      System.Random rng, StructureResult result)
        {
            Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
            float floorH = 3.3f;
            float totalH = floors * floorH;
            float wallT = 0.35f;
            Vector3 center = base + Vector3.up * 0.2f;

            // Foundation & floor slabs
            walls.AddBox(center + Vector3.up * 0.1f, new Vector3(width + 0.6f, 0.35f, depth + 0.6f), rotY);
            for (int f = 1; f < floors; f++)
                walls.AddBox(center + Vector3.up * (f * floorH), new Vector3(width, 0.25f, depth), rotY);

            for (int f = 0; f < floors; f++)
            {
                float y0 = center.y + f * floorH;
                float yc = y0 + floorH * 0.5f;
                float doorW = 2.0f;
                float doorH = 2.3f;
                float sideLen = (width - doorW) * 0.5f;

                // Front wall with doorway (facing +Z)
                Vector3 front = center + rot * new Vector3(0, floorH * 0.5f + f * floorH, depth * 0.5f);
                walls.AddBox(front + rot * new Vector3(-(doorW + sideLen) * 0.5f, 0, 0), new Vector3(sideLen, floorH, wallT), rotY);
                walls.AddBox(front + rot * new Vector3((doorW + sideLen) * 0.5f, 0, 0), new Vector3(sideLen, floorH, wallT), rotY);
                walls.AddBox(front + rot * new Vector3(0, (doorH + (floorH - doorH) * 0.5f) * 0.5f + (floorH - doorH) * 0.25f, 0),
                             new Vector3(doorW, floorH - doorH, wallT), rotY);

                // Back wall with window opening
                Vector3 back = center + rot * new Vector3(0, floorH * 0.5f + f * floorH, -depth * 0.5f);
                walls.AddBox(back, new Vector3(width, floorH, wallT), rotY);
                trim.AddBox(back + rot * new Vector3(0, 0.2f, 0.2f), new Vector3(Mathf.Min(width * 0.4f, 3.4f), 1.2f, 0.08f), rotY);

                // Side walls
                walls.AddBox(center + rot * new Vector3(-width * 0.5f, floorH * 0.5f + f * floorH, 0), new Vector3(wallT, floorH, depth), rotY);
                walls.AddBox(center + rot * new Vector3(width * 0.5f, floorH * 0.5f + f * floorH, 0), new Vector3(wallT, floorH, depth), rotY);
                trim.AddBox(center + rot * new Vector3(-width * 0.5f - 0.2f, floorH * 0.5f + f * floorH, 0),
                            new Vector3(0.08f, 1.2f, Mathf.Min(depth * 0.35f, 3f)), rotY);
                trim.AddBox(center + rot * new Vector3(width * 0.5f + 0.2f, floorH * 0.5f + f * floorH, 0),
                            new Vector3(0.08f, 1.2f, Mathf.Min(depth * 0.35f, 3f)), rotY);

                // Interior loot anchors & cover points
                result.LootAnchors.Add(center + rot * new Vector3((float)(rng.NextDouble() - 0.5) * width * 0.55f,
                                                                  f * floorH + 0.55f, (float)(rng.NextDouble() - 0.5) * depth * 0.55f));
                result.LootAnchors.Add(center + rot * new Vector3((float)(rng.NextDouble() - 0.5) * width * 0.55f,
                                                                  f * floorH + 0.55f, (float)(rng.NextDouble() - 0.5) * depth * 0.55f));
                result.CoverPoints.Add(center + rot * new Vector3(-width * 0.5f + 0.9f, f * floorH, -depth * 0.5f + 0.9f));
                result.CoverPoints.Add(center + rot * new Vector3(width * 0.5f - 0.9f, f * floorH, depth * 0.5f - 0.9f));
                result.SpawnPoints.Add(center + rot * new Vector3(0, f * floorH, 0));
            }

            // Roof (flat with parapet)
            roof.AddBox(center + Vector3.up * (totalH + 0.2f), new Vector3(width + 0.8f, 0.4f, depth + 0.8f), rotY);
            trim.AddBox(center + Vector3.up * (totalH + 0.6f) + rot * new Vector3(0, 0, depth * 0.5f + 0.3f),
                        new Vector3(width + 0.8f, 0.5f, 0.25f), rotY);
            trim.AddBox(center + Vector3.up * (totalH + 0.6f) + rot * new Vector3(0, 0, -depth * 0.5f - 0.3f),
                        new Vector3(width + 0.8f, 0.5f, 0.25f), rotY);
        }

        public static void BuildBunker(GeometryBatch concrete, GeometryBatch trim, Vector3 base, float rotY, StructureResult result)
        {
            concrete.AddBox(base + Vector3.up * 1.8f, new Vector3(13f, 3.6f, 9f), rotY);
            concrete.AddBox(base + Vector3.up * 3.9f, new Vector3(14f, 0.6f, 10f), rotY);
            Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
            trim.AddBox(base + rot * new Vector3(0, 1.3f, 4.6f), new Vector3(2.4f, 2.4f, 0.25f), rotY);
            result.LootAnchors.Add(base + Vector3.up * 0.5f);
            result.LootAnchors.Add(base + rot * new Vector3(-3.5f, 0.5f, -2f));
            result.LootAnchors.Add(base + rot * new Vector3(3.5f, 0.5f, 1.5f));
            result.CoverPoints.Add(base + rot * new Vector3(-7.5f, 0f, 0f));
            result.CoverPoints.Add(base + rot * new Vector3(7.5f, 0f, 0f));
        }

        public static void BuildHangar(GeometryBatch metal, GeometryBatch trim, Vector3 base, float rotY, StructureResult result)
        {
            float w = 26f, d = 18f, h = 9f;
            Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
            metal.AddBox(base + Vector3.up * 0.15f, new Vector3(w, 0.3f, d), rotY);
            metal.AddBox(base + rot * new Vector3(-w * 0.5f, h * 0.5f, 0), new Vector3(0.5f, h, d), rotY);
            metal.AddBox(base + rot * new Vector3(w * 0.5f, h * 0.5f, 0), new Vector3(0.5f, h, d), rotY);
            metal.AddBox(base + rot * new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, 0.5f), rotY);
            // Front wall with wide hangar door opening
            metal.AddBox(base + rot * new Vector3(-w * 0.35f, h * 0.5f, d * 0.5f), new Vector3(w * 0.3f, h, 0.5f), rotY);
            metal.AddBox(base + rot * new Vector3(w * 0.35f, h * 0.5f, d * 0.5f), new Vector3(w * 0.3f, h, 0.5f), rotY);
            metal.AddBox(base + rot * new Vector3(0, h - 0.8f, d * 0.5f), new Vector3(w * 0.4f, 1.6f, 0.5f), rotY);
            trim.AddBox(base + Vector3.up * (h + 0.2f), new Vector3(w + 1f, 0.4f, d + 1f), rotY);
            result.LootAnchors.Add(base + rot * new Vector3(-6f, 0.5f, -4f));
            result.LootAnchors.Add(base + rot * new Vector3(6f, 0.5f, -3f));
            result.LootAnchors.Add(base + rot * new Vector3(-4f, 0.5f, 4f));
            result.LootAnchors.Add(base + rot * new Vector3(5f, 0.5f, 5f));
            result.CoverPoints.Add(base + rot * new Vector3(-12f, 0f, 0f));
            result.CoverPoints.Add(base + rot * new Vector3(12f, 0f, 0f));
            result.SpawnPoints.Add(base + Vector3.up);
        }

        public static void BuildWatchtower(GeometryBatch metal, GeometryBatch trim, Vector3 base, float rotY, StructureResult result)
        {
            Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    metal.AddBox(base + rot * new Vector3(sx * 2.2f, 5f, sz * 2.2f), new Vector3(0.45f, 10f, 0.45f), rotY);
            metal.AddBox(base + Vector3.up * 10.2f, new Vector3(6.5f, 0.4f, 6.5f), rotY);
            trim.AddBox(base + Vector3.up * 11.4f, new Vector3(7f, 0.3f, 7f), rotY);
            // Ramp
            for (int i = 0; i < 10; i++)
                metal.AddBox(base + rot * new Vector3(0, 0.55f + i * 0.9f, 6f - i * 0.85f),
                             new Vector3(2.2f, 0.25f, 1.1f), rotY);
            result.LootAnchors.Add(base + Vector3.up * 10.7f);
            result.CoverPoints.Add(base + Vector3.up * 10.4f);
        }

        public static void BuildRoad(GeometryBatch road, Vector3 from, Vector3 to, float width, TerrainBuilder terrain)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            int segments = Mathf.Max(1, Mathf.CeilToInt(dist / 12f));
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            for (int i = 0; i < segments; i++)
            {
                float t0 = i / (float)segments;
                float t1 = (i + 1) / (float)segments;
                Vector3 a = Vector3.Lerp(from, to, t0);
                Vector3 b = Vector3.Lerp(from, to, t1);
                Vector3 mid = (a + b) * 0.5f;
                float y = terrain.SampleHeight(mid.x, mid.z) + 0.12f;
                float segLen = dist / segments + 0.4f;
                road.AddBox(new Vector3(mid.x, y, mid.z), new Vector3(width, 0.18f, segLen), yaw);
            }
        }

        public static void BuildBridge(GeometryBatch deck, GeometryBatch rail, Vector3 center, float rotY,
                                       float length, float width, float deckY)
        {
            Quaternion rot = Quaternion.Euler(0f, rotY, 0f);
            deck.AddBox(new Vector3(center.x, deckY, center.z), new Vector3(width, 0.5f, length), rotY);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 p = center + rot * new Vector3(0, (deckY - 1f) * 0.5f, i * (length * 0.22f));
                rail.AddBox(p, new Vector3(width - 1f, deckY + 2f, 1.2f), rotY);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                rail.AddBox(center + rot * new Vector3(s * (width * 0.5f), deckY + 0.9f, 0),
                            new Vector3(0.35f, 1.2f, length), rotY);
            }
        }
    }
}
