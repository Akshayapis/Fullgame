using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using IronHorizon.Core;
using IronHorizon.World;

namespace IronHorizon.UI
{
    /// <summary>Baked terrain radar with live safe-zone rings, player arrow and gunshot pings.</summary>
    public class MinimapUI
    {
        private readonly Texture2D _baseTex;
        private Texture2D _displayTex;
        private readonly Image _mapImage;
        private readonly Image _zoneRing;
        private readonly Image _nextRing;
        private readonly Image _playerArrow;
        private readonly List<Image> _pings = new List<Image>();
        private readonly float _mapSize;
        private readonly int _texSize = 192;
        private float _lastDraw;
        private int _pingCursor;
        private readonly Vector2[] _pingPositions = new Vector2[12];
        private readonly float[] _pingTimes = new float[12];

        public MinimapUI(Transform parent, WorldContext world, Vector2 anchoredPos, float size = 230f)
        {
            _mapSize = world.Map.size;
            RectTransform frame = UIRoot.ImageBox(parent, "MinimapFrame", anchoredPos,
                                                  new Vector2(size + 12, size + 12),
                                                  new Color(0.04f, 0.07f, 0.11f, 0.88f)).rectTransform;
            _mapImage = UIRoot.ImageBox(frame, "MinimapBase", Vector2.zero, new Vector2(size, size), Color.white);

            _zoneRing = UIRoot.ImageBox(frame, "ZoneRing", Vector2.zero, new Vector2(size, size),
                                        new Color(0.18f, 0.48f, 0.98f, 0.22f));
            _nextRing = UIRoot.ImageBox(frame, "NextZoneRing", Vector2.zero, new Vector2(size, size),
                                        new Color(1f, 1f, 1f, 0.18f));
            _playerArrow = UIRoot.ImageBox(frame, "PlayerArrow", Vector2.zero, new Vector2(11, 15), UIRoot.Gold);

            for (int i = 0; i < _pingPositions.Length; i++) _pingTimes[i] = -100f;
            for (int i = 0; i < 8; i++)
            {
                Image dot = UIRoot.ImageBox(frame, "Ping_" + i, Vector2.zero, new Vector2(6, 6),
                                            new Color(1f, 0.42f, 0.16f, 0.9f));
                dot.gameObject.SetActive(false);
                _pings.Add(dot);
            }

            _baseTex = new Texture2D(_texSize, _texSize, TextureFormat.RGB24, false);
            _displayTex = new Texture2D(_texSize, _texSize, TextureFormat.RGB24, false);
            BakeTerrain(world);
            _mapImage.sprite = UIRoot.SpriteFromTexture(_displayTex);
        }

        private void BakeTerrain(WorldContext world)
        {
            Color[] pixels = new Color[_texSize * _texSize];
            float half = world.Map.HalfSize;
            for (int y = 0; y < _texSize; y++)
                for (int x = 0; x < _texSize; x++)
                {
                    float wx = ((x / (float)_texSize) * 2f - 1f) * half;
                    float wz = ((y / (float)_texSize) * 2f - 1f) * half;
                    float h = world.SurfaceHeight(wx, wz);
                    Color c;
                    if (h < world.Map.waterLevel + 0.15f) c = new Color(0.13f, 0.34f, 0.52f);
                    else
                    {
                        float t = Mathf.Clamp01((h + 2f) / (world.Map.terrainAmplitude + 6f));
                        c = Color.Lerp(world.Map.groundLow * 0.75f, world.Map.groundHigh * 0.85f, t);
                    }
                    pixels[y * _texSize + x] = c;
                }

            // Mark roads
            List<Vector3> roads = world.RoadWaypoints;
            int stride = Mathf.Max(1, roads.Count / 300);
            for (int i = 0; i < roads.Count; i += stride)
            {
                int px = Mathf.Clamp(Mathf.RoundToInt((roads[i].x / _mapSize + 0.5f) * _texSize), 0, _texSize - 1);
                int py = Mathf.Clamp(Mathf.RoundToInt((roads[i].z / _mapSize + 0.5f) * _texSize), 0, _texSize - 1);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = px + dx, yy = py + dy;
                        if (xx >= 0 && yy >= 0 && xx < _texSize && yy < _texSize)
                            pixels[yy * _texSize + xx] = new Color(0.34f, 0.35f, 0.37f);
                    }
            }

            // Mark POIs
            for (int i = 0; i < world.Map.pois.Length; i++)
            {
                POIDef p = world.Map.pois[i];
                int cx = Mathf.RoundToInt((p.x / _mapSize + 0.5f) * _texSize);
                int cy = Mathf.RoundToInt((p.z / _mapSize + 0.5f) * _texSize);
                int r = Mathf.Max(2, Mathf.RoundToInt(p.radius / _mapSize * _texSize));
                Color marker = p.type == POIType.MilitaryBase ? new Color(0.88f, 0.35f, 0.18f) : new Color(0.70f, 0.66f, 0.55f);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int xx = cx + dx, yy = cy + dy;
                        if (xx >= 0 && yy >= 0 && xx < _texSize && yy < _texSize)
                            pixels[yy * _texSize + xx] = marker;
                    }
            }
            _baseTex.SetPixels(pixels);
            _baseTex.Apply();
            _displayTex.SetPixels(pixels);
            _displayTex.Apply();
        }

        public void AddPing(Vector2 worldPos)
        {
            _pingPositions[_pingCursor] = worldPos;
            _pingTimes[_pingCursor] = Time.time;
            _pingCursor = (_pingCursor + 1) % _pingPositions.Length;
        }

        public void UpdateOverlay(Vector3 playerPos, float yaw, SafeZone zone, float uiSize)
        {
            if (zone == null) return;
            float scale = uiSize / _mapSize;
            _playerArrow.rectTransform.anchoredPosition = new Vector2(playerPos.x * scale, playerPos.z * scale);
            _playerArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -yaw);

            float zScale = Mathf.Clamp01(zone.Radius * 2f / _mapSize) * uiSize;
            _zoneRing.rectTransform.sizeDelta = new Vector2(zScale, zScale);
            _zoneRing.rectTransform.anchoredPosition = new Vector2(zone.Center.x * scale, zone.Center.y * scale);

            float nScale = Mathf.Clamp01(zone.NextRadius * 2f / _mapSize) * uiSize;
            _nextRing.rectTransform.sizeDelta = new Vector2(nScale, nScale);
            _nextRing.rectTransform.anchoredPosition = new Vector2(zone.NextCenter.x * scale, zone.NextCenter.y * scale);

            if (Time.time - _lastDraw < 0.18f) return;
            _lastDraw = Time.time;
            for (int i = 0; i < _pings.Count; i++)
            {
                float age = Time.time - _pingTimes[i];
                bool active = age >= 0f && age < 2.5f;
                _pings[i].gameObject.SetActive(active);
                if (active)
                {
                    _pings[i].rectTransform.anchoredPosition = new Vector2(_pingPositions[i].x * scale, _pingPositions[i].y * scale);
                    _pings[i].color = new Color(1f, 0.42f, 0.16f, Mathf.Clamp01(1f - age / 2.5f));
                }
            }
        }
    }
}
