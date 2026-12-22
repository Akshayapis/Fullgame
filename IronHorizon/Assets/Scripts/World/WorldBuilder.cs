using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.AI;
using IronHorizon.Core;

namespace IronHorizon.World
{
    public class WorldContext
    {
        public MapDefinition Map;
        public TerrainBuilder Terrain;
        public NavigationGrid Navigation;
        public StructureResult Structures;
        public List<Vector3> RoadWaypoints = new List<Vector3>();
        public List<Vector3> VehicleSpawns = new List<Vector3>();
        public List<POIDef> POIs = new List<POIDef>();
        public GameObject Root;
        public float SurfaceHeight(float x, float z) { return Terrain.SampleHeight(x, z); }
    }

    /// <summary>Assembles a complete battle map: terrain, cities, bases, roads, bridges, forests and loot anchors.</summary>
    public static class WorldBuilder
    {
        public static WorldContext Build(MapDefinition map, QualityTier quality)
        {
            WorldContext ctx = new WorldContext();
            ctx.Map = map;
            ctx.Root = new GameObject("World_" + map.id);
            ctx.Terrain = new TerrainBuilder(map, quality);
            ctx.Terrain.Root.transform.SetParent(ctx.Root.transform, true);
            ctx.Structures = new StructureResult();
            ctx.POIs.AddRange(map.pois);

            System.Random rng = new System.Random(map.seed);

            GeometryBatch walls = new GeometryBatch();
            GeometryBatch roofs = new GeometryBatch();
            GeometryBatch trim = new GeometryBatch();
            GeometryBatch concrete = new GeometryBatch();
            GeometryBatch metal = new GeometryBatch();
            GeometryBatch road = new GeometryBatch();
            GeometryBatch bridgeDeck = new GeometryBatch();
            GeometryBatch bridgeRail = new GeometryBatch();

            string wallTex = map.hasSnow ? "concrete" : (map.hasSandDunes ? "brick" : "brick");
            string roofTex = map.hasSnow ? "roof_blue" : (map.hasSandDunes ? "roof_red" : "roof_red");
            Material wallMat = Utilities.GetMaterial(wallTex, Color.white, 1f);
            Material roofMat = Utilities.GetMaterial(roofTex, Color.white, 1f);
            Material trimMat = Utilities.GetMaterial("wood", Color.white, 1f);
            Material concreteMat = Utilities.GetMaterial("concrete", Color.white, 1f);
            Material metalMat = Utilities.GetMaterial("metal", Color.white, 1f);
            Material roadMat = Utilities.GetMaterial(map.roadTexture, Color.white, 1f);
            Material bridgeMat = Utilities.GetMaterial("concrete", new Color(0.85f, 0.85f, 0.85f), 1f);

            // 1. Road network linking POIs
            BuildRoadNetwork(map, ctx, road);

            // 2. Points of interest
            for (int i = 0; i < map.pois.Length; i++)
                BuildPOI(map.pois[i], rng, walls, roofs, trim, concrete, metal, ctx);

            // 3. Bridges wherever roads cross water
            BuildBridges(map, ctx, bridgeDeck, bridgeRail);

            // 4. Commit combined static geometry
            Transform worldRoot = ctx.Root.transform;
            walls.Commit("Structures_Walls", wallMat, worldRoot);
            roofs.Commit("Structures_Roofs", roofMat, worldRoot);
            trim.Commit("Structures_Trim", trimMat, worldRoot);
            concrete.Commit("Structures_Concrete", concreteMat, worldRoot);
            metal.Commit("Structures_Metal", metalMat, worldRoot);
            road.Commit("Roads", roadMat, worldRoot);
            bridgeDeck.Commit("BridgeDecks", bridgeMat, worldRoot);
            bridgeRail.Commit("BridgeRails", concreteMat, worldRoot);

            // 5. Instanced forests & rocks
            BuildFoliage(map, quality, rng, ctx);
            BuildRocks(map, quality, rng, ctx);

            // 6. Vehicle spawn candidates along roads and bases
            BuildVehicleSpawns(map, rng, ctx);

            // 7. Navigation grid
            ctx.Navigation = new NavigationGrid(ctx.Terrain, map, ctx.Structures, quality == QualityTier.Low ? 64 : 96);
            return ctx;
        }

