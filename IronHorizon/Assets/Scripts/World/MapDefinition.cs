using System;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.World
{
    public enum POIType { City, Town, Village, MilitaryBase, Bridge, Radar, Harbor, Camp, Landmark }

    [Serializable]
    public class POIDef
    {
        public string name;
        public POIType type;
        public float x;
        public float z;
        public float radius;
        public int lootTier; // 1..4
        public int buildingCount;
    }

    [Serializable]
    public class RiverDef
    {
        public float centerX;
        public float width;
        public float waveAmplitude;
        public float waveFrequency;
        public float phase;
        public bool active;
    }

    [Serializable]
    public class MapDefinition
    {
        public string id;
        public string displayName;
        public string subtitle;
        public string description;
        public MapId mapId;
        public int size;
        public int seed;
        public Color groundLow;
        public Color groundHigh;
        public Color waterColor;
        public Color skyColor;
        public Color fogColor;
        public Color sunColor;
        public float waterLevel;
        public float fogDensity;
        public float terrainAmplitude;
        public int treeCount;
        public int rockCount;
        public int vehicleCount;
        public int lootCount;
        public string groundTexture;
        public string rockTexture;
        public string foliageTexture;
        public string roadTexture;
        public POIDef[] pois;
        public RiverDef[] rivers;
        public bool hasSnow;
        public bool hasSandDunes;

        public float HalfSize { get { return size * 0.5f; } }
    }
}
