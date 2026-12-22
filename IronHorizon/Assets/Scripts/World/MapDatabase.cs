using IronHorizon.Core;
using UnityEngine;

namespace IronHorizon.World
{
    /// <summary>Three large original battle royale maps with distinct biomes, POIs and tactical layouts.</summary>
    public static class MapDatabase
    {
        public static MapDefinition Get(MapId id)
        {
            switch (id)
            {
                case MapId.DesertStorm: return DesertStorm();
                case MapId.Snowfall: return Snowfall();
                default: return Greenland();
            }
        }

        public static MapDefinition[] All()
        {
            return new MapDefinition[] { Greenland(), DesertStorm(), Snowfall() };
        }

        public static string SceneFor(MapId id)
        {
            switch (id)
            {
                case MapId.Greenland: return GameConstants.SceneGreenland;
                case MapId.DesertStorm: return GameConstants.SceneDesertStorm;
                case MapId.Snowfall: return GameConstants.SceneSnowfall;
                default: return GameConstants.SceneGreenland;
            }
        }

        private static MapDefinition Greenland()
        {
            return new MapDefinition
            {
                id = "greenland",
                displayName = "GREENLAND",
                subtitle = "Lush valleys & iron bridges",
                description = "Verdant hills, dense pine forests, river crossings and fortified towns.",
                mapId = MapId.Greenland,
                size = 1024,
                seed = 104729,
                groundLow = new Color(0.29f, 0.44f, 0.24f),
                groundHigh = new Color(0.48f, 0.52f, 0.36f),
                waterColor = new Color(0.16f, 0.38f, 0.52f, 0.78f),
                skyColor = new Color(0.48f, 0.68f, 0.86f),
                fogColor = new Color(0.60f, 0.72f, 0.80f),
                sunColor = new Color(1f, 0.93f, 0.78f),
                waterLevel = -1.8f,
                fogDensity = 0.0016f,
                terrainAmplitude = 14f,
                treeCount = 1400,
                rockCount = 260,
                vehicleCount = 32,
                lootCount = 420,
                groundTexture = "grass",
                rockTexture = "rock",
                foliageTexture = "foliage",
                roadTexture = "road",
                rivers = new RiverDef[]
                {
                    new RiverDef { centerX = -40f, width = 32f, waveAmplitude = 95f, waveFrequency = 0.008f, phase = 0.4f, active = true },
                    new RiverDef { centerX = 310f, width = 20f, waveAmplitude = 55f, waveFrequency = 0.011f, phase = 1.7f, active = true }
                },
                pois = new POIDef[]
                {
                    new POIDef { name="Port Valor", type=POIType.City, x=-240, z=-220, radius=88, lootTier=3, buildingCount=24 },
                    new POIDef { name="Fort Vanguard", type=POIType.MilitaryBase, x=250, z=-260, radius=90, lootTier=4, buildingCount=12 },
                    new POIDef { name="Nordhaven", type=POIType.Town, x=190, z=130, radius=72, lootTier=3, buildingCount=16 },
                    new POIDef { name="Greenfield", type=POIType.Village, x=-280, z=210, radius=55, lootTier=2, buildingCount=10 },
                    new POIDef { name="Airfield Delta", type=POIType.MilitaryBase, x=-60, z=330, radius=80, lootTier=4, buildingCount=10 },
                    new POIDef { name="Ironbridge", type=POIType.Bridge, x=-45, z=-20, radius=24, lootTier=2, buildingCount=2 },
                    new POIDef { name="Cedar Crossing", type=POIType.Bridge, x=290, z=50, radius=22, lootTier=2, buildingCount=2 },
                    new POIDef { name="Pine Ridge", type=POIType.Camp, x=-340, z=-30, radius=40, lootTier=2, buildingCount=5 },
                    new POIDef { name="Sunken Quarry", type=POIType.Landmark, x=40, z=-370, radius=50, lootTier=3, buildingCount=6 },
                    new POIDef { name="Hilltop Watch", type=POIType.Radar, x=370, z=340, radius=36, lootTier=3, buildingCount=4 }
                }
            };
        }