        private static void BuildRoadNetwork(MapDefinition map, WorldContext ctx, GeometryBatch road)
        {
            float half = map.HalfSize * 0.86f;
            Vector3 hub = new Vector3(0f, 0f, 0f);
            for (int i = 0; i < map.pois.Length; i++)
            {
                POIDef p = map.pois[i];
                Vector3 a = new Vector3(Mathf.Clamp(p.x, -half, half), 0f, Mathf.Clamp(p.z, -half, half));

                // Spoke from center hub
                Vector3 mid = Vector3.Lerp(hub, a, 0.45f);
                AddRoadSegment(map, ctx, road, hub, mid, 8f);
                AddRoadSegment(map, ctx, road, mid, a, 8f);

                // Ring link to next POI
                POIDef next = map.pois[(i + 1) % map.pois.Length];
                Vector3 b = new Vector3(Mathf.Clamp(next.x, -half, half), 0f, Mathf.Clamp(next.z, -half, half));
                AddRoadSegment(map, ctx, road, a, b, 7f);
            }
        }

        private static void AddRoadSegment(MapDefinition map, WorldContext ctx, GeometryBatch road,
                                           Vector3 from, Vector3 to, float width)
        {
            from = Utilities.ClampToMap(from, map.HalfSize * 0.90f);
            to = Utilities.ClampToMap(to, map.HalfSize * 0.90f);
            StructureFactory.BuildRoad(road, from, to, width, ctx.Terrain);

            int samples = Mathf.Max(2, Mathf.RoundToInt(Vector3.Distance(from, to) / 30f));
            for (int i = 0; i <= samples; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)samples);
                if (ctx.Terrain.SampleHeight(p.x, p.z) > map.waterLevel + 1.2f)
                    ctx.RoadWaypoints.Add(new Vector3(p.x, ctx.Terrain.SampleHeight(p.x, p.z), p.z));
            }
        }

        private static void BuildPOI(POIDef poi, System.Random rng, GeometryBatch walls, GeometryBatch roofs,
                                     GeometryBatch trim, GeometryBatch concrete, GeometryBatch metal, WorldContext ctx)
        {
            Vector3 center = new Vector3(poi.x, ctx.Terrain.SampleHeight(poi.x, poi.z), poi.z);
            float rot0 = (float)(rng.NextDouble() * Math.PI * 2);

            if (poi.type == POIType.MilitaryBase)
            {
                // Tarmac
                concrete.AddBox(center + Vector3.up * 0.12f, new Vector3(poi.radius * 1.4f, 0.25f, poi.radius * 0.8f), rot0);
                int count = Mathf.Max(4, poi.buildingCount);
                for (int i = 0; i < count; i++)
                {
                    float a = rot0 + i * (Mathf.PI * 2f / count);
                    float r = poi.radius * (0.38f + (float)rng.NextDouble() * 0.36f);
                    Vector3 p = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    p.y = ctx.Terrain.SampleHeight(p.x, p.z);
                    if (i % 3 == 0) StructureFactory.BuildHangar(metal, trim, p, a * Mathf.Rad2Deg + 90f, ctx.Structures);
                    else if (i % 3 == 1) StructureFactory.BuildBunker(concrete, trim, p, a * Mathf.Rad2Deg, ctx.Structures);
                    else StructureFactory.BuildWatchtower(metal, trim, p, a * Mathf.Rad2Deg, ctx.Structures);
                }
                ctx.Structures.LootAnchors.Add(center + Vector3.up * 0.6f);
                return;
            }

            if (poi.type == POIType.Radar)
            {
                StructureFactory.BuildWatchtower(metal, trim, center, 0f, ctx.Structures);
                StructureFactory.BuildBunker(concrete, trim, center + new Vector3(10f, 0, 6f), 25f, ctx.Structures);
                metal.AddBox(center + Vector3.up * 15f, new Vector3(1f, 10f, 1f), 0f);
                metal.AddBox(center + new Vector3(0f, 20f, 0f), new Vector3(7f, 1.4f, 1.2f), 30f);
                return;
            }

            if (poi.type == POIType.Camp || poi.type == POIType.Bridge)
            {
                int tents = Mathf.Max(2, poi.buildingCount);
                for (int i = 0; i < tents; i++)
                {
                    float a = i * Mathf.PI * 2f / tents;
                    Vector3 p = center + new Vector3(Mathf.Cos(a) * poi.radius * 0.5f, 0f, Mathf.Sin(a) * poi.radius * 0.5f);
                    p.y = ctx.Terrain.SampleHeight(p.x, p.z);
                    walls.AddBox(p + Vector3.up * 1.4f, new Vector3(5f, 2.8f, 4f), a * Mathf.Rad2Deg);
                    roofs.AddBox(p + Vector3.up * 2.95f, new Vector3(5.6f, 0.35f, 4.6f), a * Mathf.Rad2Deg);
                    ctx.Structures.LootAnchors.Add(p + Vector3.up * 0.45f);
                    ctx.Structures.CoverPoints.Add(p + new Vector3(3.5f, 0f, 0f));
                }
                return;
            }

            if (poi.type == POIType.Harbor)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = center + new Vector3((i - 1.5f) * 14f, 0f, -18f);
                    p.y = ctx.Terrain.SampleHeight(p.x, p.z);
                    StructureFactory.BuildHouse(walls, roofs, trim, p, 0f, 10f, 9f, 1, rng, ctx.Structures);
                }
                concrete.AddBox(center + new Vector3(0, 0.15f, 18f), new Vector3(poi.radius * 1.2f, 0.3f, 24f), 0f);
                return;
            }

            // Cities, towns, villages, landmarks: street grid of enterable buildings
            int cols = poi.type == POIType.City ? 4 : (poi.type == POIType.Town ? 3 : 2);
            int rows = cols;
            float spacing = (poi.radius * 1.65f) / cols;
            int built = 0;
            for (int gx = 0; gx < cols && built < poi.buildingCount; gx++)
                for (int gz = 0; gz < rows && built < poi.buildingCount; gz++)
                {
                    if (rng.NextDouble() < 0.12) continue; // empty lot / courtyard
                    float px = poi.x + (gx - (cols - 1) * 0.5f) * spacing + (float)(rng.NextDouble() - 0.5) * spacing * 0.22f;
                    float pz = poi.z + (gz - (rows - 1) * 0.5f) * spacing + (float)(rng.NextDouble() - 0.5) * spacing * 0.22f;
                    float py = ctx.Terrain.SampleHeight(px, pz);
                    float w = Mathf.Min(spacing * 0.66f, 11f + (float)rng.NextDouble() * 5f);
                    float d = Mathf.Min(spacing * 0.62f, 9f + (float)rng.NextDouble() * 5f);
                    int floors = poi.type == POIType.City ? 1 + rng.Next(3)
                               : poi.type == POIType.Town ? 1 + rng.Next(2) : 1;
                    float yaw = (float)(rng.Next(0, 4) * 90);
                    StructureFactory.BuildHouse(walls, roofs, trim, new Vector3(px, py, pz), yaw, w, d, floors, rng, ctx.Structures);
                    built++;
                }
        }

        private static void BuildBridges(MapDefinition map, WorldContext ctx, GeometryBatch deck, GeometryBatch rail)
        {
            if (map.rivers == null) return;
            for (int r = 0; r < map.rivers.Length; r++)
            {
                RiverDef river = map.rivers[r];
                if (river == null || !river.active) continue;
                int placed = 0;
                for (int z = -380; z <= 380 && placed < 3; z += 24)
                {
                    float cx = ctx.Terrain.RiverCenterX(z, r);
                    float h = ctx.Terrain.SampleHeight(cx, z);
                    if (h >= map.waterLevel + 0.2f) continue;
                    float deckY = map.waterLevel + 3.2f;
                    StructureFactory.BuildBridge(deck, rail, new Vector3(cx, 0f, z), 0f,
                                                 river.width + 28f, 12f, deckY);
                    ctx.RoadWaypoints.Add(new Vector3(cx, deckY, z - river.width * 0.5f - 12f));
                    ctx.RoadWaypoints.Add(new Vector3(cx, deckY, z + river.width * 0.5f + 12f));
                    placed++;
                    z += 120;
                }
            }
        }

        private static void BuildFoliage(MapDefinition map, QualityTier quality, System.Random rng, WorldContext ctx)
        {
            float density = quality == QualityTier.Low ? 0.45f : (quality == QualityTier.Medium ? 0.75f : 1f);
            int count = Mathf.RoundToInt(map.treeCount * density);
            List<Matrix4x4> trunks = new List<Matrix4x4>(count);
            List<Matrix4x4> crowns = new List<Matrix4x4>(count);
            float half = map.HalfSize * 0.92f;

            Mesh trunkMesh = GetPrimitiveMesh(PrimitiveType.Cylinder);
            Mesh crownMesh = GetPrimitiveMesh(map.hasSnow || !map.hasSandDunes ? PrimitiveType.Cone : PrimitiveType.Sphere);
            Material trunkMat = Utilities.GetMaterial("wood", Color.white, 1f);
            Material crownMat = Utilities.GetMaterial(map.foliageTexture,
                map.hasSnow ? new Color(0.78f, 0.88f, 0.86f) : (map.hasSandDunes ? new Color(0.40f, 0.48f, 0.28f) : Color.white), 1f);

            int tries = 0;
            while (trunks.Count < count && tries < count * 6)
            {
                tries++;
                float x = (float)(rng.NextDouble() * 2 - 1) * half;
                float z = (float)(rng.NextDouble() * 2 - 1) * half;
                if (NearPOI(map, x, z, 1.15f) || NearRoad(ctx, x, z, 9f)) continue;
                float h = ctx.Terrain.SampleHeight(x, z);
                if (h < map.waterLevel + 1.2f || h > map.terrainAmplitude * 1.1f) continue;
                float scale = 0.8f + (float)rng.NextDouble() * 0.7f;
                float yaw = (float)(rng.NextDouble() * 360);
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                trunks.Add(Matrix4x4.TRS(new Vector3(x, h + 2.2f * scale, z), rot, new Vector3(0.55f * scale, 4.4f * scale, 0.55f * scale)));
                crowns.Add(Matrix4x4.TRS(new Vector3(x, h + 6.2f * scale, z), rot, new Vector3(3.2f * scale, 5.4f * scale, 3.2f * scale)));
            }

            AddInstanced("TreeTrunks", trunkMesh, trunkMat, trunks, ctx.Root.transform);
            AddInstanced("TreeCrowns", crownMesh, crownMat, crowns, ctx.Root.transform);
        }

        private static void BuildRocks(MapDefinition map, QualityTier quality, System.Random rng, WorldContext ctx)
        {
            int count = Mathf.RoundToInt(map.rockCount * (quality == QualityTier.Low ? 0.5f : 1f));
            List<Matrix4x4> rocks = new List<Matrix4x4>(count);
            Mesh rockMesh = GetPrimitiveMesh(PrimitiveType.Sphere);
            Material rockMat = Utilities.GetMaterial(map.rockTexture, Color.white, 1f);
            float half = map.HalfSize * 0.93f;
            int tries = 0;
            while (rocks.Count < count && tries < count * 5)
            {
                tries++;
                float x = (float)(rng.NextDouble() * 2 - 1) * half;
                float z = (float)(rng.NextDouble() * 2 - 1) * half;
                if (NearPOI(map, x, z, 1.05f)) continue;
                float h = ctx.Terrain.SampleHeight(x, z);
                if (h < map.waterLevel + 0.5f) continue;
                float s = 0.9f + (float)rng.NextDouble() * 2.6f;
                Quaternion rot = Quaternion.Euler((float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 30f);
                rocks.Add(Matrix4x4.TRS(new Vector3(x, h + s * 0.35f, z), rot,
                                        new Vector3(s * 1.4f, s * 0.8f, s * 1.1f)));
            }
            AddInstanced("Rocks", rockMesh, rockMat, rocks, ctx.Root.transform);
        }

        private static void BuildVehicleSpawns(MapDefinition map, System.Random rng, WorldContext ctx)
        {
            int count = map.vehicleCount;
            int added = 0;
            int tries = 0;
            while (added < count && tries < count * 8)
            {
                tries++;
                Vector3 p;
                if (ctx.RoadWaypoints.Count > 0 && rng.NextDouble() < 0.75)
                {
                    p = ctx.RoadWaypoints[rng.Next(ctx.RoadWaypoints.Count)];
                    p += new Vector3((float)(rng.NextDouble() - 0.5) * 5f, 0f, (float)(rng.NextDouble() - 0.5) * 5f);
                }
                else
                {
                    POIDef poi = map.pois[rng.Next(map.pois.Length)];
                    float a = (float)(rng.NextDouble() * Math.PI * 2);
                    float r = poi.radius * 0.7f;
                    p = new Vector3(poi.x + Mathf.Cos(a) * r, 0f, poi.z + Mathf.Sin(a) * r);
                }
                float h = ctx.Terrain.SampleHeight(p.x, p.z);
                if (h < map.waterLevel + 1f) continue;
                ctx.VehicleSpawns.Add(new Vector3(p.x, h + 0.2f, p.z));
                added++;
            }
        }

        private static void AddInstanced(string name, Mesh mesh, Material mat, List<Matrix4x4> matrices, Transform parent)
        {
            if (mesh == null || matrices.Count == 0) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            InstancedPropRenderer renderer = go.AddComponent<InstancedPropRenderer>();
            renderer.Mesh = mesh;
            renderer.Material = mat;
            renderer.SetMatrices(matrices);
        }

        private static Mesh GetPrimitiveMesh(PrimitiveType type)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.Destroy(temp);
            return mesh;
        }

        private static bool NearPOI(MapDefinition map, float x, float z, float factor)
        {
            for (int i = 0; i < map.pois.Length; i++)
            {
                POIDef p = map.pois[i];
                float dx = x - p.x, dz = z - p.z;
                if (dx * dx + dz * dz < p.radius * p.radius * factor * factor) return true;
            }
            return false;
        }

        private static bool NearRoad(WorldContext ctx, float x, float z, float radius)
        {
            List<Vector3> pts = ctx.RoadWaypoints;
            if (pts.Count == 0) return false;
            // Sample sparse list for speed
            int stride = Mathf.Max(1, pts.Count / 120);
            float r2 = radius * radius;
            for (int i = 0; i < pts.Count; i += stride)
            {
                float dx = x - pts[i].x, dz = z - pts[i].z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }
    }
}
