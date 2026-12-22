using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Combat;
using IronHorizon.Player;

namespace IronHorizon.World
{
    /// <summary>Ground loot pickup with procedural visual, rarity beacon and inventory transfer.</summary>
    public class LootItem : MonoBehaviour
    {
        public LootType Type;
        public WeaponInstance Weapon;
        public AttachmentType Attachment;
        public AmmoType Ammo;
        public ArmorLevel Armor;
        public GrenadeType Grenade;
        public int Amount = 1;
        public int Tier = 1;
        public string Label = "Loot";
        public bool Collected { get; private set; }

        private Vector3 _basePos;
        private Transform _beacon;
        private float _phase;

        public static LootItem Create(Vector3 position, LootType type, int tier, System.Random rng)
        {
            GameObject go = PrefabFactory.Instantiate("LootDrop", position + Vector3.up * 0.45f, Quaternion.identity);
            go.name = "Loot_" + type;
            LootItem item = go.GetOrAdd<LootItem>();
            item.Type = type;
            item.Tier = tier;
            item._basePos = go.transform.position;
            item._phase = (float)(rng != null ? rng.NextDouble() * 6.28 : Random.value * 6.28);

            Color glow = Color.white;
            switch (type)
            {
                case LootType.Weapon:
                    WeaponId wid = WeaponDatabase.RandomWeapon(rng, Mathf.Clamp(tier + 1, 1, 4));
                    item.Weapon = new WeaponInstance(wid);
                    item.Label = item.Weapon.Definition.displayName;
                    glow = TierColor(item.Weapon.Definition.rarityTier);
                    GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    body.transform.SetParent(go.transform, false);
                    body.transform.localScale = new Vector3(0.9f, 0.18f, 0.18f);
                    body.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(new Color(0.18f, 0.2f, 0.23f));
                    Object.Destroy(body.GetComponent<Collider>());
                    GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    barrel.transform.SetParent(go.transform, false);
                    barrel.transform.localPosition = new Vector3(0.62f, 0.02f, 0f);
                    barrel.transform.localScale = new Vector3(0.45f, 0.08f, 0.08f);
                    barrel.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(new Color(0.35f, 0.37f, 0.4f));
                    Object.Destroy(barrel.GetComponent<Collider>());
                    break;

                case LootType.Ammo:
                    item.Ammo = (AmmoType)(rng != null ? rng.Next(5) : Random.Range(0, 5));
                    item.Amount = 30;
                    item.Label = item.Ammo + " Ammo x30";
                    glow = new Color(0.95f, 0.78f, 0.26f);
                    BuildSimpleMesh(go, PrimitiveType.Cube, new Vector3(0.42f, 0.26f, 0.28f), new Color(0.48f, 0.42f, 0.24f));
                    break;

                case LootType.Medkit:
                    item.Amount = 1;
                    item.Label = "Medkit";
                    glow = new Color(0.18f, 0.92f, 0.38f);
                    BuildSimpleMesh(go, PrimitiveType.Cube, new Vector3(0.44f, 0.3f, 0.36f), new Color(0.92f, 0.94f, 0.95f));
                    GameObject cross1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cross1.transform.SetParent(go.transform, false);
                    cross1.transform.localScale = new Vector3(0.26f, 0.04f, 0.08f);
                    cross1.transform.localPosition = new Vector3(0, 0.16f, 0);
                    cross1.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(new Color(0.88f, 0.14f, 0.14f));
                    Object.Destroy(cross1.GetComponent<Collider>());
                    break;

                case LootType.Bandage:
                    item.Amount = 2 + (rng != null ? rng.Next(3) : Random.Range(0, 3));
                    item.Label = "Bandage x" + item.Amount;
                    glow = new Color(0.55f, 0.95f, 0.55f);
                    BuildSimpleMesh(go, PrimitiveType.Cylinder, new Vector3(0.18f, 0.32f, 0.18f), new Color(0.9f, 0.88f, 0.82f));
                    break;

                case LootType.EnergyDrink:
                    item.Amount = 1;
                    item.Label = "Energy Drink";
                    glow = new Color(0.95f, 0.55f, 0.2f);
                    BuildSimpleMesh(go, PrimitiveType.Cylinder, new Vector3(0.18f, 0.42f, 0.18f), new Color(0.2f, 0.62f, 0.88f));
                    break;

                case LootType.Vest:
                    item.Armor = (ArmorLevel)Mathf.Clamp(tier, 1, 3);
                    item.Label = "Level " + (int)item.Armor + " Vest";
                    glow = new Color(0.28f, 0.62f, 0.98f);
                    BuildSimpleMesh(go, PrimitiveType.Cube, new Vector3(0.55f, 0.65f, 0.25f), new Color(0.24f, 0.3f, 0.36f));
                    break;

                case LootType.Helmet:
                    item.Armor = (ArmorLevel)Mathf.Clamp(tier, 1, 3);
                    item.Label = "Level " + (int)item.Armor + " Helmet";
                    glow = new Color(0.28f, 0.62f, 0.98f);
                    BuildSimpleMesh(go, PrimitiveType.Sphere, new Vector3(0.42f, 0.34f, 0.42f), new Color(0.26f, 0.32f, 0.38f));
                    break;

                case LootType.Backpack:
                    item.Amount = Mathf.Clamp(tier, 1, 3);
                    item.Label = "Level " + item.Amount + " Backpack";
                    glow = new Color(0.72f, 0.52f, 0.95f);
                    BuildSimpleMesh(go, PrimitiveType.Cube, new Vector3(0.48f, 0.62f, 0.28f), new Color(0.32f, 0.36f, 0.24f));
                    break;

                case LootType.Attachment:
                    item.Attachment = (AttachmentType)(rng != null ? rng.Next(7) : Random.Range(0, 7));
                    item.Label = AttachmentDatabase.Get(item.Attachment).displayName;
                    glow = new Color(0.78f, 0.42f, 0.98f);
                    BuildSimpleMesh(go, PrimitiveType.Cube, new Vector3(0.28f, 0.22f, 0.2f), new Color(0.22f, 0.24f, 0.28f));
                    break;

                case LootType.Grenade:
                    item.Grenade = rng != null && rng.NextDouble() < 0.25 ? GrenadeType.Smoke : GrenadeType.Frag;
                    item.Amount = 1;
                    item.Label = item.Grenade == GrenadeType.Frag ? "Frag Grenade" : "Smoke Grenade";
                    glow = new Color(0.98f, 0.42f, 0.18f);
                    BuildSimpleMesh(go, PrimitiveType.Sphere, Vector3.one * 0.26f, new Color(0.22f, 0.28f, 0.2f));
                    break;
            }

            // Glowing rarity beacon ring
            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beacon.name = "Beacon";
            beacon.transform.SetParent(go.transform, false);
            beacon.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            beacon.transform.localScale = new Vector3(0.9f, 0.025f, 0.9f);
            Object.Destroy(beacon.GetComponent<Collider>());
            beacon.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(new Color(glow.r, glow.g, glow.b, 0.55f), true);
            item._beacon = beacon.transform;
            return item;
        }

