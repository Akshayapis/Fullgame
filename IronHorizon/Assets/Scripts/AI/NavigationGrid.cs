using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.World;

namespace IronHorizon.AI
{
    /// <summary>Lightweight grid navigation with A* for bot exploration, looting and zone rotation.</summary>
    public class NavigationGrid
    {
        private readonly int _size;
        private readonly float _cellSize;
        private readonly float _halfSize;
        private readonly bool[] _blocked;
        private readonly float[] _heights;

        public NavigationGrid(TerrainBuilder terrain, MapDefinition map, StructureResult structures, int resolution = 96)
        {
            _size = resolution;
            _halfSize = map.HalfSize;
            _cellSize = map.size / resolution;
            _blocked = new bool[_size * _size];
            _heights = new float[_size * _size];

            for (int z = 0; z < _size; z++)
                for (int x = 0; x < _size; x++)
                {
                    int i = z * _size + x;
                    Vector3 p = CellToWorld(x, z);
                    float h = terrain.SampleHeight(p.x, p.z);
                    _heights[i] = h;
                    _blocked[i] = h < map.waterLevel - 0.4f;
                }
        }

        public bool IsWalkable(Vector3 worldPos)
        {
            int x, z;
            if (!WorldToCell(worldPos, out x, out z)) return false;
            return !_blocked[z * _size + x];
        }

        public Vector3 CellToWorld(int x, int z)
        {
            return new Vector3(-_halfSize + (x + 0.5f) * _cellSize, 0f, -_halfSize + (z + 0.5f) * _cellSize);
        }

        public bool WorldToCell(Vector3 pos, out int x, out int z)
        {
            x = Mathf.FloorToInt((pos.x + _halfSize) / _cellSize);
            z = Mathf.FloorToInt((pos.z + _halfSize) / _cellSize);
            return x >= 0 && z >= 0 && x < _size && z < _size;
        }

        public float GetGroundHeight(Vector3 pos, TerrainBuilder terrain)
        {
            return terrain.SampleHeight(pos.x, pos.z);
        }

        /// <summary>Returns up to maxWaypoints smoothed path nodes from start to goal.</summary>
        public List<Vector3> FindPath(Vector3 start, Vector3 goal, int maxExpansions = 320)
        {
            List<Vector3> result = new List<Vector3>();
            int sx, sz, gx, gz;
            if (!WorldToCell(start, out sx, out sz) || !WorldToCell(goal, out gx, out gz))
            {
                result.Add(goal);
                return result;
            }
            int startIdx = sz * _size + sx;
            int goalIdx = gz * _size + gx;
            if (startIdx == goalIdx) { result.Add(goal); return result; }

            float[] gScore = new float[_size * _size];
            int[] cameFrom = new int[_size * _size];
            bool[] closed = new bool[_size * _size];
            for (int i = 0; i < gScore.Length; i++) { gScore[i] = float.MaxValue; cameFrom[i] = -1; }
            gScore[startIdx] = 0f;

            List<int> open = new List<int> { startIdx };
            float[] fScore = new float[_size * _size];
            for (int i = 0; i < fScore.Length; i++) fScore[i] = float.MaxValue;
            fScore[startIdx] = Heuristic(sx, sz, gx, gz);

            int expansions = 0;
            while (open.Count > 0 && expansions < maxExpansions)
            {
                int current = -1;
                float best = float.MaxValue;
                for (int i = 0; i < open.Count; i++)
                    if (fScore[open[i]] < best) { best = fScore[open[i]]; current = open[i]; }
                if (current < 0) break;
                if (current == goalIdx) break;
                open.Remove(current);
                closed[current] = true;
                expansions++;

                int cx = current % _size;
                int cz = current / _size;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = cx + dx, nz = cz + dz;
                        if (nx < 0 || nz < 0 || nx >= _size || nz >= _size) continue;
                        int ni = nz * _size + nx;
                        if (closed[ni] || _blocked[ni]) continue;
                        if (dx != 0 && dz != 0 && (_blocked[cz * _size + nx] || _blocked[nz * _size + cx])) continue;
                        float slope = Mathf.Abs(_heights[ni] - _heights[current]);
                        if (slope > _cellSize * 0.9f) continue;
                        float step = Mathf.Sqrt(dx * dx + dz * dz) * _cellSize + slope * 0.5f;
                        float tentative = gScore[current] + step;
                        if (tentative < gScore[ni])
                        {
                            cameFrom[ni] = current;
                            gScore[ni] = tentative;
                            fScore[ni] = tentative + Heuristic(nx, nz, gx, gz);
                            if (!open.Contains(ni)) open.Add(ni);
                        }
                    }
            }

            if (cameFrom[goalIdx] < 0 && startIdx != goalIdx)
            {
                result.Add(goal);
                return result;
            }

            List<Vector3> raw = new List<Vector3>();
            int cur = goalIdx;
            int guard = 0;
            while (cur != startIdx && guard++ < 400)
            {
                int cx = cur % _size, cz = cur / _size;
                raw.Add(CellToWorld(cx, cz));
                cur = cameFrom[cur];
                if (cur < 0) break;
            }
            raw.Reverse();
            // Downsample to keep paths cheap
            int stride = Mathf.Max(1, raw.Count / 10);
            for (int i = 0; i < raw.Count; i += stride) result.Add(raw[i]);
            result.Add(goal);
            return result;
        }

        private float Heuristic(int x, int z, int gx, int gz)
        {
            float dx = Mathf.Abs(x - gx), dz = Mathf.Abs(z - gz);
            return (dx + dz) + (Mathf.Sqrt(2f) - 2f) * Mathf.Min(dx, dz);
        }
    }
}
