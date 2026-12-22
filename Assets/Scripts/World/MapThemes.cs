using UnityEngine;

namespace Voidstrike
{
    /// <summary>Visual theme + gameplay parameters for one map.</summary>
    public class MapTheme
    {
        public MapId Id;
        public string DisplayName;
        public string Description;
        public Color SkyTop, SkyMid, SkyBottom, FogColor, SunColor, WaterColor, GroundTint;
        public float FogDistance = 900f;
        public float SunIntensity = 1.1f;
        public Texture2D GroundTexture;
        public Color[] BuildingPalette;
        public Color[] ContainerPalette;
        public float TreeCount = 170f;
        public bool SnowParticles;
        public bool DesertHaze;
        public float AmbientIntensity = 0.75f;
    }

    public static class MapThemes
    {
        public static MapTheme Get(MapId id)
        {
            switch (id)
            {
                case MapId.DesertStorm:
                    return new MapTheme
                    {
                        Id = id, DisplayName = "Desert Storm",
                        Description = "Scorching dunes, a busy port and a military base. Long sight-lines - bring a sniper.",
                        SkyTop = new Color(0.35f, 0.55f, 0.8f), SkyMid = new Color(0.75f, 0.78f, 0.8f), SkyBottom = new Color(0.95f, 0.8f, 0.55f),
                        FogColor = new Color(0.88f, 0.75f, 0.55f), FogDistance = 650f,
                        SunColor = new Color(1f, 0.85f, 0.6f), SunIntensity = 1.25f,
                        WaterColor = new Color(0.1f, 0.45f, 0.6f), GroundTint = new Color(1f, 0.95f, 0.85f),
                        GroundTexture = ProceduralTextures.GroundSand(),
                        BuildingPalette = new Color[] { new Color(0.85f, 0.72f, 0.52f), new Color(0.78f, 0.62f, 0.45f), new Color(0.9f, 0.8f, 0.62f), new Color(0.7f, 0.55f, 0.4f) },
                        ContainerPalette = new Color[] { new Color(0.15f, 0.4f, 0.75f), new Color(0.9f, 0.5f, 0.08f), new Color(0.7f, 0.18f, 0.12f), new Color(0.2f, 0.5f, 0.3f) },
                        TreeCount = 90f, SnowParticles = false, DesertHaze = true, AmbientIntensity = 0.85f
                    };
                case MapId.Snowfall:
                    return new MapTheme
                    {
                        Id = id, DisplayName = "Snowfall",
                        Description = "Frozen island, pine forests and a military outpost. White camo country - watch the ridges.",
                        SkyTop = new Color(0.45f, 0.62f, 0.85f), SkyMid = new Color(0.72f, 0.82f, 0.95f), SkyBottom = new Color(0.88f, 0.93f, 1f),
                        FogColor = new Color(0.82f, 0.88f, 0.96f), FogDistance = 700f,
                        SunColor = new Color(0.95f, 0.98f, 1f), SunIntensity = 1.0f,
                        WaterColor = new Color(0.35f, 0.6f, 0.8f), GroundTint = new Color(1f, 1f, 1f),
                        GroundTexture = ProceduralTextures.GroundSnow(),
                        BuildingPalette = new Color[] { new Color(0.72f, 0.76f, 0.82f), new Color(0.6f, 0.66f, 0.74f), new Color(0.8f, 0.82f, 0.86f), new Color(0.55f, 0.62f, 0.7f) },
                        ContainerPalette = new Color[] { new Color(0.2f, 0.45f, 0.8f), new Color(0.85f, 0.45f, 0.1f), new Color(0.55f, 0.2f, 0.18f), new Color(0.25f, 0.55f, 0.4f) },
                        TreeCount = 210f, SnowParticles = true, DesertHaze = false, AmbientIntensity = 0.9f
                    };
                default: // Greenland
                    return new MapTheme
                    {
                        Id = MapId.Greenland, DisplayName = "Greenland",
                        Description = "Lush island battleground: Neo Bay City, container port, military base and farms.",
                        SkyTop = new Color(0.2f, 0.45f, 0.85f), SkyMid = new Color(0.45f, 0.68f, 0.95f), SkyBottom = new Color(0.75f, 0.85f, 0.95f),
                        FogColor = new Color(0.65f, 0.78f, 0.9f), FogDistance = 900f,
                        SunColor = new Color(1f, 0.95f, 0.85f), SunIntensity = 1.15f,
                        WaterColor = new Color(0.08f, 0.35f, 0.65f), GroundTint = new Color(1f, 1f, 1f),
                        GroundTexture = ProceduralTextures.GroundGrass(),
                        BuildingPalette = new Color[] { new Color(0.82f, 0.78f, 0.68f), new Color(0.7f, 0.62f, 0.52f), new Color(0.62f, 0.68f, 0.72f), new Color(0.85f, 0.7f, 0.58f) },
                        ContainerPalette = new Color[] { new Color(0.12f, 0.42f, 0.8f), new Color(0.92f, 0.55f, 0.06f), new Color(0.75f, 0.2f, 0.14f), new Color(0.16f, 0.55f, 0.28f) },
                        TreeCount = 190f, SnowParticles = false, DesertHaze = false, AmbientIntensity = 0.8f
                    };
            }
        }

        public static string Name(MapId id) => Get(id).DisplayName;
    }
}