        private static MapDefinition DesertStorm()
        {
            return new MapDefinition
            {
                id = "desert_storm",
                displayName = "DESERT STORM",
                subtitle = "Sun-baked cities & mesa outposts",
                description = "Sweeping dunes, fortified desert cities, canyon crossings and a missile base.",
                mapId = MapId.DesertStorm,
                size = 1152,
                seed = 208391,
                groundLow = new Color(0.74f, 0.59f, 0.37f),
                groundHigh = new Color(0.86f, 0.74f, 0.52f),
                waterColor = new Color(0.14f, 0.46f, 0.50f, 0.80f),
                skyColor = new Color(0.86f, 0.72f, 0.54f),
                fogColor = new Color(0.84f, 0.72f, 0.56f),
                sunColor = new Color(1f, 0.86f, 0.62f),
                waterLevel = -2.2f,
                fogDensity = 0.0011f,
                terrainAmplitude = 20f,
                treeCount = 420,
                rockCount = 420,
                vehicleCount = 36,
                lootCount = 460,
                groundTexture = "sand",
                rockTexture = "rock",
                foliageTexture = "foliage",
                roadTexture = "road",
                hasSandDunes = true,
                rivers = new RiverDef[]
                {
                    new RiverDef { centerX = 190f, width = 26f, waveAmplitude = 70f, waveFrequency = 0.007f, phase = 2.3f, active = true }
                },
                pois = new POIDef[]
                {
                    new POIDef { name="Al-Sirocco", type=POIType.City, x=-260, z=-180, radius=100, lootTier=3, buildingCount=28 },
                    new POIDef { name="Red Mesa Base", type=POIType.MilitaryBase, x=280, z=-290, radius=95, lootTier=4, buildingCount=13 },
                    new POIDef { name="Dust Harbor", type=POIType.Town, x=-240, z=270, radius=75, lootTier=3, buildingCount=18 },
                    new POIDef { name="Oasis Mirage", type=POIType.Village, x=40, z=40, radius=55, lootTier=2, buildingCount=9 },
                    new POIDef { name="Canyon Bridge", type=POIType.Bridge, x=185, z=-40, radius=26, lootTier=2, buildingCount=2 },
                    new POIDef { name="Scorched Outpost", type=POIType.MilitaryBase, x=330, z=220, radius=76, lootTier=4, buildingCount=10 },
                    new POIDef { name="Nomad Camp", type=POIType.Camp, x=-40, z=-350, radius=44, lootTier=2, buildingCount=6 },
                    new POIDef { name="Radar Ridge", type=POIType.Radar, x=-370, z=40, radius=38, lootTier=3, buildingCount=4 },
                    new POIDef { name="Sandstone Ruins", type=POIType.Landmark, x=90, z=370, radius=52, lootTier=3, buildingCount=8 }
                }
            };
        }

        private static MapDefinition Snowfall()
        {
            return new MapDefinition
            {
                id = "snowfall",
                displayName = "SNOWFALL",
                subtitle = "Alpine passes & frozen command",
                description = "Snowbound villages, icy peaks, a frozen lake and a high-tech radar fortress.",
                mapId = MapId.Snowfall,
                size = 1024,
                seed = 319993,
                groundLow = new Color(0.78f, 0.85f, 0.91f),
                groundHigh = new Color(0.93f, 0.96f, 1f),
                waterColor = new Color(0.36f, 0.60f, 0.76f, 0.82f),
                skyColor = new Color(0.66f, 0.78f, 0.90f),
                fogColor = new Color(0.78f, 0.85f, 0.92f),
                sunColor = new Color(0.95f, 0.97f, 1f),
                waterLevel = -1.5f,
                fogDensity = 0.0020f,
                terrainAmplitude = 22f,
                treeCount = 1200,
                rockCount = 300,
                vehicleCount = 28,
                lootCount = 410,
                groundTexture = "snow",
                rockTexture = "rock",
                foliageTexture = "foliage",
                roadTexture = "road",
                hasSnow = true,
                rivers = new RiverDef[]
                {
                    new RiverDef { centerX = -120f, width = 30f, waveAmplitude = 80f, waveFrequency = 0.009f, phase = 1.1f, active = true }
                },
                pois = new POIDef[]
                {
                    new POIDef { name="Frostpeak City", type=POIType.City, x=-220, z=-230, radius=92, lootTier=3, buildingCount=24 },
                    new POIDef { name="Arctic Command", type=POIType.MilitaryBase, x=260, z=-250, radius=90, lootTier=4, buildingCount=12 },
                    new POIDef { name="Whitepine Village", type=POIType.Village, x=-260, z=200, radius=58, lootTier=2, buildingCount=11 },
                    new POIDef { name="Glacier Bay", type=POIType.Harbor, x=130, z=260, radius=65, lootTier=3, buildingCount=9 },
                    new POIDef { name="North Pass Bridge", type=POIType.Bridge, x=-110, z=-10, radius=24, lootTier=2, buildingCount=2 },
                    new POIDef { name="Station Omega", type=POIType.Radar, x=350, z=140, radius=40, lootTier=4, buildingCount=5 },
                    new POIDef { name="Snowdrift Camp", type=POIType.Camp, x=20, z=-80, radius=38, lootTier=2, buildingCount=5 },
                    new POIDef { name="Summit Lodge", type=POIType.Landmark, x=-40, z=360, radius=42, lootTier=3, buildingCount=6 },
                    new POIDef { name="Frozen Lake", type=POIType.Landmark, x=20, z=110, radius=70, lootTier=2, buildingCount=3 }
                }
            };
        }
    }
}
