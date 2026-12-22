using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Combat;

namespace IronHorizon.World
{
    /// <summary>Spawns tiered loot at POI anchors and generates death drops.</summary>
    public class LootSpawner : MonoBehaviour
    {
        private readonly List<LootItem> _items = new List<LootItem>();
        public int Count { get { return _items.Count; } }
        public List<LootItem> Items { get { return _items; } }

        public void Populate(WorldContext ctx, int targetCount, System.Random rng)
        {
            List<Vector3> anchors = new List<Vector3>(ctx.Structures.LootAnchors);
            if (anchors.Count == 0) return;

            // Distribute additional outdoor loot near POIs
            for (int i = 0; i < ctx.Map.pois.Length; i++)
            {
                POIDef poi = ctx.Map.pois[i];
                int extra = Mathf.Max(2, poi.buildingCount / 2);
                for (int k = 0; k < extra; k++)
                {
                    float a = (float)(rng.NextDouble() * Math.PI * 2);
                    float r = (float)(rng.NextDouble() * poi.radius * 0.85);
                    float x = poi.x + Mathf.Cos(a) * r;
                    float z = poi.z + Mathf.Sin(a) * r;
                    float y = ctx.Terrain.SampleHeight(x, z);
                    if (y > ctx.Map.waterLevel + 0.5f) anchors.Add(new Vector3(x, y, z));
                }
            }

            int desired = Mathf.Min(targetCount, anchors.Count);
            for (int i = 0; i < desired; i++)
            {
                int idx = rng.Next(anchors.Count);
                Vector3 pos = anchors[idx];
                anchors.RemoveAt(idx);
                int tier = TierForPosition(ctx, pos, rng);
                LootType type = PickType(rng, tier);
                LootItem item = LootItem.Create(pos, type, tier, rng);
                _items.Add(item);
            }
        }

        private int TierForPosition(WorldContext ctx, Vector3 pos, System.Random rng)
        {
            for (int i = 0; i < ctx.Map.pois.Length; i++)
            {
                POIDef p = ctx.Map.pois[i];
                float dx = pos.x - p.x, dz = pos.z - p.z;
                if (dx * dx + dz * dz < p.radius * p.radius * 1.3f)
                    return Mathf.Clamp(p.lootTier + (rng.NextDouble() < 0.25 ? -1 : 0), 1, 4);
            }
            return 1;
        }

        private static LootType PickType(System.Random rng, int tier)
        {
            double r = rng.NextDouble();
            if (r < 0.22) return LootType.Weapon;
            if (r < 0.44) return LootType.Ammo;
            if (r < 0.53) return LootType.Medkit;
            if (r < 0.62) return LootType.Bandage;
            if (r < 0.67) return LootType.EnergyDrink;
            if (r < 0.75) return LootType.Vest;
            if (r < 0.82) return LootType.Helmet;
            if (r < 0.88) return LootType.Backpack;
            if (r < 0.95) return LootType.Attachment;
            return LootType.Grenade;
        }

        public LootItem FindNearest(Vector3 position, float radius, PlayerInventory inventory)
        {
            LootItem best = null;
            float bestDist = radius * radius;
            for (int i = 0; i < _items.Count; i++)
            {
                LootItem item = _items[i];
                if (item == null || item.Collected) continue;
                float d = (item.transform.position - position).sqrMagnitude;
                if (d < bestDist && (inventory == null || item.CanCollect(inventory)))
                {
                    bestDist = d;
                    best = item;
                }
            }
            return best;
        }

        public void SpawnDeathDrop(Vector3 position, WeaponInstance weapon, ArmorLevel vest, ArmorLevel helmet, System.Random rng)
        {
            if (weapon != null)
            {
                LootItem w = LootItem.Create(position + new Vector3(0.6f, 0, 0), LootType.Weapon, 2, rng);
                w.Weapon = new WeaponInstance(weapon.Id);
                w.Weapon.reserveAmmo = Mathf.Max(20, weapon.reserveAmmo);
                w.Label = weapon.Definition.displayName;
                _items.Add(w);
            }
            LootItem ammo = LootItem.Create(position + new Vector3(-0.6f, 0, 0), LootType.Ammo, 1, rng);
            ammo.Ammo = weapon != null ? weapon.Definition.ammoType : AmmoType.Light;
            ammo.Amount = 40;
            ammo.Label = ammo.Ammo + " Ammo x40";
            _items.Add(ammo);

            if (rng.NextDouble() < 0.65)
                _items.Add(LootItem.Create(position + new Vector3(0, 0, 0.7f), LootType.Medkit, 1, rng));
            if (vest != ArmorLevel.None && rng.NextDouble() < 0.5)
            {
                LootItem v = LootItem.Create(position + new Vector3(0.8f, 0, -0.6f), LootType.Vest, 1, rng);
                v.Armor = vest;
                _items.Add(v);
            }
            if (helmet != ArmorLevel.None && rng.NextDouble() < 0.4)
            {
                LootItem h = LootItem.Create(position + new Vector3(-0.8f, 0, -0.6f), LootType.Helmet, 1, rng);
                h.Armor = helmet;
                _items.Add(h);
            }
        }
    }
}
