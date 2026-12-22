using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    public enum VehicleKind { Jeep = 0, Buggy = 1, Truck = 2, Sedan = 3 }

    public class POI { public string Name; public Vector3 Center; public float Radius; }

    public class VehicleSpawn { public Vector3 Pos; public float RotY; public VehicleKind Kind; }

    public class WorldData
    {
        public MapTheme Theme;
        public List<POI> Pois = new List<POI>();
        public List<Vector3> LootPoints = new List<Vector3>();
        public List<Vector3> CoverPoints = new List<Vector3>();
        public List<VehicleSpawn> Vehicles = new List<VehicleSpawn>();
        public float PlayRadius = 430f;
        public GameObject Root;
    }

    /// <summary>
    /// Procedurally builds the whole island at match start (~1500 props merged
    /// into &lt;20 meshes). Layout: Neo Bay City, Central School, Warehouse
    /// District, Container Port (cranes + tanks), Military Base, Gas Station,
    /// Farmstead, scattered houses, cross + ring roads, canal with bridge.
    /// The three maps share the island layout with different themes, palettes,
    /// vegetation and atmosphere (Greenland / Desert Storm / Snowfall).
    /// </summary>
    public static class WorldGenerator
    {
        /// <summary>Terrain height: flat playable bowl, hills beyond r=360, falls into ocean at rim.</summary>
        public static float GroundHeight(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            if (r < 360f) return 0f;
            float t = Mathf.Clamp01((r - 360f) / 260f);
            float h = t * (4f + 3.5f * Mathf.Sin(x * 0.021f) * Mathf.Cos(z * 0.017f)
                           + 2.5f * Mathf.Sin(x * 0.006f + z * 0.009f) + (r - 360f) * 0.045f);
            if (r > 540f) h = Mathf.Lerp(h, -5f, Mathf.Clamp01((r - 540f) / 60f));
            return h;
        }

        public static WorldData Generate(MapId id, int seed)
        {
            var data = new WorldData { Theme = MapThemes.Get(id) };
            var theme = data.Theme;
            var rng = new Random(seed);
            var root = new GameObject("World_" + theme.DisplayName);
            data.Root = root;
            var batch = new StaticBatcher();

            // ------------------------------------------------------------- sky & light
            SetupSky(theme);

            // ------------------------------------------------------------- materials
            var matGround = MatLib.Textured(theme.GroundTexture, 0f, 0.15f);
            var matOcean = MatLib.Textured(null, 0.1f, 0.7f);
            matOcean.color = theme.WaterColor;
            var matRoad = MatLib.Textured(ProceduralTextures.Asphalt(), 0f, 0.25f);
            var matConcrete = MatLib.Textured(ProceduralTextures.Concrete(), 0f, 0.3f);
            var matConcreteDark = MatLib.Solid(new Color(0.42f, 0.42f, 0.4f), 0f, 0.4f);
            var matWood = MatLib.Textured(ProceduralTextures.Planks(), 0f, 0.3f);
            var matRust = MatLib.Textured(ProceduralTextures.RustMetal(), 0.55f, 0.35f);
            var matRock = MatLib.Solid(new Color(0.45f, 0.44f, 0.42f), 0f, 0.5f);
            var matRockSnow = theme.Id == MapId.Snowfall ? MatLib.Solid(new Color(0.75f, 0.8f, 0.86f)) : matRock;
            var matDark = MatLib.Solid(new Color(0.09f, 0.09f, 0.1f), 0.2f, 0.3f);
            var matWhite = MatLib.Solid(Color.white, 0f, 0.5f);
            var matRed = MatLib.Solid(new Color(0.75f, 0.14f, 0.12f), 0.1f, 0.4f);
            var matYellow = MatLib.Solid(new Color(0.92f, 0.68f, 0.1f), 0f, 0.5f);
            var matSandbag = MatLib.Solid(theme.Id == MapId.DesertStorm ? new Color(0.68f, 0.58f, 0.4f) : new Color(0.5f, 0.46f, 0.34f));
            var matTent = MatLib.Textured(ProceduralTextures.CanvasTent(new Color(0.32f, 0.38f, 0.26f)), 0f, 0.6f);
            var matHay = MatLib.Solid(new Color(0.8f, 0.68f, 0.32f), 0f, 0.8f);
            var matWater = MatLib.Solid(theme.WaterColor, 0.15f, 0.85f);
            matWater.color = new Color(theme.WaterColor.r, theme.WaterColor.g, theme.WaterColor.b, 0.92f);

            var facadeMats = new List<Material>();
            foreach (var c in theme.BuildingPalette) facadeMats.Add(MatLib.Textured(ProceduralTextures.Facade(c, 3, 4), 0f, 0.45f));
            var facadeTall = new List<Material>();
            foreach (var c in theme.BuildingPalette) facadeTall.Add(MatLib.Textured(ProceduralTextures.Facade(c, 6, 5), 0f, 0.45f));
            var brickMats = new List<Material>();
            foreach (var c in theme.BuildingPalette) brickMats.Add(MatLib.Textured(ProceduralTextures.Brick(c), 0f, 0.5f));
            var containerMats = new List<Material>();
            foreach (var c in theme.ContainerPalette) containerMats.Add(MatLib.Textured(ProceduralTextures.Corrugated(c), 0.45f, 0.4f));
            var roofMats = new List<Material>();
            foreach (var c in theme.BuildingPalette) roofMats.Add(MatLib.Textured(ProceduralTextures.RoofTiles(c * 0.75f), 0f, 0.5f));

            // ------------------------------------------------------------- local helpers
            GameObject ColBox(Vector3 pos, Vector3 size, float rotY = 0f, int layer = Layers.Building)
            {
                var go = new GameObject("Collider");
                go.transform.SetParent(root.transform);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0, rotY, 0);
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
                go.layer = layer;
                return go;
            }

            void AddLoot(Vector3 p, float yOff = 0.6f) { data.LootPoints.Add(new Vector3(p.x, p.y + yOff, p.z)); }
            void AddCover(Vector3 p) { data.CoverPoints.Add(p + Vector3.up * 1.0f); }

            Quaternion Rot(float y) => Quaternion.Euler(0, y, 0);
            Vector3 Local(Vector3 center, float lx, float lz, float rotY)
            {
                var v = Rot(rotY) * new Vector3(lx, 0, lz);
                return new Vector3(center.x + v.x, center.y, center.z + v.z);
            }

            // Room (hollow building, enterable). Door gap centred on +Z wall.
            void MakeRoom(Vector3 center, float w, float d, float h, Material wallMat, Material roofMat, float rotY, bool prismRoof, float interiorLoot = 2)
            {
                float t = 0.5f;
                var q = Rot(rotY);
                // back wall (-Z)
                batch.Box(wallMat, Local(center, 0, -d / 2f, rotY) + Vector3.up * (h / 2f), new Vector3(w, h, t), q);
                ColBox(center + q * new Vector3(0, h / 2f, -d / 2f), new Vector3(w, h, t), rotY);
                // left / right walls
                batch.Box(wallMat, Local(center, -w / 2f, 0, rotY) + Vector3.up * (h / 2f), new Vector3(t, h, d), q);
                ColBox(center + q * new Vector3(-w / 2f, h / 2f, 0), new Vector3(t, h, d), rotY);
                batch.Box(wallMat, Local(center, w / 2f, 0, rotY) + Vector3.up * (h / 2f), new Vector3(t, h, d), q);
                ColBox(center + q * new Vector3(w / 2f, h / 2f, 0), new Vector3(t, h, d), rotY);
                // front wall with door gap (2.4m wide, centred-left)
                float doorW = 2.4f;
                float segW = (w - doorW) / 2f;
                float doorOff = -w / 4f;
                batch.Box(wallMat, Local(center, doorOff - doorW / 2f - segW / 2f, d / 2f, rotY) + Vector3.up * (h / 2f), new Vector3(segW, h, t), q);
                ColBox(center + q * new Vector3(doorOff - doorW / 2f - segW / 2f, h / 2f, d / 2f), new Vector3(segW, h, t), rotY);
                batch.Box(wallMat, Local(center, doorOff + doorW / 2f + segW / 2f, d / 2f, rotY) + Vector3.up * (h / 2f), new Vector3(segW, h, t), q);
                ColBox(center + q * new Vector3(doorOff + doorW / 2f + segW / 2f, h / 2f, d / 2f), new Vector3(segW, h, t), rotY);
                // lintel above door
                if (h > 3.2f)
                {
                    batch.Box(wallMat, Local(center, doorOff, d / 2f, rotY) + Vector3.up * (h - 0.7f), new Vector3(doorW, 1.4f, t), q);
                }
                // roof
                if (prismRoof)
                {
                    batch.Mesh(roofMat, MeshLib.Prism, center + Vector3.up * h, new Vector3(w + 1.6f, 2.4f, d + 1.6f), q);
                }
                else
                {
                    batch.Box(roofMat, center + Vector3.up * (h + 0.25f), new Vector3(w + 0.8f, 0.5f, d + 0.8f), q);
                    ColBox(center + Vector3.up * (h + 0.25f), new Vector3(w + 0.8f, 0.5f, d + 0.8f), rotY);
                }
                // floor slab
                batch.Box(matConcrete, center + Vector3.up * 0.08f, new Vector3(w, 0.16f, d), q);
                // interior loot
                int n = Mathf.RoundToInt(interiorLoot);
                for (int i = 0; i < n; i++)
                {
                    float lx = (rng.NextDouble() - 0.5) * (w - 3f);
                    float lz = (rng.NextDouble() - 0.5) * (d - 3f);
                    var p = Local(center, lx, lz, rotY);
                    p.y = center.y;
                    AddLoot(p);
                }
                // cover points at corners outside
                foreach (var c in new Vector2[] { new Vector2(-w / 2f - 1.2f, -d / 2f - 1.2f), new Vector2(w / 2f + 1.2f, -d / 2f - 1.2f), new Vector2(-w / 2f - 1.2f, d / 2f + 1.2f), new Vector2(w / 2f + 1.2f, d / 2f + 1.2f) })
                {
                    var p = Local(center, c.x, c.y, rotY); p.y = center.y;
                    AddCover(p);
                }
            }

            void MakeHouse(float x, float z, float rotY, int seedIdx)
            {
                var center = new Vector3(x, GroundHeight(x, z), z);
                MakeRoom(center, 10f, 9f, 3.8f, facadeMats[seedIdx % facadeMats.Count], roofMats[seedIdx % roofMats.Count], rotY, true, 2);
            }

            void MakeCrateStack(Vector3 pos, int layers = 2)
            {
                for (int i = 0; i < layers; i++)
                {
                    batch.Box(matWood, pos + Vector3.up * (0.65f + i * 1.3f), new Vector3(1.3f, 1.3f, 1.3f), (float)rng.NextDouble() * 20f);
                }
                ColBox(pos + Vector3.up * (layers * 0.65f), new Vector3(1.5f, layers * 1.3f, 1.5f), 0f, Layers.Prop);
                AddCover(pos + new Vector3(1.6f, 0, 0));
            }

            void MakeBarrelCluster(Vector3 pos)
            {
                var cols = new Material[] { matRust, matRed, MatLib.Solid(new Color(0.15f, 0.35f, 0.7f), 0.4f, 0.4f) };
                for (int i = 0; i < 3; i++)
                {
                    var p = pos + new Vector3((i % 2) * 0.85f - 0.4f, 0, (i / 2) * 0.85f - 0.4f);
                    batch.Mesh(cols[i % 3], MeshLib.Cylinder, p + Vector3.up * 0.5f, new Vector3(0.7f, 1f, 0.7f), Quaternion.identity);
                }
                var go = new GameObject("BarrelCollider");
                go.transform.SetParent(root.transform); go.transform.position = pos + Vector3.up * 0.5f;
                var cc = go.AddComponent<CapsuleCollider>(); cc.radius = 0.95f; cc.height = 1f;
                go.layer = Layers.Prop;
            }

            void RoadStrip(Vector3 from, Vector3 to, float width = 11f)
            {
                float dist = Vector3.Distance(from, to);
                int steps = Mathf.Max(1, Mathf.RoundToInt(dist / 20f));
                float yaw = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
                for (int i = 0; i < steps; i++)
                {
                    var p = Vector3.Lerp(from, to, (i + 0.5f) / steps);
                    p.y = GroundHeight(p.x, p.z) + 0.06f;
                    batch.Box(matRoad, p, new Vector3(width, 0.12f, 21f), yaw);
                }
            }

            void Barrier(Vector3 pos, float rotY)
            {
                batch.Box(matConcrete, pos + Vector3.up * 0.5f, new Vector3(2.4f, 1f, 0.5f), rotY);
                batch.Box(matYellow, pos + Vector3.up * 1.02f, new Vector3(2.4f, 0.1f, 0.52f), rotY);
                ColBox(pos + Vector3.up * 0.5f, new Vector3(2.4f, 1f, 0.5f), rotY, Layers.Prop);
                AddCover(pos + Rot(rotY) * new Vector3(0, 0, 1.4f));
            }

            // ------------------------------------------------------------- terrain + ocean
            var terrain = BuildTerrain(theme, matGround);
            terrain.transform.SetParent(root.transform);
            var ocean = new GameObject("Ocean");
            ocean.transform.SetParent(root.transform);
            ocean.transform.position = new Vector3(0, -3.2f, 0);
            var omf = ocean.AddComponent<MeshFilter>(); omf.sharedMesh = MeshLib.Cube;
            var omr = ocean.AddComponent<MeshRenderer>(); omr.sharedMaterial = matOcean;
            ocean.transform.localScale = new Vector3(4000f, 1f, 4000f);
            ocean.layer = Layers.Ground;

            // ------------------------------------------------------------- roads
            RoadStrip(new Vector3(0, 0, -470), new Vector3(0, 0, 470));          // main N-S
            RoadStrip(new Vector3(-470, 0, 10), new Vector3(470, 0, 10));        // main E-W (offset to miss bridge centre)
            // ring road (square at +/-215)
            RoadStrip(new Vector3(-215, 0, -215), new Vector3(215, 0, -215));
            RoadStrip(new Vector3(-215, 0, 215), new Vector3(215, 0, 215));
            RoadStrip(new Vector3(-215, 0, -215), new Vector3(-215, 0, 215));
            RoadStrip(new Vector3(215, 0, -215), new Vector3(215, 0, 215));
            // branches
            RoadStrip(new Vector3(0, 0, 175), new Vector3(-270, 0, 190), 8f);    // to port
            RoadStrip(new Vector3(215, 0, -120), new Vector3(285, 0, -235), 8f); // to military base
            RoadStrip(new Vector3(0, 0, -215), new Vector3(-70, 0, -230), 8f);   // to gas station
            RoadStrip(new Vector3(140, 0, 215), new Vector3(205, 0, 235), 8f);   // to farm

            // ------------------------------------------------------------- canal + bridge
            {
                float cx = -165f;
                batch.Box(matWater, new Vector3(cx, 0.04f, 0), new Vector3(15f, 0.1f, 900f));
                batch.Box(matConcrete, new Vector3(cx - 9f, 0.18f, 0), new Vector3(2.5f, 0.35f, 900f));
                batch.Box(matConcrete, new Vector3(cx + 9f, 0.18f, 0), new Vector3(2.5f, 0.35f, 900f));
                // bridge deck + ramps + rails at z ~= 10 (aligned with E-W road)
                batch.Box(matConcreteDark, new Vector3(cx, 1.3f, 10f), new Vector3(34f, 0.7f, 13f));
                ColBox(new Vector3(cx, 1.3f, 10f), new Vector3(34f, 0.7f, 13f), 0f, Layers.Building);
                foreach (float s in new float[] { -1f, 1f })
                {
                    var rampPos = new Vector3(cx + s * 21f, 0.65f, 10f);
                    var rampRot = Quaternion.Euler(0, 0, s * -14f);
                    batch.Box(matConcreteDark, rampPos, new Vector3(10f, 0.5f, 12f), rampRot);
                    var rgo = new GameObject("BridgeRamp");
                    rgo.transform.SetParent(root.transform); rgo.transform.position = rampPos; rgo.transform.rotation = rampRot;
                    var bc = rgo.AddComponent<BoxCollider>(); bc.size = new Vector3(10f, 0.5f, 12f);
                    rgo.layer = Layers.Building;
                }
            }

            // ------------------------------------------------------------- Neo Bay City
            data.Pois.Add(new POI { Name = "Neo Bay City", Center = new Vector3(0, 0, 0), Radius = 205f });
            for (int bx = -5; bx <= 5; bx++)
            for (int bz = -5; bz <= 5; bz++)
            {
                float x = bx * 38f + (rng.NextDouble() - 0.5) * 8f;
                float z = bz * 38f + (rng.NextDouble() - 0.5) * 8f;
                if (Mathf.Abs(x) < 16f || Mathf.Abs(z - 10f) < 16f) continue;              // main roads
                if (Mathf.Abs(Mathf.Abs(x) - 215f) < 14f || Mathf.Abs(Mathf.Abs(z) - 215f) < 14f) continue; // ring road
                if (rng.NextDouble() < 0.22) continue;
                float distC = Mathf.Sqrt(x * x + z * z);
                float h = distC < 90f ? 16f + (float)rng.NextDouble() * 12f : 7f + (float)rng.NextDouble() * 9f;
                float w = 12f + (float)rng.NextDouble() * 7f;
                float d = 12f + (float)rng.NextDouble() * 7f;
                float rotY = rng.NextDouble() > 0.5 ? 0f : 90f;
                var center = new Vector3(x, 0, z);
                var mat = h > 18f ? facadeTall[rng.Next(facadeTall.Count)] : facadeMats[rng.Next(facadeMats.Count)];
                if (rng.NextDouble() < 0.45 && h < 13f)
                {
                    // enterable low-rise
                    MakeRoom(center, w, d, h, mat, matConcrete, rotY, false, 3);
                }
                else
                {
                    batch.Box(mat, center + Vector3.up * (h / 2f), new Vector3(w, h, d), rotY);
                    batch.Box(matConcrete, center + Vector3.up * (h + 0.3f), new Vector3(w + 0.7f, 0.6f, d + 0.7f), rotY);
                    ColBox(center + Vector3.up * (h / 2f), new Vector3(w, h, d), rotY);
                    if (rng.NextDouble() < 0.4) // rooftop water tank
                        batch.Mesh(matRust, MeshLib.Cylinder, center + new Vector3(w * 0.2f, h + 1.6f, 0), new Vector3(2.2f, 2.4f, 2.2f), Quaternion.identity);
                }
                // street loot + cover
                AddLoot(new Vector3(x + w * 0.7f, 0.6f, z + d * 0.7f));
                AddLoot(new Vector3(x - w * 0.7f, 0.6f, z - d * 0.7f));
            }

            // ------------------------------------------------------------- Central School
            {
                var c = new Vector3(-150f, 0, 125f);
                data.Pois.Add(new POI { Name = "Central School", Center = c, Radius = 55f });
                MakeRoom(c, 42f, 24f, 11f, brickMats[0], matConcreteDark, 12f, false, 8);
                // flag poles + court lines
                batch.Box(matYellow, c + new Vector3(0, 0.1f, 26f), new Vector3(20f, 0.2f, 3f), 12f);
            }

            // ------------------------------------------------------------- Warehouse District
            {
                var c = new Vector3(150f, 0, -110f);
                data.Pois.Add(new POI { Name = "Warehouse District", Center = c, Radius = 60f });
                MakeRoom(c, 48f, 28f, 10f, brickMats[1 % brickMats.Count], matRust, -18f, false, 10);
                // loading dock crates + containers outside
                MakeCrateStack(c + new Vector3(28f, 0, 8f), 3);
                MakeCrateStack(c + new Vector3(30f, 0, -6f), 2);
                MakeBarrelCluster(c + new Vector3(-27f, 0, 12f));
                for (int i = 0; i < 4; i++)
                {
                    var p = c + new Vector3(-34f + i * 13f, 1.3f, -24f);
                    batch.Box(containerMats[i % 4], p, new Vector3(12f, 2.6f, 2.6f), -18f);
                    ColBox(p, new Vector3(12f, 2.6f, 2.6f), -18f, Layers.Prop);
                }
                AddLoot(c + new Vector3(0, 0.6f, 20f));
            }

            // ------------------------------------------------------------- Container Port
            {
                var c = new Vector3(-275f, 0, 195f);
                data.Pois.Add(new POI { Name = "Container Port", Center = c, Radius = 85f });
                batch.Box(matConcrete, c + Vector3.up * 0.06f, new Vector3(150f, 0.12f, 110f));
                for (int gx = -3; gx <= 3; gx++)
                for (int gz = -2; gz <= 2; gz++)
                {
                    if (rng.NextDouble() < 0.25) continue;
                    int stack = 1 + rng.Next(3);
                    float rotY = gz % 2 == 0 ? 0f : 90f;
                    for (int s = 0; s < stack; s++)
                    {
                        var p = new Vector3(c.x + gx * 14f, 1.3f + s * 2.7f, c.z + gz * 13f);
                        var mat = containerMats[rng.Next(containerMats.Count)];
                        batch.Box(mat, p, new Vector3(12f, 2.6f, 2.6f), rotY);
                        if (s == 0) ColBox(p, new Vector3(12f, 2.6f, 2.6f), rotY, Layers.Prop);
                        if (s == stack - 1 && rng.NextDouble() < 0.3) AddLoot(p + Vector3.up * 1.6f);
                        if (s == 0) AddCover(p + new Vector3(0, 0, 3.2f));
                    }
                }
                // gantry cranes
                for (int i = 0; i < 2; i++)
                {
                    var cp = c + new Vector3(-40f + i * 80f, 0, -38f);
                    foreach (var o in new Vector2[] { new Vector2(-8, -6), new Vector2(8, -6), new Vector2(-8, 6), new Vector2(8, 6) })
                        batch.Box(matRust, cp + new Vector3(o.x, 11f, o.y), new Vector3(1.2f, 22f, 1.2f));
                    batch.Box(matRust, cp + Vector3.up * 22f, new Vector3(34f, 1.6f, 2f));
                    batch.Box(matYellow, cp + new Vector3(-6f + i * 10f, 20.4f, 0), new Vector3(4f, 2f, 3f));
                    batch.Box(matDark, cp + new Vector3(-6f + i * 10f, 17f, 0), new Vector3(0.25f, 5f, 0.25f));
                    batch.Box(containerMats[i], cp + new Vector3(-6f + i * 10f, 15.2f, 0), new Vector3(10f, 2.6f, 2.6f));
                }
                // rusty fuel tanks
                for (int i = 0; i < 3; i++)
                {
                    var p = c + new Vector3(56f, 0, -30f + i * 32f);
                    batch.Mesh(matRust, MeshLib.Cylinder, p + Vector3.up * 6.5f, new Vector3(12f, 13f, 12f), Quaternion.identity);
                    batch.Mesh(matRust, MeshLib.Cone, p + Vector3.up * 14f, new Vector3(12f, 2.5f, 12f), Quaternion.identity);
                    var go = new GameObject("TankCollider");
                    go.transform.SetParent(root.transform); go.transform.position = p + Vector3.up * 6f;
                    var cc = go.AddComponent<CapsuleCollider>(); cc.radius = 6f; cc.height = 13f;
                    go.layer = Layers.Building;
                    AddCover(p + new Vector3(-7.5f, 0, 0));
                }
                MakeCrateStack(c + new Vector3(20f, 0, 30f), 2);
                MakeBarrelCluster(c + new Vector3(-30f, 0, 34f));
                AddLoot(c + new Vector3(0, 0.6f, 0));
            }

            // ------------------------------------------------------------- Military Base
            {
                var c = new Vector3(290f, 0, -240f);
                data.Pois.Add(new POI { Name = "Military Base", Center = c, Radius = 70f });
                // perimeter wall with south gate gap
                float W = 110f, D = 85f, wallH = 2.3f;
                void WallSeg(Vector3 p, Vector3 size, float rotY)
                {
                    batch.Box(matConcrete, p + Vector3.up * (wallH / 2f), size, rotY);
                    ColBox(p + Vector3.up * (wallH / 2f), size, rotY, Layers.Building);
                }
                WallSeg(new Vector3(c.x, 0, c.z - D / 2f), new Vector3(W, wallH, 0.5f), 0);
                WallSeg(new Vector3(c.x - W / 2f, 0, c.z), new Vector3(0.5f, wallH, D), 0);
                WallSeg(new Vector3(c.x + W / 2f, 0, c.z), new Vector3(0.5f, wallH, D), 0);
                WallSeg(new Vector3(c.x - 22f, 0, c.z + D / 2f), new Vector3(W / 2f - 14f, wallH, 0.5f), 0);
                WallSeg(new Vector3(c.x + 22f, 0, c.z + D / 2f), new Vector3(W / 2f - 14f, wallH, 0.5f), 0);
                // tents
                for (int i = 0; i < 5; i++)
                {
                    var p = new Vector3(c.x - 38f + (i % 3) * 26f, 0, c.z - 24f + (i / 3) * 30f);
                    batch.Mesh(matTent, MeshLib.Prism, p + Vector3.up * 0.1f, new Vector3(7f, 3.2f, 10f), Rot((float)rng.NextDouble() * 30f));
                    batch.Box(matDark, p + Vector3.up * 1.1f, new Vector3(2f, 2.2f, 0.3f), 0f);
                    AddLoot(p + new Vector3(0, 0.6f, 6.5f));
                    AddCover(p + new Vector3(4.5f, 0, 0));
                }
                // sandbag lines
                for (int line = 0; line < 3; line++)
                {
                    var origin = c + new Vector3(-10f, 0, -6f + line * 18f);
                    for (int bx = 0; bx < 9; bx++)
                    for (int by = 0; by < 3; by++)
                    {
                        var p = origin + new Vector3(bx * 1.15f, 0.35f + by * 0.55f, 0);
                        batch.Mesh(matSandbag, MeshLib.Sphere, p, new Vector3(1.1f, 0.6f, 0.8f), Rot((float)rng.NextDouble() * 20f));
                    }
                    ColBox(origin + new Vector3(4.6f, 0.8f, 0), new Vector3(10f, 1.6f, 0.9f), 0, Layers.Prop);
                    AddCover(origin + new Vector3(4.6f, 0, 1.6f));
                }
                // watchtowers
                foreach (var corner in new Vector2[] { new Vector2(-W / 2f + 6, -D / 2f + 6), new Vector2(W / 2f - 6, D / 2f - 6) })
                {
                    var p = new Vector3(c.x + corner.x, 0, c.z + corner.y);
                    foreach (var o in new Vector2[] { new Vector2(-1.6f, -1.6f), new Vector2(1.6f, -1.6f), new Vector2(-1.6f, 1.6f), new Vector2(1.6f, 1.6f) })
                        batch.Box(matWood, p + new Vector3(o.x, 6f, o.y), new Vector3(0.4f, 12f, 0.4f));
                    batch.Box(matWood, p + Vector3.up * 12.4f, new Vector3(5f, 0.4f, 5f));
                    batch.Box(matTent, p + Vector3.up * 14.2f, new Vector3(4.6f, 3f, 4.6f));
                    batch.Mesh(matRust, MeshLib.Prism, p + Vector3.up * 15.7f, new Vector3(6f, 1.8f, 6f), Quaternion.identity);
                }
                MakeCrateStack(c + new Vector3(18f, 0, 22f), 3);
                MakeBarrelCluster(c + new Vector3(-18f, 0, 26f));
                // wrecked helicopter (static prop)
                {
                    var p = c + new Vector3(30f, 0, -28f);
                    batch.Box(matTent, p + Vector3.up * 1.6f, new Vector3(9f, 2.6f, 2.8f), 35f);
                    batch.Box(matTent, p + Rot(35f) * new Vector3(-7f, 2f, 0) + Vector3.up * 0.4f, new Vector3(6f, 0.8f, 0.8f), 35f);
                    batch.Box(matDark, p + Vector3.up * 3.4f, new Vector3(11f, 0.15f, 0.7f), 35f);
                    batch.Box(matDark, p + Vector3.up * 3.4f, new Vector3(0.7f, 0.15f, 11f), 35f);
                    AddCover(p + new Vector3(0, 0, 3f));
                }
            }

            // ------------------------------------------------------------- Gas Station
            {
                var c = new Vector3(-75f, 0, -235f);
                data.Pois.Add(new POI { Name = "Gas Station", Center = c, Radius = 42f });
                MakeRoom(c + new Vector3(-12f, 0, -8f), 16f, 10f, 4.2f, facadeMats[2], matRed, 0f, false, 3);
                // canopy on pillars
                batch.Box(matWhite, c + new Vector3(10f, 5.2f, 2f), new Vector3(20f, 0.5f, 14f));
                foreach (var o in new Vector2[] { new Vector2(2f, -4f), new Vector2(18f, -4f), new Vector2(2f, 8f), new Vector2(18f, 8f) })
                    batch.Mesh(matRed, MeshLib.Cylinder, c + new Vector3(o.x, 2.6f, o.y), new Vector3(0.6f, 5.2f, 0.6f), Quaternion.identity);
                for (int i = 0; i < 3; i++)
                {
                    var p = c + new Vector3(6f + i * 5f, 0, 2f);
                    batch.Box(matRed, p + Vector3.up * 0.7f, new Vector3(0.7f, 1.4f, 0.5f));
                    batch.Box(matWhite, p + Vector3.up * 1.1f, new Vector3(0.74f, 0.4f, 0.54f));
                }
                // sign
                batch.Mesh(matConcreteDark, MeshLib.Cylinder, c + new Vector3(22f, 4f, -6f), new Vector3(0.5f, 8f, 0.5f), Quaternion.identity);
                batch.Box(matYellow, c + new Vector3(22f, 7.6f, -6f), new Vector3(4.4f, 2f, 0.4f), 20f);
                AddLoot(c + new Vector3(10f, 0.6f, 2f));
                AddLoot(c + new Vector3(-12f, 0.6f, 2f));
            }

            // ------------------------------------------------------------- Farmstead + village houses
            {
                var fc = new Vector3(210f, 0, 240f);
                data.Pois.Add(new POI { Name = "Willow Farm", Center = fc, Radius = 60f });
                MakeHouse(fc.x - 18f, fc.z - 6f, 20f, 1);
                MakeHouse(fc.x + 22f, fc.z + 10f, -70f, 2);
                // barn (big room, red prism roof)
                MakeRoom(fc + new Vector3(4f, 0, 22f), 22f, 14f, 6f, MatLib.Textured(ProceduralTextures.Planks(), 0f, 0.5f), roofMats[2], 80f, true, 4);
                // silo
                var sp = fc + new Vector3(-22f, 0, 18f);
                batch.Mesh(matRust, MeshLib.Cylinder, sp + Vector3.up * 6f, new Vector3(4.5f, 12f, 4.5f), Quaternion.identity);
                batch.Mesh(matRust, MeshLib.Cone, sp + Vector3.up * 13f, new Vector3(4.7f, 2f, 4.7f), Quaternion.identity);
                var sgo = new GameObject("SiloCollider");
                sgo.transform.SetParent(root.transform); sgo.transform.position = sp + Vector3.up * 6f;
                var scc = sgo.AddComponent<CapsuleCollider>(); scc.radius = 2.3f; scc.height = 12f;
                sgo.layer = Layers.Building;
                // fences + hay bales
                for (int i = 0; i < 8; i++)
                {
                    var p = fc + new Vector3(-26f + i * 6f, 0, -14f);
                    batch.Box(matWood, p + Vector3.up * 0.5f, new Vector3(0.18f, 1f, 0.18f));
                }
                batch.Box(matWood, fc + new Vector3(-5f, 0.75f, -14f), new Vector3(44f, 0.12f, 0.12f));
                batch.Box(matWood, fc + new Vector3(-5f, 0.35f, -14f), new Vector3(44f, 0.12f, 0.12f));
                for (int i = 0; i < 5; i++)
                {
                    var p = fc + new Vector3((float)rng.NextDouble() * 50f - 25f, 0, (float)rng.NextDouble() * 34f - 10f);
                    batch.Mesh(matHay, MeshLib.Cylinder, p + Vector3.up * 0.8f, new Vector3(1.6f, 1.4f, 1.6f),
                        Quaternion.Euler(0, (float)rng.NextDouble() * 90f, 90f));
                    AddCover(p + new Vector3(1.4f, 0, 0));
                }
            }

            // scattered village houses around the ring
            var houseSpots = new Vector2[]
            {
                new Vector2(-140, -180), new Vector2(60, -300), new Vector2(240, 120), new Vector2(-300, -60),
                new Vector2(-90, 310), new Vector2(120, 320), new Vector2(310, -60), new Vector2(-320, 90),
                new Vector2(40, 180), new Vector2(-210, -120), new Vector2(180, -300), new Vector2(-260, -260),
            };
            for (int i = 0; i < houseSpots.Length; i++)
            {
                var s = houseSpots[i];
                // keep clear of the canal strip
                if (Mathf.Abs(s.x + 165f) < 14f) s.x += 30f;
                MakeHouse(s.x, s.y, (float)rng.NextDouble() * 360f, i + 3);
                data.Pois.Add(new POI { Name = "Homestead", Center = new Vector3(s.x, 0, s.y), Radius = 22f });
            }

            // hill watchtower POI
            {
                var c = new Vector3(-330f, 0, -310f);
                c.y = GroundHeight(c.x, c.z);
                data.Pois.Add(new POI { Name = "Overwatch Hill", Center = c, Radius = 40f });
                foreach (var o in new Vector2[] { new Vector2(-2, -2), new Vector2(2, -2), new Vector2(-2, 2), new Vector2(2, 2) })
                    batch.Box(matWood, c + new Vector3(o.x, 6f, o.y), new Vector3(0.5f, 12f, 0.5f));
                batch.Box(matWood, c + Vector3.up * 12.3f, new Vector3(6f, 0.4f, 6f));
                batch.Box(matWood, c + Vector3.up * 13.4f, new Vector3(5f, 1.8f, 5f));
                batch.Mesh(matRust, MeshLib.Prism, c + Vector3.up * 14.3f, new Vector3(6.4f, 1.8f, 6.4f), Quaternion.identity);
                AddLoot(c + new Vector3(4f, 0.6f, 0));
                MakeCrateStack(c + new Vector3(-4f, 0, 3f), 2);
            }

            // ------------------------------------------------------------- scatter: barriers, crates, barrels, rocks
            for (int i = 0; i < 26; i++)
            {
                // barriers along main roads
                float along = (float)rng.NextDouble() * 700f - 350f;
                float side = rng.NextDouble() > 0.5 ? 7.5f : -7.5f;
                if (i % 2 == 0) Barrier(new Vector3(side, GroundHeight(side, along), along), 0f);
                else Barrier(new Vector3(along, GroundHeight(along, 10f + side), 10f + side), 90f);
            }
            var scatterCenters = new Vector3[]
            {
                new Vector3(0,0,0), new Vector3(-150,0,125), new Vector3(150,0,-110), new Vector3(-275,0,195),
                new Vector3(290,0,-240), new Vector3(-75,0,-235), new Vector3(210,0,240), new Vector3(0,0,-300), new Vector3(300,0,300),
            };
            foreach (var sc in scatterCenters)
            {
                int nCrates = 2 + rng.Next(3);
                for (int i = 0; i < nCrates; i++)
                {
                    var p = sc + new Vector3((float)(rng.NextDouble() - 0.5) * 70f, 0, (float)(rng.NextDouble() - 0.5) * 70f);
                    p.y = GroundHeight(p.x, p.z);
                    if (rng.NextDouble() < 0.5) MakeCrateStack(p, 1 + rng.Next(2));
                    else MakeBarrelCluster(p);
                }
            }
            for (int i = 0; i < 55; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 120f + (float)rng.NextDouble() * 380f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (Mathf.Abs(x) < 14f || Mathf.Abs(z - 10f) < 14f) continue;
                var p = new Vector3(x, GroundHeight(x, z), z);
                float s = 0.8f + (float)rng.NextDouble() * 2.4f;
                batch.Mesh(rng.NextDouble() < 0.4 ? matRockSnow : matRock, MeshLib.Sphere, p + Vector3.up * (s * 0.32f),
                    new Vector3(s * 2f, s * 1.2f, s * (1.2f + (float)rng.NextDouble())), Rot((float)rng.NextDouble() * 360f));
                if (s > 1.8f) AddCover(p + new Vector3(s + 1f, 0, 0));
            }

            // ------------------------------------------------------------- vegetation
            ScatterVegetation(theme, batch, root, rng, data);

            // ------------------------------------------------------------- vehicle spawns
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(26f, 0, 34f), RotY = 40f, Kind = VehicleKind.Jeep });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(-42f, 0, -16f), RotY = 170f, Kind = VehicleKind.Sedan });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(-240f, 0, 150f), RotY = 90f, Kind = VehicleKind.Truck });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(262f, 0, -214f), RotY = -60f, Kind = VehicleKind.Jeep });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(306f, 0, -262f), RotY = 120f, Kind = VehicleKind.Buggy });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(-58f, 0, -218f), RotY = 10f, Kind = VehicleKind.Sedan });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(196f, 0, 222f), RotY = -30f, Kind = VehicleKind.Buggy });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(120f, 0, -84f), RotY = 200f, Kind = VehicleKind.Truck });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(6f, 0, 300f), RotY = 0f, Kind = VehicleKind.Jeep });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(-210f, 0, 210f), RotY = 45f, Kind = VehicleKind.Buggy });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(-150f, 0, 140f), RotY = 80f, Kind = VehicleKind.Sedan });
            data.Vehicles.Add(new VehicleSpawn { Pos = new Vector3(215f, 0, -215f), RotY = -90f, Kind = VehicleKind.Jeep });

            // ------------------------------------------------------------- scattered ground loot points
            for (int i = 0; i < 90; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = (float)rng.NextDouble() * 400f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (Mathf.Abs(x + 165f) < 10f) continue; // not in canal
                AddLoot(new Vector3(x, GroundHeight(x, z), z));
            }

            // ------------------------------------------------------------- build merged meshes
            batch.Build(root, "Static");
            foreach (Transform ch in root.transform)
                if (ch.name.StartsWith("Static_")) ch.gameObject.layer = Layers.Prop;

            // weather particles (snow / dust)
            if (theme.SnowParticles) AddWeather(root, new Color(1, 1, 1, 0.9f), 700, 900f, 1.6f);
            else if (theme.DesertHaze) AddWeather(root, new Color(0.9f, 0.78f, 0.55f, 0.55f), 260, 700f, 3.5f);

            return data;
        }

        private static void SetupSky(MapTheme theme)
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetColor("_SkyColor", theme.SkyTop);
                sky.SetColor("_GroundColor", theme.SkyBottom * 0.7f);
                sky.SetColor("_SunColor", theme.SunColor);
                sky.SetFloat("_SunSize", 0.08f);
                sky.SetFloat("_AtmosphereThickness", 0.9f);
                sky.SetFloat("_Exposure", 1.05f);
                RenderSettings.skybox = sky;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = theme.FogColor;
            RenderSettings.fogNearClipPlane = 120f;
            RenderSettings.fogFarClipPlane = theme.FogDistance;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(theme.SkyBottom, Color.white, 0.4f) * theme.AmbientIntensity;

            var sun = GameObject.Find("Sun");
            if (sun == null)
            {
                sun = new GameObject("Sun");
                sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                var foc = sun.AddComponent<Light>();
                foc.type = LightType.Directional;
            }
            var light = sun.GetComponent<Light>();
            light.color = theme.SunColor;
            light.intensity = theme.SunIntensity;
            light.shadows = LightShadows.Soft;
            light.shadowDistance = 260f;
        }

        private static GameObject BuildTerrain(MapTheme theme, Material mat)
        {
            const float size = 1250f;
            const int seg = 56;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int iz = 0; iz <= seg; iz++)
            for (int ix = 0; ix <= seg; ix++)
            {
                float x = -size / 2f + size * ix / seg;
                float z = -size / 2f + size * iz / seg;
                verts.Add(new Vector3(x, GroundHeight(x, z), z));
                uvs.Add(new Vector2(x / 14f, z / 14f));
            }
            for (int iz = 0; iz < seg; iz++)
            for (int ix = 0; ix < seg; ix++)
            {
                int a = iz * (seg + 1) + ix;
                int b = a + 1, c = a + seg + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
            var mesh = new Mesh();
            mesh.vertices = verts.ToArray();
            mesh.uv = uvs.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();

            var go = new GameObject("Terrain");
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.receiveShadows = true;
            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh;
            go.layer = Layers.Ground;
            return go;
        }

        private static void ScatterVegetation(MapTheme theme, StaticBatcher batch, GameObject root, Random rng, WorldData data)
        {
            var matTrunk = MatLib.Textured(ProceduralTextures.Planks(), 0f, 0.7f);
            var matPine = MatLib.Solid(theme.Id == MapId.Snowfall ? new Color(0.12f, 0.3f, 0.18f) : new Color(0.1f, 0.32f, 0.14f), 0f, 0.8f);
            var matLeaf = MatLib.Solid(new Color(0.16f, 0.42f, 0.16f), 0f, 0.8f);
            var matLeaf2 = MatLib.Solid(new Color(0.24f, 0.52f, 0.2f), 0f, 0.8f);
            var matSnowCap = MatLib.Solid(new Color(0.92f, 0.95f, 1f), 0f, 0.9f);
            var matPalm = MatLib.Solid(new Color(0.2f, 0.5f, 0.22f), 0f, 0.7f);
            var matCactus = MatLib.Solid(new Color(0.22f, 0.45f, 0.28f), 0f, 0.6f);

            int target = Mathf.RoundToInt(theme.TreeCount);
            int placed = 0, attempts = 0;
            while (placed < target && attempts < target * 30)
            {
                attempts++;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)rng.NextDouble()) * 520f;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if (Mathf.Abs(x) < 13f || Mathf.Abs(z - 10f) < 13f) continue;                       // roads
                if (Mathf.Abs(x + 165f) < 12f) continue;                                            // canal
                bool inPoi = false;
                foreach (var poi in data.Pois)
                {
                    float dx = x - poi.Center.x, dz = z - poi.Center.z;
                    if (dx * dx + dz * dz < poi.Radius * poi.Radius * 0.55f) { inPoi = true; break; }
                }
                if (inPoi) continue;

                float groundY = GroundHeight(x, z);
                var baseP = new Vector3(x, groundY, z);
                float rotY = (float)rng.NextDouble() * 360f;
                double roll = rng.NextDouble();

                if (theme.Id == MapId.DesertStorm)
                {
                    if (roll < 0.45)
                    {
                        // palm: leaning segmented trunk + frond boxes
                        float lean = -14f + (float)rng.NextDouble() * 10f;
                        var q = Quaternion.Euler(lean, rotY, 0);
                        var top = baseP + q * new Vector3(0, 6.4f, 0);
                        batch.Mesh(matTrunk, MeshLib.Cylinder, baseP + Vector3.up * 3.2f, new Vector3(0.5f, 6.4f, 0.5f), q);
                        for (int f = 0; f < 6; f++)
                        {
                            float fr = f * 60f + rotY;
                            var fq = Quaternion.Euler(38f, fr, 0);
                            var fp = top + Quaternion.Euler(0, fr, 0) * new Vector3(1.6f, 0.4f, 0);
                            batch.Box(matPalm, fp, new Vector3(3.6f, 0.08f, 0.5f), fq);
                        }
                        AddTrunkCollider(root, baseP, 3.2f);
                    }
                    else if (roll < 0.75)
                    {
                        // saguaro cactus
                        batch.Mesh(matCactus, MeshLib.Cylinder, baseP + Vector3.up * 1.5f, new Vector3(0.7f, 3f, 0.7f), Quaternion.identity);
                        batch.Mesh(matCactus, MeshLib.Cylinder, baseP + new Vector3(0.8f, 1.5f, 0), new Vector3(0.4f, 1.4f, 0.4f), Quaternion.identity);
                        batch.Mesh(matCactus, MeshLib.Cylinder, baseP + new Vector3(0.55f, 1f, 0), new Vector3(0.35f, 0.4f, 0.35f), Quaternion.Euler(0, 0, 90f));
                        AddCover(baseP + new Vector3(1.2f, 0, 0));
                    }
                    else
                    {
                        // dry scrub
                        batch.Mesh(matLeaf2, MeshLib.Sphere, baseP + Vector3.up * 0.5f, new Vector3(1.6f, 1f, 1.6f), Quaternion.identity);
                    }
                }
                else
                {
                    if (roll < 0.55)
                    {
                        // pine: trunk + stacked cones (+ snow tips on Snowfall)
                        float th = 3.4f + (float)rng.NextDouble() * 1.6f;
                        batch.Mesh(matTrunk, MeshLib.Cylinder, baseP + Vector3.up * (th / 2f), new Vector3(0.55f, th, 0.55f), Quaternion.identity);
                        float cr = 2.4f + (float)rng.NextDouble() * 0.8f;
                        for (int i = 0; i < 3; i++)
                        {
                            float cy = th + i * 1.7f;
                            float rr = cr - i * 0.55f;
                            batch.Mesh(matPine, MeshLib.Cone, baseP + Vector3.up * cy, new Vector3(rr * 2f, 3f, rr * 2f), Rot(rotY));
                            if (theme.Id == MapId.Snowfall)
                                batch.Mesh(matSnowCap, MeshLib.Cone, baseP + Vector3.up * (cy + 0.9f), new Vector3(rr * 1.15f, 1.6f, rr * 1.15f), Rot(rotY));
                        }
                        AddTrunkCollider(root, baseP, th);
                    }
                    else
                    {
                        // broadleaf: trunk + blob canopy
                        float th = 2.6f + (float)rng.NextDouble() * 1.2f;
                        batch.Mesh(matTrunk, MeshLib.Cylinder, baseP + Vector3.up * (th / 2f), new Vector3(0.6f, th, 0.6f), Quaternion.identity);
                        var cm = rng.NextDouble() < 0.5 ? matLeaf : matLeaf2;
                        float cr = 2.2f + (float)rng.NextDouble() * 1.2f;
                        batch.Mesh(cm, MeshLib.Sphere, baseP + Vector3.up * (th + cr * 0.7f), new Vector3(cr * 2f, cr * 1.7f, cr * 2f), Rot(rotY));
                        batch.Mesh(cm, MeshLib.Sphere, baseP + new Vector3(cr * 0.7f, th + cr * 0.45f, cr * 0.3f), new Vector3(cr * 1.4f, cr * 1.1f, cr * 1.4f), Rot(rotY));
                        if (theme.Id == MapId.Snowfall)
                            batch.Mesh(matSnowCap, MeshLib.Sphere, baseP + new Vector3(0, th + cr * 1.25f, 0), new Vector3(cr * 1.3f, cr * 0.55f, cr * 1.3f), Rot(rotY));
                        AddTrunkCollider(root, baseP, th);
                    }
                }
                placed++;
            }
        }

        private static void AddTrunkCollider(GameObject root, Vector3 baseP, float trunkH)
        {
            var go = new GameObject("TreeCollider");
            go.transform.SetParent(root.transform);
            go.transform.position = baseP + Vector3.up * (trunkH / 2f);
            var cc = go.AddComponent<CapsuleCollider>();
            cc.radius = 0.42f;
            cc.height = trunkH + 0.5f;
            go.layer = Layers.Tree;
        }

        private static void AddWeather(GameObject parent, Color color, int count, float size, float fallSpeed)
        {
            var go = new GameObject("WeatherParticles");
            go.transform.SetParent(parent.transform);
            go.transform.position = new Vector3(0, 55f, 0);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 14f;
            main.startSpeed = 0f;
            main.startSize = 0.22f;
            main.maxParticles = count;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size, 2f, size);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(-fallSpeed);
            vel.x = new ParticleSystem.MinMaxCurve(1.2f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Unlit/Color"));
            mat.color = color;
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }
    }
}