        private static void BuildSimpleMesh(GameObject parent, PrimitiveType type, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.transform.SetParent(parent.transform, false);
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(color);
            Object.Destroy(part.GetComponent<Collider>());
        }

        private static Color TierColor(int tier)
        {
            switch (tier)
            {
                case 1: return new Color(0.75f, 0.78f, 0.82f);
                case 2: return new Color(0.28f, 0.65f, 0.98f);
                case 3: return new Color(0.75f, 0.42f, 0.98f);
                default: return new Color(1f, 0.66f, 0.18f);
            }
        }

        private void Update()
        {
            if (Collected) return;
            float t = Time.time * 2.2f + _phase;
            transform.position = _basePos + Vector3.up * (Mathf.Sin(t) * 0.09f);
            transform.Rotate(0f, 65f * Time.deltaTime, 0f);
            if (_beacon != null) _beacon.localRotation = Quaternion.identity;
        }

        public bool CanCollect(PlayerInventory inventory)
        {
            return !Collected && inventory != null && inventory.CanAccept(this);
        }

        public bool Collect(PlayerInventory inventory)
        {
            if (!CanCollect(inventory)) return false;
            bool ok = inventory.AddLoot(this);
            if (!ok) return false;
            Collected = true;
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play2D(SoundId.Pickup, 0.5f);
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile != null) profile.IncrementMetric("loot", 1);
            Destroy(gameObject);
            return true;
        }
    }
}
