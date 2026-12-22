using UnityEngine;

namespace Voidstrike
{
    /// <summary>Physical loot drop. Bots consume pickups near their loot targets too,
    /// so the loot economy is contested between player and AI.</summary>
    public class LootPickup : MonoBehaviour
    {
        public ItemKind Kind;
        public string WeaponId;
        public string Label;
        public bool Taken;

        private GameObject visual;
        private Transform disc;
        private float baseY;
        private float seed;

        public static string LabelFor(ItemKind kind, string weaponId)
        {
            switch (kind)
            {
                case ItemKind.WeaponRifle:
                case ItemKind.WeaponSMG:
                case ItemKind.WeaponShotgun:
                case ItemKind.WeaponSniper:
                case ItemKind.WeaponDMR:
                case ItemKind.WeaponLMG:
                case ItemKind.WeaponPistol:
                    var def = Configs.Weapon(weaponId);
                    return def != null ? def.name : "Weapon";
                case ItemKind.Ammo: return "Ammo x60";
                case ItemKind.Medkit: return "Med Kit";
                case ItemKind.Bandage: return "Bandage";
                case ItemKind.Grenade: return "Frag Grenade";
                case ItemKind.ArmorLv2: return "Armor Lv2";
                case ItemKind.ArmorLv3: return "Armor Lv3";
                case ItemKind.HelmetLv2: return "Helmet Lv2";
                case ItemKind.HelmetLv3: return "Helmet Lv3";
                case ItemKind.BackpackLv2: return "Backpack Lv2";
                case ItemKind.BackpackLv3: return "Backpack Lv3";
                case ItemKind.Scope2x: return "2x Scope";
                case ItemKind.Scope4x: return "4x Scope";
                case ItemKind.Grip: return "Vertical Grip";
                case ItemKind.ExtendedMag: return "Extended Mag";
                case ItemKind.Stock: return "Stock";
                case ItemKind.Coin: return "Coins";
                default: return "Loot";
            }
        }

        public static LootPickup Spawn(ItemKind kind, string weaponId, Vector3 pos, Transform parent)
        {
            var go = new GameObject("Loot_" + kind);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var pickup = go.AddComponent<LootPickup>();
            pickup.Kind = kind;
            pickup.WeaponId = weaponId;
            pickup.Label = LabelFor(kind, weaponId);
            pickup.seed = UnityEngine.Random.Range(0f, 10f);
            pickup.BuildVisual(kind, weaponId);
            return pickup;
        }

        private bool IsWeaponKind => Kind == ItemKind.WeaponRifle || Kind == ItemKind.WeaponSMG || Kind == ItemKind.WeaponShotgun
                                  || Kind == ItemKind.WeaponSniper || Kind == ItemKind.WeaponDMR || Kind == ItemKind.WeaponLMG
                                  || Kind == ItemKind.WeaponPistol;

