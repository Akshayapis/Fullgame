using System;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Combat;
using IronHorizon.World;

namespace IronHorizon.Player
{
    /// <summary>Weapon slots, backpack capacity, ammunition, consumables, armor and attachments.</summary>
    public class PlayerInventory
    {
        public event Action OnChanged;
        public event Action<int> OnWeaponEquipped;

        public WeaponInstance[] Slots = new WeaponInstance[GameConstants.MaxWeaponSlots];
        public int ActiveSlot = 0;
        public int BackpackLevel = 0;
        public int[] Ammo = new int[5];
        public int Medkits = 0;
        public int Bandages = 2;
        public int EnergyDrinks = 1;
        public int FragGrenades = 1;
        public int SmokeGrenades = 0;
        public ArmorLevel Vest = ArmorLevel.None;
        public ArmorLevel Helmet = ArmorLevel.None;

        public int Capacity { get { return 8 + BackpackLevel * 5; } }
        public int UsedCapacity
        {
            get
            {
                int used = Medkits * 2 + Bandages + EnergyDrinks + FragGrenades + SmokeGrenades;
                for (int i = 0; i < Slots.Length; i++) if (Slots[i] != null) used += 3;
                return used;
            }
        }
        public WeaponInstance ActiveWeapon { get { return Slots[ActiveSlot]; } }

        public PlayerInventory()
        {
            Slots[0] = new WeaponInstance(WeaponId.SidearmP18);
            Ammo[(int)AmmoType.Pistol] = 90;
            Ammo[(int)AmmoType.Light] = 60;
            for (int i = 0; i < Slots.Length; i++)
                if (Slots[i] != null) Ammo[(int)Slots[i].Definition.ammoType] = Slots[i].reserveAmmo;
        }

        private void Notify()
        {
            if (OnChanged != null) OnChanged();
        }

        public bool CanAccept(LootItem item)
        {
            if (item == null) return false;
            switch (item.Type)
            {
                case LootType.Weapon:
                    for (int i = 0; i < Slots.Length; i++)
                        if (Slots[i] == null) return true;
                    return false;
                case LootType.Ammo: return Ammo[(int)item.Ammo] < 360;
                case LootType.Medkit: return Medkits < 5 && UsedCapacity + 2 <= Capacity;
                case LootType.Bandage: return Bandages < 10 && UsedCapacity + 1 <= Capacity;
                case LootType.EnergyDrink: return EnergyDrinks < 5 && UsedCapacity + 1 <= Capacity;
                case LootType.Grenade: return FragGrenades + SmokeGrenades < 8;
                case LootType.Vest: return (int)item.Armor > (int)Vest;
                case LootType.Helmet: return (int)item.Armor > (int)Helmet;
                case LootType.Backpack: return item.Amount > BackpackLevel;
                case LootType.Attachment: return ActiveWeapon != null && ActiveWeapon.CanAddAttachment(item.Attachment);
                default: return false;
            }
        }

        public bool AddLoot(LootItem item)
        {
            if (!CanAccept(item)) return false;
            switch (item.Type)
            {
                case LootType.Weapon:
                    int slot = -1;
                    for (int i = 1; i < Slots.Length; i++)
                        if (Slots[i] == null) { slot = i; break; }
                    if (slot < 0)
                    {
                        // Replace active primary weapon and drop old one
                        slot = ActiveSlot == 0 ? 1 : ActiveSlot;
                        Slots[slot] = item.Weapon;
                    }
                    else Slots[slot] = item.Weapon;
                    SyncAmmoToWeapon(Slots[slot]);
                    EquipWeapon(slot);
                    break;

                case LootType.Ammo:
                    AddAmmo(item.Ammo, item.Amount);
                    break;

                case LootType.Medkit: Medkits += item.Amount; break;
                case LootType.Bandage: Bandages += item.Amount; break;
                case LootType.EnergyDrink: EnergyDrinks += item.Amount; break;
                case LootType.Grenade:
                    if (item.Grenade == GrenadeType.Frag) FragGrenades += item.Amount;
                    else SmokeGrenades += item.Amount;
                    break;
                case LootType.Vest: Vest = item.Armor; break;
                case LootType.Helmet: Helmet = item.Armor; break;
                case LootType.Backpack: BackpackLevel = item.Amount; break;
                case LootType.Attachment:
                    if (ActiveWeapon != null) ActiveWeapon.AddAttachment(item.Attachment);
                    break;
            }
            Notify();
            return true;
        }

        private void SyncAmmoToWeapon(WeaponInstance w)
        {
            if (w == null) return;
            int type = (int)w.Definition.ammoType;
            w.reserveAmmo = Mathf.Max(w.reserveAmmo, Mathf.Min(Ammo[type], w.Definition.startingReserve));
            Ammo[type] = w.reserveAmmo;
        }

        public void AddAmmo(AmmoType type, int amount)
        {
            Ammo[(int)type] = Mathf.Min(360, Ammo[(int)type] + amount);
            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i] != null && Slots[i].Definition.ammoType == type)
                    Slots[i].RefillAmmo(amount);
            }
            Notify();
        }

        public bool EquipWeapon(int slot)
        {
            if (slot < 0 || slot >= Slots.Length || Slots[slot] == null) return false;
            ActiveSlot = slot;
            if (OnWeaponEquipped != null) OnWeaponEquipped(slot);
            Notify();
            return true;
        }

        public void CycleWeapon()
        {
            for (int step = 1; step <= Slots.Length; step++)
            {
                int next = (ActiveSlot + step) % Slots.Length;
                if (Slots[next] != null) { EquipWeapon(next); return; }
            }
        }

        public void DropActiveWeapon()
        {
            if (Slots[ActiveSlot] == null || ActiveSlot == 0) return; // always keep sidearm
            Slots[ActiveSlot] = null;
            CycleWeapon();
            Notify();
        }

        public bool UseMedical(LootType type, HealthComponent health)
        {
            if (health == null || !health.IsAlive || health.CurrentHealth >= health.MaxHealth) return false;
            if (type == LootType.Medkit && Medkits > 0)
            {
                Medkits--;
                health.Heal(75f);
            }
            else if (type == LootType.Bandage && Bandages > 0)
            {
                Bandages--;
                health.Heal(20f);
            }
            else if (type == LootType.EnergyDrink && EnergyDrinks > 0)
            {
                EnergyDrinks--;
                health.Heal(12f);
            }
            else return false;
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play2D(SoundId.Pickup, 0.45f);
            Notify();
            return true;
        }

        public bool ThrowGrenade(GrenadeType type, Vector3 origin, Vector3 direction, float force,
                                 string ownerId, string ownerName)
        {
            if (type == GrenadeType.Frag && FragGrenades > 0) FragGrenades--;
            else if (type == GrenadeType.Smoke && SmokeGrenades > 0) SmokeGrenades--;
            else return false;
            Grenade.Throw(origin, direction, force, type, ownerId, ownerName);
            Notify();
            return true;
        }

        public void SyncReserveFromActive()
        {
            if (ActiveWeapon != null)
                Ammo[(int)ActiveWeapon.Definition.ammoType] = ActiveWeapon.reserveAmmo;
        }
    }
}
