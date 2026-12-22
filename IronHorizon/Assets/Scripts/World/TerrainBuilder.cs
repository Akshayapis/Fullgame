using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.World
{
    /// <summary>Deterministic procedural terrain with POI pads, rivers, biome vertex colors and water.</summary>
    public class TerrainBuilder
    {
        private readonly MapDefinition _map;
        private readonly float[] _poiHeights;
        public GameObject Root { get; private set; }
        public Mesh TerrainMesh { get; private set; }
        public int Resolution { get; private set; }

        public TerrainBuilder(MapDefinition map, QualityTier quality)
        {
            _map = map;
            Resolution = quality == QualityTier.Low ? 64 : (quality == QualityTier.Medium ? 96 : 128);
            _poiHeights = new float[map.pois.Length];
            for (int i = 0; i < map.pois.Length; i++)
                _poiHeights[i] = Mathf.Max(map.waterLevel + 1.8f, RawNoise(map.pois[i].x, map.pois[i].z));

            Root = new GameObject("Terrain_" + map.id);
            BuildTerrain();
            BuildWater();
            BuildBoundary();
            SetupEnvironment(quality);
        }

        private float RawNoise(float x, float z)
        {
            float n1 = Utilities.SmoothNoise2D(x * 0.0055f, z * 0.0055f, _map.seed) * _map.terrainAmplitude * 0.75f;
            float n2 = Utilities.SmoothNoise2D(x * 0.018f, z * 0.018f, _map.seed + 17) * _map.terrainAmplitude * 0.30f;
            float h = n1 + n2 - _map.terrainAmplitude * 0.42f;
            if (_map.hasSandDunes)
                h += Mathf.Sin((x * 0.022f) + Mathf.Cos(z * 0.014f) * 1.6f) * 3.8f;
            return h;
        }

        public float SampleHeight(float x, float z)
        {
            float h = RawNoise(x, z);

            // Flatten building pads around POIs
            float half = _map.HalfSize;
            for (int i = 0; i < _map.pois.Length; i++)
            {
                POIDef poi = _map.pois[i];
                float dx = x - poi.x;
                float dz = z - poi.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                float pad = poi.radius * 1.12f;
                if (dist < pad)
                {
                    float blend = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01((dist - pad * 0.65f) / (pad * 0.35f)));
                    h = Mathf.Lerp(h, _poiHeights[i], blend);
                }
            }

            // Carve rivers
            if (_map.rivers != null)
            {
                for (int i = 0; i < _map.rivers.Length; i++)
                {
                    RiverDef r = _map.rivers[i];
                    if (r == null || !r.active) continue;
                    float center = r.centerX + Mathf.Sin(z * r.waveFrequency + r.phase) * r.waveAmplitude;
                    float d = Mathf.Abs(x - center);
                    float bank = r.width * 0.5f + 10f;
                    if (d < bank)
                    {
                        float carve = 1f - Mathf.SmoothStep(r.width * 0.30f, bank, d);
                        h = Mathf.Lerp(h, _map.waterLevel - 2.6f, carve);
                    }
                }
            }

            // Natural mountain rim around the map edge
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float rimStart = half * 0.84f;
            if (edge > rimStart)
            {
                float t = Mathf.Clamp01((edge - rimStart) / (half - rimStart));
                h += t * t * 28f;
            }
            return h;
        }

        public float RiverCenterX(float z, int index)
        {
            RiverDef r = _map.rivers[index];
            return r.centerX + Mathf.Sin(z * r.waveFrequency + r.phase) * r.waveAmplitude;
        }

        private void BuildTerrain()
        {
            int res = Resolution;
            int verts = (res + 1) * (res + 1);
            Vector3[] positions = new Vector3[verts];
            Vector2[] uvs = new Vector2[verts];
            Color[] colors = new Color[verts];
            int[] triangles = new int[res * res * 6];
            float half = _map.HalfSize;
            float step = _map.size / (float)res;

            for (int z = 0; z <= res; z++)
            {
                for (int x = 0; x <= res; x++)
                {
                    int idx = z * (res + 1) + x;
                    float wx = -half + x * step;
                    float wz = -half + z * step;
                    float wy = SampleHeight(wx, wz);
                    positions[idx] = new Vector3(wx, wy, wz);
                    uvs[idx] = new Vector2(wx / 18f, wz / 18f);

                    float t = Mathf.Clamp01((wy + 2f) / (_map.terrainAmplitude + 6f));
                    Color c = Color.Lerp(_map.groundLow, _map.groundHigh, t);
                    if (wy < _map.waterLevel + 0.6f) c = Color.Lerp(c, new Color(0.28f, 0.26f, 0.20f), 0.55f);
                    if (wy > _map.terrainAmplitude * 0.75f) c = Color.Lerp(c, new Color(0.48f, 0.48f, 0.50f), 0.5f);
                    colors[idx] = c;
                }
            }

            int ti = 0;
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int a = z * (res + 1) + x;
                    int b = a + 1;
                    int c = a + (res + 1);
                    int d = c + 1;
                    triangles[ti++] = a; triangles[ti++] = c; triangles[ti++] = b;
                    triangles[ti++] = b; triangles[ti++] = c; triangles[ti++] = d;
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "TerrainMesh_" + _map.id;
            mesh.vertices = positions;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            TerrainMesh = mesh;

            Material mat = new Material(Utilities.GetMaterial(_map.groundTexture, Color.white, 1f, false, false));
            Shader vs = Shader.Find("IronHorizon/VertexColorDiffuse");
            if (vs != null) mat.shader = vs;

            GameObject go = new GameObject("GroundMesh");
            go.transform.SetParent(Root.transform, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            go.layer = GameConstants.LayerWorld;
        }

        private void BuildWater()
        {
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
            water.name = "WaterPlane";
            water.transform.SetParent(Root.transform, false);
            water.transform.position = new Vector3(0f, _map.waterLevel - 0.2f, 0f);
            water.transform.localScale = new Vector3(_map.size * 1.02f, 0.4f, _map.size * 1.02f);
            water.layer = GameConstants.LayerWorld;
            Object.Destroy(water.GetComponent<Collider>());
            Material mat = Utilities.GetMaterial("water", _map.waterColor, 32f, true, false);
            water.GetComponent<Renderer>().sharedMaterial = mat;
            // Invisible shallow wading floor
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "WaterFloor";
            floor.transform.SetParent(Root.transform, false);
            floor.transform.position = new Vector3(0f, _map.waterLevel - 0.5f, 0f);
            floor.transform.localScale = new Vector3(_map.size * 1.02f, 0.25f, _map.size * 1.02f);
            floor.GetComponent<Renderer>().enabled = false;
            floor.layer = GameConstants.LayerWorld;
        }

        private void BuildBoundary()
        {
            float half = _map.HalfSize;
            float h = 80f;
            Vector3[] pos = { new Vector3(0, 20, half + 3), new Vector3(0, 20, -half - 3),
                              new Vector3(half + 3, 20, 0), new Vector3(-half - 3, 20, 0) };
            Vector3[] scale = { new Vector3(half * 2 + 20, h, 4), new Vector3(half * 2 + 20, h, 4),
                                new Vector3(4, h, half * 2 + 20), new Vector3(4, h, half * 2 + 20) };
            for (int i = 0; i < 4; i++)
            {
                GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "MapBoundary_" + i;
                wall.transform.SetParent(Root.transform, false);
                wall.transform.position = pos[i];
                wall.transform.localScale = scale[i];
                wall.GetComponent<Renderer>().enabled = false;
                wall.layer = GameConstants.LayerWorld;
            }
        }

        private void SetupEnvironment(QualityTier quality)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = _map.fogDensity;
            RenderSettings.fogColor = _map.fogColor;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.52f);
            RenderSettings.skybox = null;

            GameObject sunGo = new GameObject("SunLight");
            sunGo.transform.SetParent(Root.transform, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = _map.sunColor;
            sun.intensity = _map.hasSnow ? 1.15f : 1.0f;
            sun.shadows = quality == QualityTier.Low ? LightShadows.None : LightShadows.Soft;
            sun.shadowDistance = quality == QualityTier.Low ? 0f : (quality == QualityTier.Medium ? 70f : 110f);
            sun.shadowBias = 0.02f;
        }
    }
}
