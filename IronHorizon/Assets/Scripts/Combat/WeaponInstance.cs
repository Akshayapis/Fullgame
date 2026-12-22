using System;
using IronHorizon.Core;
using UnityEngine;

namespace IronHorizon.Combat
{
    /// <summary>Runtime weapon state: ammunition and attached mods (JsonUtility-serializable).</summary>
    [Serializable]
    public class WeaponInstance
    {
        public int weaponId;
        public int ammoInMag;
        public int reserveAmmo;
        public int[] attachments = new int[3];

        [NonSerialized] public float nextFireTime;
        [NonSerialized] public bool isReloading;

        public WeaponInstance() { }

        public WeaponInstance(WeaponId id)
        {
            WeaponDefinition def = WeaponDatabase.Get(id);
            weaponId = (int)id;
            ammoInMag = def.magazineSize;
            reserveAmmo = def.startingReserve;
            attachments = new int[] { -1, -1, -1 };
        }

        public WeaponDefinition Definition { get { return WeaponDatabase.Get((WeaponId)weaponId); } }
        public WeaponId Id { get { return (WeaponId)weaponId; } }

        public int MagazineCapacity
        {
            get
            {
                int bonus = 0;
                for (int i = 0; i < attachments.Length; i++)
                    if (attachments[i] >= 0)
                        bonus += AttachmentDatabase.Get((AttachmentType)attachments[i]).magazineBonus;
                return Definition.magazineSize + bonus;
            }
        }

        public bool HasAttachment(AttachmentType type)
        {
            return AttachmentDatabase.Has(type, attachments);
        }

        public bool CanAddAttachment(AttachmentType type)
        {
            if (HasAttachment(type)) return false;
            for (int i = 0; i < attachments.Length; i++)
                if (attachments[i] < 0) return true;
            return false;
        }

        public bool AddAttachment(AttachmentType type)
        {
            if (!CanAddAttachment(type)) return false;
            for (int i = 0; i < attachments.Length; i++)
            {
                if (attachments[i] < 0)
                {
                    attachments[i] = (int)type;
                    return true;
                }
            }
            return false;
        }

        public float DamageMultiplier()
        {
            float m = 1f;
            for (int i = 0; i < attachments.Length; i++)
                if (attachments[i] >= 0) m *= AttachmentDatabase.Get((AttachmentType)attachments[i]).damageMultiplier;
            return m;
        }

        public float SpreadMultiplier()
        {
            float m = 1f;
            for (int i = 0; i < attachments.Length; i++)
                if (attachments[i] >= 0) m *= AttachmentDatabase.Get((AttachmentType)attachments[i]).spreadMultiplier;
            return m;
        }

        public float RecoilMultiplier()
        {
            float m = 1f;
            for (int i = 0; i < attachments.Length; i++)
                if (attachments[i] >= 0) m *= AttachmentDatabase.Get((AttachmentType)attachments[i]).recoilMultiplier;
            return m;
        }

        public float ReloadTime()
        {
            float m = 1f;
            for (int i = 0; i < attachments.Length; i++)
                if (attachments[i] >= 0) m *= AttachmentDatabase.Get((AttachmentType)attachments[i]).reloadMultiplier;
            return Definition.reloadTime * m;
        }

        public float AdsFov()
        {
            float bonus = 0f;
            for (int i = 0; i < attachments.Length; i++)
                if (attachments[i] >= 0) bonus += AttachmentDatabase.Get((AttachmentType)attachments[i]).zoomBonus;
            return Mathf.Max(14f, Definition.adsFov - bonus);
        }

        public SoundId FireSound()
        {
            return HasAttachment(AttachmentType.Suppressor) ? SoundId.GunSuppressed : Definition.fireSound;
        }

        public void RefillAmmo(int amount)
        {
            reserveAmmo = Mathf.Min(Definition.startingReserve * 2, reserveAmmo + amount);
        }

        public string AttachmentSummary()
        {
            string s = "";
            for (int i = 0; i < attachments.Length; i++)
                if (attachments[i] >= 0)
                {
                    if (s.Length > 0) s += ", ";
                    s += AttachmentDatabase.Get((AttachmentType)attachments[i]).displayName;
                }
            return s.Length > 0 ? s : "Standard";
        }
    }
}