        private void BuildVisual(ItemKind kind, string weaponId)
        {
            visual = new GameObject("Visual");
            visual.transform.SetParent(gameObject);
            baseY = 0.55f;
            visual.transform.localPosition = new Vector3(0, baseY, 0);

            // rarity glow disc
            Color discColor = IsWeaponKind ? new Color(1f, 0.72f, 0.15f, 0.75f)
                : kind == ItemKind.ArmorLv3 || kind == ItemKind.HelmetLv3 || kind == ItemKind.BackpackLv3 ? new Color(0.8f, 0.3f, 1f, 0.75f)
                : kind == ItemKind.Coin ? new Color(1f, 0.85f, 0.2f, 0.8f)
                : new Color(0.25f, 0.9f, 0.4f, 0.6f);
            disc = Dyn.Mesh(gameObject, MatLib.Unlit(discColor), MeshLib.Cylinder, new Vector3(0, 0.06f, 0), new Vector3(1.5f, 0.05f, 1.5f), "GlowDisc");
            var discMr = disc.GetComponent<MeshRenderer>();
            if (discMr != null) discMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var matOlive = MatLib.Solid(new Color(0.32f, 0.38f, 0.2f), 0.1f, 0.6f);
            switch (kind)
            {
                case ItemKind.WeaponRifle:
                case ItemKind.WeaponSMG:
                case ItemKind.WeaponShotgun:
                case ItemKind.WeaponSniper:
                case ItemKind.WeaponDMR:
                case ItemKind.WeaponLMG:
                case ItemKind.WeaponPistol:
                    {
                        var def = Configs.Weapon(weaponId);
                        var view = WeaponModels.Build(def, Configs.WeaponSkin("std"));
                        view.transform.SetParent(visual);
                        view.transform.localScale = Vector3.one * 1.15f;
                        view.transform.localRotation = Quaternion.Euler(0, seed * 40f, 0);
                        break;
                    }
                case ItemKind.Ammo:
                    Dyn.Box(visual, matOlive, Vector3.zero, new Vector3(0.55f, 0.3f, 0.4f), "AmmoBox");
                    Dyn.Box(visual, MatLib.Solid(new Color(0.2f, 0.24f, 0.14f)), new Vector3(0, 0.18f, 0), new Vector3(0.57f, 0.07f, 0.42f), "AmmoLid");
                    break;
                case ItemKind.Medkit:
                    {
                        var mat = MatLib.Textured(ProceduralTextures.MedkitFace(), 0f, 0.5f);
                        Dyn.Box(visual, mat, Vector3.zero, new Vector3(0.52f, 0.36f, 0.4f), "Medkit");
                        break;
                    }
                case ItemKind.Bandage:
                    Dyn.Box(visual, MatLib.Solid(new Color(0.9f, 0.88f, 0.82f)), Vector3.zero, new Vector3(0.34f, 0.22f, 0.3f), "Bandage");
                    Dyn.Box(visual, MatLib.Solid(new Color(0.85f, 0.15f, 0.15f)), new Vector3(0, 0.02f, 0), new Vector3(0.36f, 0.08f, 0.12f), "BandageStripe");
                    break;
                case ItemKind.Grenade:
                    Dyn.Mesh(visual, MatLib.Solid(new Color(0.22f, 0.32f, 0.18f), 0.4f, 0.35f), MeshLib.Sphere, Vector3.zero, new Vector3(0.3f, 0.36f, 0.3f), "GrenadeBody");
                    Dyn.Mesh(visual, MatLib.Solid(new Color(0.35f, 0.36f, 0.38f), 0.6f, 0.3f), MeshLib.Cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.12f, 0.12f, 0.12f), "GrenadeTop");
                    break;
                case ItemKind.ArmorLv2:
                case ItemKind.ArmorLv3:
                    {
                        var c = kind == ItemKind.ArmorLv3 ? new Color(0.12f, 0.12f, 0.14f) : new Color(0.25f, 0.3f, 0.2f);
                        Dyn.Box(visual, MatLib.Solid(c, 0.2f, 0.6f), Vector3.zero, new Vector3(0.52f, 0.6f, 0.3f), "ArmorVest");
                        Dyn.Box(visual, MatLib.Solid(new Color(0.15f, 0.15f, 0.16f)), new Vector3(0, 0.05f, 0.16f), new Vector3(0.4f, 0.14f, 0.04f), "VestPlate");
                        if (kind == ItemKind.ArmorLv3)
                            Dyn.Box(visual, MatLib.Solid(new Color(0.95f, 0.7f, 0.15f), 0.7f, 0.3f), new Vector3(0, 0.22f, 0.17f), new Vector3(0.3f, 0.08f, 0.03f), "GoldTrim");
                        break;
                    }
                case ItemKind.HelmetLv2:
                case ItemKind.HelmetLv3:
                    {
                        var c = kind == ItemKind.HelmetLv3 ? new Color(0.14f, 0.15f, 0.18f) : new Color(0.3f, 0.34f, 0.24f);
                        Dyn.Mesh(visual, MatLib.Solid(c, 0.35f, 0.4f), MeshLib.Sphere, Vector3.zero, new Vector3(0.5f, 0.38f, 0.5f), "Helmet");
                        Dyn.Box(visual, MatLib.Solid(c, 0.35f, 0.4f), new Vector3(0, -0.06f, 0.2f), new Vector3(0.44f, 0.05f, 0.2f), "HelmetBrim");
                        break;
                    }
                case ItemKind.BackpackLv2:
                case ItemKind.BackpackLv3:
                    {
                        var c = kind == ItemKind.BackpackLv3 ? new Color(0.18f, 0.2f, 0.3f) : new Color(0.34f, 0.36f, 0.22f);
                        float s = kind == ItemKind.BackpackLv3 ? 0.62f : 0.55f;
                        Dyn.Box(visual, MatLib.Solid(c, 0f, 0.7f), Vector3.zero, new Vector3(s * 0.85f, s, s * 0.5f), "Backpack");
                        Dyn.Mesh(visual, MatLib.Solid(new Color(0.55f, 0.5f, 0.38f)), MeshLib.Cylinder, new Vector3(0, s * 0.62f, 0), new Vector3(0.4f, 0.14f, 0.4f), "Bedroll");
                        break;
                    }
                case ItemKind.Scope2x:
                case ItemKind.Scope4x:
                    {
                        var sc = Dyn.Mesh(visual, MatLib.Solid(new Color(0.1f, 0.1f, 0.12f), 0.5f, 0.3f), MeshLib.Cylinder, Vector3.zero,
                            new Vector3(0.16f, kind == ItemKind.Scope4x ? 0.42f : 0.3f, 0.16f), "Scope");
                        sc.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                        break;
                    }
                case ItemKind.Grip:
                    Dyn.Box(visual, MatLib.Solid(new Color(0.12f, 0.12f, 0.13f), 0.3f, 0.5f), Vector3.zero, new Vector3(0.12f, 0.34f, 0.14f), "Grip");
                    break;
                case ItemKind.ExtendedMag:
                    {
                        var m = Dyn.Box(visual, MatLib.Solid(new Color(0.14f, 0.14f, 0.15f), 0.4f, 0.4f), Vector3.zero, new Vector3(0.14f, 0.42f, 0.18f), "Mag");
                        m.transform.localRotation = Quaternion.Euler(14f, 0, 0);
                        break;
                    }
                case ItemKind.Stock:
                    Dyn.Box(visual, MatLib.Solid(new Color(0.16f, 0.16f, 0.17f), 0.3f, 0.5f), Vector3.zero, new Vector3(0.14f, 0.2f, 0.5f), "Stock");
                    break;
                case ItemKind.Coin:
                    {
                        var coin = Dyn.Mesh(visual, MatLib.Solid(new Color(1f, 0.8f, 0.2f), 0.85f, 0.25f), MeshLib.Cylinder, Vector3.zero,
                            new Vector3(0.42f, 0.09f, 0.42f), "Coin");
                        coin.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                        break;
                    }
                default:
                    Dyn.Box(visual, matOlive, Vector3.zero, new Vector3(0.4f, 0.4f, 0.4f), "Crate");
                    break;
            }
        }

