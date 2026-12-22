using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Voidstrike
{
    /// <summary>
    /// Top-right circular minimap (north-up full-map view like the reference):
    /// procedurally drawn island (land, roads, canal, POI markers), rotating
    /// player arrow, current + next safe-zone rings, red dots for recent
    /// gunfire and blue dots for nearby vehicles. Zero extra cameras/render
    /// cost - pure UI.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        private const float WorldSize = 1040f; // world units across the map texture

        private RectTransform rootRect;
        private Transform playerArrow;
        private Image zoneImg, nextZoneImg;
        private readonly List<Image> shotDots = new List<Image>();
        private readonly List<Image> vehicleDots = new List<Image>();
        private readonly List<Image> poiDots = new List<Image>();
        private float mapSize = 220f;

        public void Build(RectTransform parent, MapTheme theme, List<POI> pois, float size = 220f)
        {
            mapSize = size;
            rootRect = UIFactory.Rect(parent, "Minimap", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-size / 2f - 14f, -size / 2f - 14f), new Vector2(size, size));

            // circular clip (UI Mask driven by a circle sprite on the root)
            var maskImg = rootRect.gameObject.AddComponent<Image>();
            maskImg.sprite = UIFactory.CircleSprite;
            maskImg.color = Color.white;
            var mask = rootRect.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            var bg = UIFactory.Image(rootRect, "MapBg", Color.white, MakeMapTexture(theme, pois, 256),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;
            // rim
            var rim = UIFactory.Image(rootRect, "Rim", new Color(0.9f, 0.92f, 0.95f, 0.85f), UIFactory.RingSprite,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rim.rectTransform.offsetMin = new Vector2(-4, -4);
            rim.rectTransform.offsetMax = new Vector2(4, 4);

            // zone rings
            nextZoneImg = MakeRing(rootRect, new Color(1f, 1f, 1f, 0.85f));
            zoneImg = MakeRing(rootRect, new Color(0.25f, 0.65f, 1f, 0.95f));

            // POI dots
            foreach (var poi in pois)
            {
                var d = UIFactory.Image(rootRect, "Poi", new Color(1f, 0.55f, 0.1f, 0.95f), UIFactory.CircleSprite,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), WorldToLocal(poi.Center), new Vector2(9, 9));
                poiDots.Add(d);
                var lbl = UIFactory.Text(d.transform, "L", ShortLabel(poi.Name), 1, Color.white);
                lbl.gameObject.SetActive(false);
            }

            // pooled dots
            for (int i = 0; i < 10; i++)
            {
                var d = UIFactory.Image(rootRect, "ShotDot", new Color(1f, 0.25f, 0.15f, 0.95f), UIFactory.CircleSprite,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
                d.gameObject.SetActive(false);
                shotDots.Add(d);
            }
            for (int i = 0; i < 12; i++)
            {
                var d = UIFactory.Image(rootRect, "VehDot", new Color(0.25f, 0.6f, 1f, 0.95f), UIFactory.CircleSprite,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9));
                d.gameObject.SetActive(false);
                vehicleDots.Add(d);
            }

            // player arrow (triangle texture) centred, rotates with heading
            var arrowImg = UIFactory.Image(rootRect, "PlayerArrow", Color.white, ArrowTexture(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 26));
            playerArrow = arrowImg.transform;
        }

        private static string ShortLabel(string name)
        {
            switch (name)
            {
                case "Neo Bay City": return "CITY";
                case "Container Port": return "PORT";
                case "Military Base": return "BASE";
                case "Central School": return "SCHOOL";
                case "Warehouse District": return "WH";
                case "Gas Station": return "GAS";
                case "Willow Farm": return "FARM";
                case "Overwatch Hill": return "HILL";
                default: return "HOME";
            }
        }

        private Image MakeRing(Transform parent, Color color)
        {
            var img = UIFactory.Image(parent, "ZoneRing", color, UIFactory.RingSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
            img.raycastTarget = false;
            return img;
        }

        private Vector2 WorldToLocal(Vector3 world)
        {
            float x = (world.x / WorldSize) * mapSize;
            float z = (world.z / WorldSize) * mapSize;
            return new Vector2(x, z);
        }

        private Texture2D MakeMapTexture(MapTheme theme, List<POI> pois, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color water = theme.WaterColor;
            Color land = theme.Id == MapId.DesertStorm ? new Color(0.78f, 0.64f, 0.4f)
                : theme.Id == MapId.Snowfall ? new Color(0.85f, 0.9f, 0.97f)
                : new Color(0.3f, 0.5f, 0.24f);
            Color road = new Color(0.32f, 0.32f, 0.34f);
            Color cityB = new Color(0.55f, 0.5f, 0.42f);
            var rng = new System.Random(42);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float wx = (x / (float)size - 0.5f) * WorldSize;
                float wz = (y / (float)size - 0.5f) * WorldSize;
                float r = Mathf.Sqrt(wx * wx + wz * wz);
                Color c = r < 560f ? land : water;
                if (r > 500f && r < 560f) c = Color.Lerp(land, water, (r - 500f) / 60f);
                // speckle
                float n = (float)rng.NextDouble() * 0.08f;
                c = new Color(Mathf.Clamp01(c.r + n - 0.04f), Mathf.Clamp01(c.g + n - 0.04f), Mathf.Clamp01(c.b + n - 0.04f));
                tex.SetPixel(x, y, c);
            }
            // roads (in texture space, y up = +Z)
            void Plot(float wx, float wz, Color c, int rad = 1)
            {
                int px = Mathf.RoundToInt((wx / WorldSize + 0.5f) * size);
                int py = Mathf.RoundToInt((wz / WorldSize + 0.5f) * size);
                for (int dy = -rad; dy <= rad; dy++)
                for (int dx = -rad; dx <= rad; dx++)
                {
                    int X = px + dx, Y = py + dy;
                    if (X >= 0 && X < size && Y >= 0 && Y < size) tex.SetPixel(X, Y, c);
                }
            }
            for (int t = -520; t <= 520; t += 3)
            {
                Plot(0, t, road, 3);
                Plot(t, 10, road, 3);
                Plot(-215, t, road, 2); Plot(215, t, road, 2);
                Plot(t, -215, road, 2); Plot(t, 215, road, 2);
                Plot(-165, t, theme.WaterColor * 0.8f, 3); // canal
            }
            // city blocks
            for (int bx = -5; bx <= 5; bx++)
            for (int bz = -5; bz <= 5; bz++)
            {
                float wx = bx * 38f, wz = bz * 38f;
                for (int i = 0; i < 7; i++)
                    Plot(wx + (float)(rng.NextDouble() - 0.5) * 24f, wz + (float)(rng.NextDouble() - 0.5) * 24f, cityB, 2);
            }
            foreach (var poi in pois)
            {
                // POI squares baked in
                for (int i = 0; i < 5; i++)
                    Plot(poi.Center.x + (float)(rng.NextDouble() - 0.5) * poi.Radius * 0.5f,
                         poi.Center.z + (float)(rng.NextDouble() - 0.5) * poi.Radius * 0.5f,
                         new Color(0.7f, 0.55f, 0.3f), 2);
            }
            tex.Apply();
            return tex;
        }

        private static Sprite ArrowTexture()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = Mathf.Abs(x - s / 2f);
                bool inside = y > 8 && y < 20; // shaft
                bool head = y >= 20 && dx < (y - 16) * 0.9f;
                float a = (inside || head) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        public void UpdateMinimap(Combatant player, SafeZone zone, List<ShotEvent> shots, List<VehicleController> vehicles, float cameraYaw)
        {
            if (player == null || rootRect == null) return;

            if (playerArrow != null)
            {
                playerArrow.localPosition = WorldToLocal(player.transform.position);
                // arrow texture points +Y (north); rotate clockwise negative
                playerArrow.localRotation = Quaternion.Euler(0, 0, -cameraYaw);
            }

            if (zoneImg != null && zone != null)
            {
                bool show = zone.Active;
                zoneImg.gameObject.SetActive(show);
                nextZoneImg.gameObject.SetActive(show && !zone.Shrinking);
                if (show)
                {
                    float d1 = zone.Radius * 2f / WorldSize * mapSize;
                    zoneImg.rectTransform.anchoredPosition = WorldToLocal(new Vector3(zone.Center.x, 0, zone.Center.z));
                    zoneImg.rectTransform.sizeDelta = new Vector2(d1, d1);
                    if (!zone.Shrinking)
                    {
                        float d2 = zone.TargetRadius * 2f / WorldSize * mapSize;
                        nextZoneImg.rectTransform.anchoredPosition = WorldToLocal(new Vector3(zone.TargetCenter.x, 0, zone.TargetCenter.z));
                        nextZoneImg.rectTransform.sizeDelta = new Vector2(d2, d2);
                    }
                }
            }

            // gunfire dots
            int si = 0;
            if (shots != null)
            {
                foreach (var s in shots)
                {
                    if (si >= shotDots.Count) break;
                    if (Vector3.Distance(s.Pos, player.transform.position) > 320f) continue;
                    var d = shotDots[si++];
                    d.gameObject.SetActive(true);
                    d.rectTransform.anchoredPosition = WorldToLocal(s.Pos);
                    float fade = 1f - (Time.time - s.Time) / 5f;
                    var col = d.color;
                    col.a = Mathf.Clamp01(fade);
                    d.color = col;
                }
            }
            for (int i = si; i < shotDots.Count; i++) shotDots[i].gameObject.SetActive(false);

            // vehicle dots (nearby only)
            int vi = 0;
            if (vehicles != null)
            {
                foreach (var v in vehicles)
                {
                    if (vi >= vehicleDots.Count) break;
                    if (v == null || v.Destroyed) continue;
                    if (Vector3.Distance(v.transform.position, player.transform.position) > 280f) continue;
                    var d = vehicleDots[vi++];
                    d.gameObject.SetActive(true);
                    d.rectTransform.anchoredPosition = WorldToLocal(v.transform.position);
                }
            }
            for (int i = vi; i < vehicleDots.Count; i++) vehicleDots[i].gameObject.SetActive(false);
        }
    }
}
