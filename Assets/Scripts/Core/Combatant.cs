using System;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>One carried weapon + its attachments/ammo state.</summary>
    public class WeaponInstance
    {
        public WeaponDef Def;
        public int AmmoInMag;
        public int Reserve;
        public int ScopeLv;   // 0 none, 1 = 2x, 2 = 4x
        public int MagLv;     // 0 none, 1 extended, 2 extended+
        public int GripLv;    // 0 none, 1 vertical grip, 2 angled grip
        public int StockLv;   // 0 none, 1 stock

        public static WeaponInstance Create(WeaponDef def)
        {
            var w = new WeaponInstance { Def = def };
            w.AmmoInMag = Mathf.Min(def.magSize, Mathf.Max(def.magSize, def.reserveStart));
            w.AmmoInMag = def.IsMelee ? 999 : Mathf.Min(def.magSize, def.magSize);
            w.Reserve = def.IsMelee ? 0 : Mathf.Max(0, def.reserveStart - def.magSize);
            if (!def.IsMelee && w.AmmoInMag > def.magSize) w.AmmoInMag = def.magSize;
            return w;
        }

        public int EffectiveMagSize
        {
            get
            {
                if (Def.IsMelee) return 999;
                int bonus = MagLv == 2 ? (Def.Kind == WeaponKind.LMG ? 40 : 15) : MagLv == 1 ? (Def.Kind == WeaponKind.LMG ? 20 : 8) : 0;
                return Def.magSize + bonus;
            }
        }

        public float EffectiveZoom
        {
            get
            {
                float z = Def.zoom;
                if (ScopeLv == 1) z *= 1.6f;
                else if (ScopeLv >= 2) z *= 2.3f;
                return Mathf.Max(1f, z);
            }
        }

        public float SpreadMultiplier => (1f - GripLv * 0.14f) * (1f - StockLv * 0.08f);
        public float RecoilMultiplier => (1f - GripLv * 0.08f) * (1f - StockLv * 0.18f);
        public float ReloadMultiplier => 1f + MagLv * 0.08f + StockLv * 0.05f;
        public bool IsMelee => Def.IsMelee;
    }

    /// <summary>Backpack, consumables, armour states for one fighter.</summary>
    public class Inventory : MonoBehaviour
    {
        public readonly System.Collections.Generic.List<WeaponInstance> Weapons = new System.Collections.Generic.List<WeaponInstance>();
        private WeaponInstance melee;
        public WeaponInstance Melee
        {
            get
            {
                if (melee == null) melee = WeaponInstance.Create(Configs.Weapon("knife"));
                return melee;
            }
        }

        public int CurrentIndex; // 0..Weapons.Count-1, or -1 = melee
        public WeaponInstance Current => CurrentIndex < 0 || Weapons.Count == 0 ? Melee
            : Weapons[Mathf.Clamp(CurrentIndex, 0, Weapons.Count - 1)];

        public int Grenades;
        public int Medkits;
        public int Bandages;
        public int ArmorLevel;      // 0 none, 2, 3
        public int HelmetLevel;     // 0 none, 2, 3
        public int BackpackLevel = 1;
        public float ArmorPool;
        public int MatchCoins;

        public event Action Changed;

        public float ArmorPoolMax => ArmorLevel >= 3 ? 120f : ArmorLevel == 2 ? 70f : 0f;
        public float HelmetDamageMultiplier => HelmetLevel >= 3 ? 0.5f : HelmetLevel == 2 ? 0.72f : 1f;

        private void Notify() { if (Changed != null) Changed.Invoke(); }

        /// <summary>Add a weapon. Returns a description for UI toasts (and drops the replaced weapon id if any).</summary>
        public string AddWeapon(WeaponDef def, out string replacedId)
        {
            replacedId = null;
            if (def == null) return null;
            foreach (var w in Weapons)
            {
                if (w.Def.id == def.id)
                {
                    w.Reserve += def.reserveStart;
                    Notify();
                    return "+" + def.reserveStart + " ammo";
                }
            }
            var inst = WeaponInstance.Create(def);
            // starting gun loadout: keep pistol as sidearm when we have 2 slots
            if (Weapons.Count < 2)
            {
                Weapons.Add(inst);
                CurrentIndex = Weapons.Count - 1;
                Notify();
                return def.name;
            }
            // replace the non-pistol/non-current slot preferring the weaker gun
            int idx = CurrentIndex == 0 ? 1 : 0;
            if (Weapons[idx].Def.kind == (int)WeaponKind.Pistol && Weapons.Count > 1) idx = 1 - idx;
            replacedId = Weapons[idx].Def.id;
            Weapons[idx] = inst;
            CurrentIndex = idx;
            Notify();
            return def.name;
        }

        public void AddAmmo(int amount)
        {
            foreach (var w in Weapons)
            {
                if (w.Def.IsMelee) continue;
                w.Reserve = Mathf.Min(500, w.Reserve + amount);
            }
            Notify();
        }

        /// <returns>UI description, or null if the item could not be carried (full/no use).</returns>
        public string AddItem(ItemKind kind, string weaponId = null, int amount = 1)
        {
            string desc = null;
            switch (kind)
            {
                case ItemKind.Medkit: Medkits += amount; desc = "Med Kit"; break;
                case ItemKind.Bandage: Bandages += amount; desc = "Bandage"; break;
                case ItemKind.Grenade: Grenades += amount; desc = "Frag Grenade"; break;
                case ItemKind.Ammo: AddAmmo(60 * amount); desc = "+60 Ammo"; break;
                case ItemKind.Coin: MatchCoins += 25 * amount; desc = "+25 Coins"; break;
                case ItemKind.ArmorLv2:
                    if (ArmorLevel < 2) { ArmorLevel = 2; ArmorPool = ArmorPoolMax; desc = "Armor Lv2"; } break;
                case ItemKind.ArmorLv3:
                    if (ArmorLevel < 3) { ArmorLevel = 3; ArmorPool = ArmorPoolMax; desc = "Armor Lv3"; } break;
                case ItemKind.HelmetLv2:
                    if (HelmetLevel < 2) { HelmetLevel = 2; desc = "Helmet Lv2"; } break;
                case ItemKind.HelmetLv3:
                    if (HelmetLevel < 3) { HelmetLevel = 3; desc = "Helmet Lv3"; } break;
                case ItemKind.BackpackLv2:
                    if (BackpackLevel < 2) { BackpackLevel = 2; desc = "Backpack Lv2"; } break;
                case ItemKind.BackpackLv3:
                    if (BackpackLevel < 3) { BackpackLevel = 3; desc = "Backpack Lv3"; } break;
                case ItemKind.Scope2x: desc = ApplyAttachment(1, 0, 0, 0, "2x Scope"); break;
                case ItemKind.Scope4x: desc = ApplyAttachment(2, 0, 0, 0, "4x Scope"); break;
                case ItemKind.Grip: desc = ApplyAttachment(0, 0, 1, 0, "Grip"); break;
                case ItemKind.ExtendedMag: desc = ApplyAttachment(0, 1, 0, 0, "Extended Mag"); break;
                case ItemKind.Stock: desc = ApplyAttachment(0, 0, 0, 1, "Stock"); break;
                default:
                    if (weaponId != null)
                    {
                        string rep;
                        desc = AddWeapon(Configs.Weapon(weaponId), out rep);
                        if (rep != null) desc += " (dropped " + rep + ")";
                    }
                    break;
            }
            if (desc != null) Notify();
            return desc;
        }

        private string ApplyAttachment(int scope, int mag, int grip, int stock, string label)
        {
            // Prefer current weapon, else the weapon with the lowest matching level.
            WeaponInstance best = null;
            int bestLv = 99;
            foreach (var w in Weapons)
            {
                if (w.Def.IsMelee) continue;
                int lv = scope > 0 ? w.ScopeLv : mag > 0 ? w.MagLv : grip > 0 ? w.GripLv : w.StockLv;
                int want = scope > 0 ? scope : mag > 0 ? mag : grip > 0 ? grip : stock;
                if (lv >= want) continue;
                if (w == Current) { best = w; bestLv = -1; break; }
                if (lv < bestLv) { bestLv = lv; best = w; }
            }
            if (best == null) return null;
            if (scope > 0) best.ScopeLv = Mathf.Max(best.ScopeLv, scope);
            if (mag > 0) best.MagLv = Mathf.Max(best.MagLv, mag);
            if (grip > 0) best.GripLv = Mathf.Max(best.GripLv, grip);
            if (stock > 0) best.StockLv = Mathf.Max(best.StockLv, stock);
            Notify();
            return label + " (" + best.Def.name + ")";
        }

        public bool HasAnyHeal => Medkits > 0 || Bandages > 0;
    }

    /// <summary>
    /// Health/armour/kill bookkeeping shared by the human player and every bot.
    /// </summary>
    public class Combatant : MonoBehaviour
    {
        public int Id;
        public string DisplayName = "Fighter";
        public bool IsPlayer;
        public bool Alive = true;
        public float Hp = 200f;
        public float MaxHp = 200f;
        public int Kills;
        public int HeadshotKills;
        public int DamageDealt;
        public float SurvivalTime;

        public Inventory Inv { get; private set; }
        public CharacterModel Model;
        public WeaponController Weapons;
        public VehicleController InVehicle;
        public Vector3 ExternalVelocity;
        public Vector3 LastDamageFrom;
        public float LastDamageTime = -99f;
        public bool IsHealing;
        public float HealTimer;
        public float HealAmount;
        public bool Landed;      // finished the drop
        public bool IsCrouching;
        public bool IsProning;

        public event Action<Combatant, float, bool, Vector3> Damaged;      // (victim, amount, headshot, fromPos)
        public event Action<Combatant, Combatant, bool, string> Died;      // (killer, victim, headshot, weapon)
        public event Action<Combatant> Healed;

        private void Awake()
        {
            Inv = GetComponent<Inventory>();
            if (Inv == null) Inv = gameObject.AddComponent<Inventory>();
        }

        public float Hp01 => Mathf.Clamp01(Hp / MaxHp);
        public float Armor01 => Inv != null && Inv.ArmorPoolMax > 0f ? Inv.ArmorPool / Inv.ArmorPoolMax : 0f;

        public void StartHeal(float duration, float amount)
        {
            if (!Alive || IsHealing) return;
            IsHealing = true;
            HealTimer = duration;
            HealAmount = amount;
        }

        public void CancelHeal() { IsHealing = false; HealTimer = 0f; }

        private void Update()
        {
            if (!Alive) return;
            SurvivalTime += Time.deltaTime;
            if (IsHealing)
            {
                HealTimer -= Time.deltaTime;
                if (HealTimer <= 0f)
                {
                    IsHealing = false;
                    Hp = Mathf.Min(MaxHp, Hp + HealAmount);
                    if (Healed != null) Healed.Invoke(this);
                }
            }
            if (ExternalVelocity.sqrMagnitude > 0.01f)
            {
                transform.position += ExternalVelocity * Time.deltaTime;
                ExternalVelocity = Vector3.Lerp(ExternalVelocity, Vector3.zero, Time.deltaTime * 4f);
            }
        }

        /// <summary>Returns damage actually dealt to HP (after armour).</summary>
        public float TakeDamage(float amount, Combatant attacker, bool headshot, Vector3 hitPoint, string weaponName = "")
        {
            if (!Alive || amount <= 0f) return 0f;
            CancelHeal();
            float dmg = amount;
            if (headshot && Inv != null) dmg *= Inv.HelmetDamageMultiplier;
            if (Inv != null && Inv.ArmorPool > 0f)
            {
                float absorbed = Mathf.Min(Inv.ArmorPool, dmg * 0.65f);
                Inv.ArmorPool -= absorbed;
                dmg -= absorbed;
            }
            Hp -= dmg;
            LastDamageFrom = hitPoint;
            LastDamageTime = Time.time;
            if (attacker != null && attacker != this)
            {
                attacker.DamageDealt += Mathf.RoundToInt(dmg + amount * 0.15f);
                LastDamageFrom = attacker.transform.position;
            }
            if (Damaged != null) Damaged.Invoke(this, dmg, headshot, LastDamageFrom);

            if (Hp <= 0f)
            {
                Hp = 0f;
                Die(attacker, headshot, weaponName);
                return dmg;
            }
            return dmg;
        }

        private void Die(Combatant killer, bool headshot, string weaponName)
        {
            Alive = false;
            CancelHeal();
            if (killer != null && killer != this)
            {
                killer.Kills++;
                if (headshot) killer.HeadshotKills++;
            }
            if (Model != null) Model.PlayDeath();
            if (Died != null) Died.Invoke(killer, this, headshot, weaponName);
        }

        public void Respawn(Vector3 pos)
        {
            Hp = MaxHp;
            Alive = true;
            SurvivalTime = 0f;
            CancelHeal();
            transform.position = pos;
            if (Model != null) Model.Revive();
        }
    }

    /// <summary>Central bullet resolution used by player weapons and bot fire alike.</summary>
    public static class Ballistics
    {
        public class FireResult
        {
            public bool HitSomething;
            public Combatant Victim;
            public VehicleController Vehicle;
            public bool Headshot;
            public float Damage;
            public Vector3 Point;
            public Vector3 Normal = Vector3.up;
        }

        public static FireResult FireRay(Vector3 origin, Vector3 dir, WeaponDef def, Combatant shooter)
        {
            var res = new FireResult { Point = origin + dir * def.range };
            if (def.range <= 0f) return res;
            var hits = Physics.RaycastAll(origin, dir, def.range, Layers.CombatMask, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return res;
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                var victim = h.collider.GetComponentInParent<Combatant>();
                if (victim != null && victim == shooter) continue; // never hit yourself
                res.HitSomething = true;
                res.Point = h.point;
                res.Normal = h.normal;
                // damage falloff past 50% range
                float fall = 1f;
                float r01 = h.distance / def.range;
                if (r01 > 0.5f) fall = Mathf.Lerp(1f, 0.55f, (r01 - 0.5f) * 2f);
                res.Damage = def.damage * fall;
                res.Vehicle = h.collider.GetComponentInParent<VehicleController>();
                if (victim != null && victim.Alive)
                {
                    res.Victim = victim;
                    res.Headshot = h.collider.gameObject.name == "HeadHitbox"
                                   || (h.point.y > victim.transform.position.y + 1.66f && !victim.IsProning && victim.InVehicle == null);
                    if (res.Headshot) res.Damage *= def.headshotMult;
                }
                return res;
            }
            return res;
        }
    }
}