        private void Update()
        {
            if (Taken) return;
            float t = Time.time + seed;
            if (visual != null)
            {
                visual.transform.Rotate(0, (Kind == ItemKind.Coin ? 160f : 55f) * Time.deltaTime, 0);
                visual.transform.localPosition = new Vector3(0, baseY + Mathf.Sin(t * 2.4f) * 0.09f, 0);
            }
            if (disc != null)
            {
                float s = 1.5f + Mathf.Sin(t * 3.2f) * 0.18f;
                disc.localScale = new Vector3(s, 0.05f, s);
            }
        }

        /// <summary>Apply to a fighter. Returns description on success, null if not applicable (keeps the pickup).</summary>
        public string TryApplyTo(Combatant target)
        {
            if (Taken || target == null || !target.Alive) return null;
            string desc;
            if (IsWeaponKind)
            {
                var def = Configs.Weapon(WeaponId);
                string replaced;
                desc = target.Inv.AddWeapon(def, out replaced);
                if (replaced != null && target.IsPlayer && MatchManager.Instance != null)
                    MatchManager.Instance.SpawnDroppedWeapon(replaced, transform.position + Vector3.up * 0.4f);
                if (target.Weapons != null) target.Weapons.RefreshModelWeapon();
            }
            else
            {
                desc = target.Inv.AddItem(Kind);
            }
            if (desc == null) return null;
            Taken = true;
            Destroy(gameObject);
            return desc;
        }

        /// <summary>Remove without granting (bot abstract looting consumed it).</summary>
        public void SilentTake()
        {
            if (Taken) return;
            Taken = true;
            Destroy(gameObject);
        }
    }
}
