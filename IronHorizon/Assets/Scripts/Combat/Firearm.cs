using System;
using System.Collections;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.Combat
{
    /// <summary>Hitscan weapon system with attachment modifiers, recoil, spread, reload and hit detection.</summary>
    public class Firearm : MonoBehaviour
    {
        public event Action OnShotFired;
        public event Action<bool> OnReloadStateChanged;
        public event Action<DamageInfo> OnDealtDamage;

        public Transform fireOrigin;
        public Transform muzzle;
        public string ownerId = "";
        public string ownerName = "";
        public bool isPlayer = false;
        public float aiAccuracyMultiplier = 1.6f;
        public WeaponInstance Current { get; private set; }
        public bool IsReloading { get { return Current != null && Current.isReloading; } }
        public Vector3 AccumulatedRecoil { get; private set; }

        private Coroutine _reloadRoutine;
        private int _shotCounter;

        public void Equip(WeaponInstance weapon)
        {
            if (_reloadRoutine != null)
            {
                StopCoroutine(_reloadRoutine);
                _reloadRoutine = null;
            }
            Current = weapon;
            if (Current != null) Current.isReloading = false;
            AccumulatedRecoil = Vector3.zero;
            if (OnReloadStateChanged != null) OnReloadStateChanged(false);
        }

        public bool CanFire()
        {
            return Current != null && !Current.isReloading && Time.time >= Current.nextFireTime && Current.ammoInMag > 0;
        }

        /// <summary>Fires toward aimPoint. Returns true when the shot was actually discharged.</summary>
        public bool TryFire(Vector3 aimPoint, bool aiming, float damageScale = 1f)
        {
            if (!CanFire()) return false;
            WeaponDefinition def = Current.Definition;
            Current.nextFireTime = Time.time + 1f / def.fireRate;
            Current.ammoInMag--;
            _shotCounter++;

            Vector3 origin = fireOrigin != null ? fireOrigin.position : transform.position + Vector3.up * 1.45f;
            Vector3 baseDir = (aimPoint - origin).normalized;
            if (baseDir.sqrMagnitude < 0.001f) baseDir = transform.forward;

            float spread = (aiming ? def.adsSpreadDegrees : def.spreadDegrees) * Current.SpreadMultiplier();
            if (!isPlayer) spread *= aiAccuracyMultiplier;
            spread *= 1f + Mathf.Clamp01(_shotCounter / 12f) * 0.3f;

            CombatEffects fx = CombatEffects.Instance;
            Vector3 muzzlePos = muzzle != null ? muzzle.position : origin + baseDir * 0.7f;

            bool hitAny = false;
            for (int p = 0; p < def.pellets; p++)
            {
                Vector3 dir = ApplySpread(baseDir, spread);
                Vector3 end = origin + dir * def.range;
                Ray ray = new Ray(origin, dir);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, def.range, GameConstants.ShotMask, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    HealthComponent target = hit.collider.GetComponentInParent<HealthComponent>();
                    if (target != null && target.EntityId != ownerId && target.IsAlive)
                    {
                        bool headshot = hit.collider.name.IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        hit.point.y > target.transform.position.y + 1.42f;
                        float damage = def.damage * Current.DamageMultiplier() * damageScale * (headshot ? 1.65f : 1f);
                        // Distance falloff beyond 60% of effective range
                        float dist = Vector3.Distance(origin, hit.point);
                        if (dist > def.range * 0.6f)
                            damage *= Mathf.Lerp(1f, 0.65f, Mathf.Clamp01((dist - def.range * 0.6f) / (def.range * 0.4f)));

                        DamageInfo info = new DamageInfo(damage, DamageCause.Weapon, ownerId, ownerName,
                                                         headshot, hit.point, dir);
                        target.ApplyDamage(info);
                        if (OnDealtDamage != null) OnDealtDamage(info);
                        hitAny = true;
                        if (fx != null) fx.SpawnImpact(hit.point, hit.normal, true);
                    }
                    else if (fx != null) fx.SpawnImpact(hit.point, hit.normal, false);
                }
                if (fx != null) fx.SpawnTracer(muzzlePos, end, new Color(1f, 0.88f, 0.48f, 0.9f));
            }

            if (fx != null) fx.SpawnMuzzleFlash(muzzlePos, Quaternion.LookRotation(baseDir));

            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null)
            {
                audio.Play(Current.FireSound(), muzzlePos, Current.HasAttachment(AttachmentType.Suppressor) ? 0.35f : 0.85f,
                           isPlayer ? 0f : 0.05f);
                if (hitAny && isPlayer) audio.Play2D(SoundId.HitMarker, 0.5f);
            }

            AccumulatedRecoil += new Vector3(
                -def.recoilHorizontal * Current.RecoilMultiplier() * (UnityEngine.Random.value * 2f - 1f),
                def.recoilVertical * Current.RecoilMultiplier(), 0f);
            AccumulatedRecoil = Vector3.Lerp(AccumulatedRecoil, Vector3.zero, 0.12f);

            if (OnShotFired != null) OnShotFired();
            if (Current.ammoInMag <= 0) StartReload();
            return true;
        }

        public void StartReload()
        {
            if (Current == null || Current.isReloading || Current.ammoInMag >= Current.MagazineCapacity || Current.reserveAmmo <= 0)
                return;
            _reloadRoutine = StartCoroutine(ReloadRoutine());
        }

        private IEnumerator ReloadRoutine()
        {
            Current.isReloading = true;
            if (OnReloadStateChanged != null) OnReloadStateChanged(true);
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play(SoundId.Reload, transform.position, 0.55f);

            yield return new WaitForSeconds(Current.ReloadTime());
            if (Current != null)
            {
                int needed = Current.MagazineCapacity - Current.ammoInMag;
                int take = Mathf.Min(needed, Current.reserveAmmo);
                Current.ammoInMag += take;
                Current.reserveAmmo -= take;
                Current.isReloading = false;
            }
            _reloadRoutine = null;
            if (OnReloadStateChanged != null) OnReloadStateChanged(false);
        }

        public void RefillReserve(AmmoType type, int amount)
        {
            if (Current != null && Current.Definition.ammoType == type)
                Current.RefillAmmo(amount);
        }

        public Vector3 ConsumeRecoil()
        {
            Vector3 r = AccumulatedRecoil;
            AccumulatedRecoil *= 0.25f;
            return r;
        }

        private static Vector3 ApplySpread(Vector3 dir, float spreadDegrees)
        {
            if (spreadDegrees <= 0.001f) return dir;
            float rad = spreadDegrees * Mathf.Deg2Rad;
            Vector3 perp = Vector3.Cross(dir, Vector3.up);
            if (perp.sqrMagnitude < 0.001f) perp = Vector3.Cross(dir, Vector3.right);
            perp.Normalize();
            Vector3 perp2 = Vector3.Cross(dir, perp).normalized;
            float a = UnityEngine.Random.value * Mathf.PI * 2f;
            float r = Mathf.Sqrt(UnityEngine.Random.value) * Mathf.Tan(rad);
            return (dir + perp * (Mathf.Cos(a) * r) + perp2 * (Mathf.Sin(a) * r)).normalized;
        }
    }
}
