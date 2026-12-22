using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>Pooled tracers / impact puffs / muzzle flashes / explosion flashes.</summary>
    public static class Effects
    {
        private class Driver : MonoBehaviour
        {
            public void Update()
            {
                float now = Time.time;
                for (int i = 0; i < HideAt.Count; i++)
                {
                    if (now >= HideAt[i] && Tracers[i] != null)
                    {
                        Tracers[i].gameObject.SetActive(false);
                        HideAt[i] = float.MaxValue;
                    }
                }
                for (int i = 0; i < Puffs.Count; i++)
                {
                    var p = Puffs[i];
                    if (p == null || !p.gameObject.activeSelf) continue;
                    float t = now - PuffStart[i];
                    if (t > 0.35f) { p.gameObject.SetActive(false); continue; }
                    float s = 0.25f + t * 2.2f;
                    p.localScale = new Vector3(s, s, s);
                }
                for (int i = 0; i < Flashes.Count; i++)
                {
                    var f = Flashes[i];
                    if (f != null && f.gameObject.activeSelf && now - FlashStart[i] > 0.05f)
                        f.gameObject.SetActive(false);
                }
            }
        }

        private static List<LineRenderer> Tracers = new List<LineRenderer>();
        private static List<float> HideAt = new List<float>();
        private static List<Transform> Puffs = new List<Transform>();
        private static List<float> PuffStart = new List<float>();
        private static List<Transform> Flashes = new List<Transform>();
        private static List<float> FlashStart = new List<float>();
        private const int TracerCount = 24;
        private static int tracerIdx, puffIdx, flashIdx;
        private static bool initialized;

        private static void Init()
        {
            if (initialized) return;
            initialized = true;
            var go = new GameObject("Effects");
            go.AddComponent<Driver>();
            UnityEngine.Object.DontDestroyOnLoad(go);
            var tracerMat = MatLib.Unlit(new Color(1f, 0.75f, 0.3f));
            for (int i = 0; i < TracerCount; i++)
            {
                var tgo = new GameObject("Tracer");
                tgo.transform.SetParent(go.transform);
                var lr = tgo.AddComponent<LineRenderer>();
                lr.material = tracerMat;
                lr.startWidth = 0.025f; lr.endWidth = 0.01f;
                lr.positionCount = 2;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.gameObject.SetActive(false);
                Tracers.Add(lr); HideAt.Add(float.MaxValue);
            }
            for (int i = 0; i < 20; i++)
            {
                var pgo = new GameObject("ImpactPuff");
                pgo.transform.SetParent(go.transform);
                var mf = pgo.AddComponent<MeshFilter>(); mf.sharedMesh = MeshLib.Sphere;
                var mr = pgo.AddComponent<MeshRenderer>();
                mr.material = MatLib.Transparent(new Color(0.75f, 0.68f, 0.55f), 0.55f);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pgo.SetActive(false);
                Puffs.Add(pgo.transform); PuffStart.Add(-99f);
            }
            for (int i = 0; i < 6; i++)
            {
                var fgo = new GameObject("MuzzleFlash");
                fgo.transform.SetParent(go.transform);
                var mf = fgo.AddComponent<MeshFilter>(); mf.sharedMesh = MeshLib.Cone;
                var mr = fgo.AddComponent<MeshRenderer>();
                mr.material = MatLib.Unlit(new Color(1f, 0.65f, 0.15f));
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fgo.SetActive(false);
                Flashes.Add(fgo.transform); FlashStart.Add(-99f);
            }
        }

        public static void Tracer(Vector3 from, Vector3 to)
        {
            Init();
            tracerIdx = (tracerIdx + 1) % Tracers.Count;
            var lr = Tracers[tracerIdx];
            lr.SetPosition(0, from);
            lr.SetPosition(1, to);
            lr.gameObject.SetActive(true);
            HideAt[tracerIdx] = Time.time + 0.055f;
        }

        public static void Impact(Vector3 pos, Color color)
        {
            Init();
            puffIdx = (puffIdx + 1) % Puffs.Count;
            var p = Puffs[puffIdx];
            p.position = pos;
            p.localScale = Vector3.one * 0.3f;
            var mr = p.GetComponent<MeshRenderer>();
            if (mr != null) mr.material = MatLib.Transparent(color, 0.55f);
            p.gameObject.SetActive(true);
            PuffStart[puffIdx] = Time.time;
        }

        public static void MuzzleFlash(Vector3 pos, Vector3 dir)
        {
            Init();
            flashIdx = (flashIdx + 1) % Flashes.Count;
            var f = Flashes[flashIdx];
            f.position = pos;
            f.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0, UnityEngine.Random.Range(0f, 360f));
            f.localScale = new Vector3(0.35f, 0.5f, 0.35f) * UnityEngine.Random.Range(0.85f, 1.25f);
            f.gameObject.SetActive(true);
            FlashStart[flashIdx] = Time.time;
        }

        public static void Explosion(Vector3 pos)
        {
            Impact(pos, new Color(1f, 0.5f, 0.12f));
            Impact(pos + Vector3.up * 0.5f, new Color(0.35f, 0.32f, 0.3f));
            var c = Camera.main;
            if (c != null)
            {
                float d = Vector3.Distance(c.transform.position, pos);
                if (d < 80f) Shake.AddTrauma(Mathf.Clamp01(1f - d / 80f) * 0.7f);
            }
        }
    }

    /// <summary>Simple trauma-based camera shake (consumed by ThirdPersonCamera).</summary>
    public static class Shake
    {
        public static float Trauma;
        public static void AddTrauma(float amount) { Trauma = Mathf.Clamp01(Trauma + amount); }
        public static Vector3 Offset()
        {
            if (Trauma <= 0.001f) return Vector3.zero;
            Trauma = Mathf.Max(0f, Trauma - Time.deltaTime * 1.6f);
            float s = Trauma * Trauma;
            return new Vector3(
                (Mathf.PerlinNoise(Time.time * 31f, 0f) - 0.5f) * 0.35f * s,
                (Mathf.PerlinNoise(0f, Time.time * 37f) - 0.5f) * 0.35f * s,
                0f);
        }
    }

    /// <summary>Live frag grenade with fuse + AoE damage.</summary>
    public class GrenadeProjectile : MonoBehaviour
    {
        public Combatant Thrower;
        private float fuse = 2.5f;
        private Rigidbody rb;

        public static GrenadeProjectile Spawn(Vector3 pos, Vector3 velocity, Combatant thrower)
        {
            var go = new GameObject("Grenade");
            go.transform.position = pos;
            var mf = go.AddComponent<MeshFilter>(); mf.sharedMesh = MeshLib.Sphere;
            var mr = go.AddComponent<MeshRenderer>();
            mr.material = MatLib.Solid(new Color(0.2f, 0.3f, 0.16f), 0.3f, 0.3f);
            go.transform.localScale = Vector3.one * 0.22f;
            var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.5f;
            var g = go.AddComponent<GrenadeProjectile>();
            g.Thrower = thrower;
            g.rb = go.AddComponent<Rigidbody>();
            g.rb.mass = 0.4f;
            g.rb.linearVelocity = velocity;
            g.rb.angularVelocity = new Vector3(6f, 3f, 0f);
            return g;
        }

        private void Update()
        {
            fuse -= Time.deltaTime;
            if (fuse <= 0f) Explode();
        }

        private void Explode()
        {
            Vector3 pos = transform.position;
            Effects.Explosion(pos);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayAt(Sfx.Explosion, pos, 1f, 1f, 320f);
            const float radius = 13f;
            if (MatchManager.ActiveCombatants != null)
            {
                foreach (var c in MatchManager.ActiveCombatants)
                {
                    if (c == null || !c.Alive) continue;
                    float d = Vector3.Distance(c.transform.position + Vector3.up, pos);
                    if (d > radius) continue;
                    float dmg = Mathf.Lerp(95f, 12f, d / radius);
                    if (c.Weapons != null) { /* self damage allowed */ }
                    c.TakeDamage(dmg, Thrower, false, pos, "Frag Grenade");
                    if (c.Alive)
                    {
                        var away = (c.transform.position - pos).normalized;
                        c.ExternalVelocity += away * 6f + Vector3.up * 3f;
                    }
                }
            }
            var vehicles = FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
            foreach (var v in vehicles)
            {
                float d = Vector3.Distance(v.transform.position, pos);
                if (d < radius + 2f) v.TakeDamage(Mathf.Lerp(160f, 30f, d / (radius + 2f)), Thrower);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Firing logic for both the human (camera-aimed) and bots (target-aimed).
    /// Handles auto/semi actions, shotgun pellets, recoil, ADS spread, reload
    /// timelines, weapon switching, melee swings and grenade throws.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        public Combatant Self;
        public Camera ViewCamera;           // null for bots
        public string SkinId = "std";

        private float nextFireTime;
        private float reloadEndTime = -1f;
        private float switchEndTime;
        private float meleeStartTime = -99f;
        private Vector2 recoilKick;

        public event Action Fired;                                   // for AI hearing / HUD
        public event Action WeaponChanged;                           // HUD refresh
        public event Action<bool, bool> HitConfirmed;                // (headshot, killed) - player only
        public event Action DryFired;

        public WeaponInstance Current => Self != null && Self.Inv != null ? Self.Inv.Current : null;
        public bool IsReloading => reloadEndTime > 0f;
        public float ReloadProgress01
        {
            get
            {
                if (!IsReloading) return 0f;
                var w = Current;
                float dur = w != null ? w.Def.reloadTime / w.ReloadMultiplier : 1f;
                return 1f - Mathf.Clamp01((reloadEndTime - Time.time) / Mathf.Max(0.01f, dur));
            }
        }
        public float MeleeSwing01
        {
            get
            {
                float t = (Time.time - meleeStartTime) / 0.38f;
                return t >= 0f && t < 1f ? t : -1f;
            }
        }
        public Vector2 ConsumeRecoil()
        {
            var v = recoilKick;
            recoilKick = Vector2.zero;
            return v;
        }
        public bool Busy => Time.time < switchEndTime || IsReloading;

        private void Awake()
        {
            if (Self == null) Self = GetComponent<Combatant>();
        }

        public void RefreshModelWeapon()
        {
            if (Self == null || Self.Model == null) return;
            var w = Current;
            if (w == null) return;
            var view = WeaponModels.Build(w.Def, Configs.WeaponSkin(SkinId));
            Self.Model.SetWeaponView(view);
            if (WeaponChanged != null) WeaponChanged.Invoke();
        }

        public void SwitchTo(int index)
        {
            if (Self == null || Self.Inv == null) return;
            int count = Self.Inv.Weapons.Count;
            if (count == 0) { Self.Inv.CurrentIndex = -1; RefreshModelWeapon(); return; }
            int target = index < 0 ? -1 : Mathf.Clamp(index, 0, count - 1);
            if (target == Self.Inv.CurrentIndex && count > 0) return;
            CancelReload();
            Self.Inv.CurrentIndex = target;
            var w = Current;
            switchEndTime = Time.time + (w != null && w.Def.IsMelee ? 0.12f : 0.28f);
            RefreshModelWeapon();
        }

        public void CycleWeapon()
        {
            if (Self == null || Self.Inv == null) return;
            int slots = Self.Inv.Weapons.Count + 1; // + melee
            int next = Self.Inv.CurrentIndex + 1;   // melee is -1 -> treat as last
            if (Self.Inv.CurrentIndex < 0) next = 0;
            else if (next >= Self.Inv.Weapons.Count) next = -1;
            _ = slots;
            SwitchTo(next);
        }

        public void CancelReload()
        {
            reloadEndTime = -1f;
        }

        public void StartReload()
        {
            var w = Current;
            if (w == null || w.Def.IsMelee || IsReloading || Time.time < switchEndTime) return;
            if (w.AmmoInMag >= w.EffectiveMagSize || w.Reserve <= 0) return;
            float dur = w.Def.reloadTime / w.ReloadMultiplier;
            reloadEndTime = Time.time + dur;
            PlaySoundLocal(Sfx.ReloadClick, 0.55f);
            if (WeaponChanged != null) WeaponChanged.Invoke();
        }

        private void CompleteReload()
        {
            var w = Current;
            reloadEndTime = -1f;
            if (w == null || w.Def.IsMelee) return;
            int need = w.EffectiveMagSize - w.AmmoInMag;
            int take = Mathf.Min(need, w.Reserve);
            w.AmmoInMag += take;
            w.Reserve -= take;
            if (WeaponChanged != null) WeaponChanged.Invoke();
        }

        private void Update()
        {
            if (IsReloading && Time.time >= reloadEndTime) CompleteReload();
        }

        // ------------------------------------------------------------------ firing
        /// <summary>Player call (per frame). triggerPressed = edge this frame.</summary>
        public bool PlayerTrigger(bool held, bool pressed, bool aiming, float moveSpeedNorm)
        {
            var w = Current;
            if (w == null || Self == null || !Self.Alive) return false;
            if (w.Def.IsMelee) return pressed && TryMelee();
            bool want = w.Def.auto ? held : pressed;
            if (!want) return false;
            return TryFirePlayer(aiming, moveSpeedNorm);
        }

        private bool TryFirePlayer(bool aiming, float moveSpeedNorm)
        {
            var w = Current;
            if (Time.time < nextFireTime || IsReloading || Time.time < switchEndTime) return false;
            if (w.AmmoInMag <= 0)
            {
                nextFireTime = Time.time + 0.3f;
                PlaySoundLocal(Sfx.DryFire, 0.5f);
                if (DryFired != null) DryFired.Invoke();
                StartReload();
                return false;
            }
            w.AmmoInMag--;
            nextFireTime = Time.time + w.Def.FireInterval;
            float spreadBase = aiming ? w.Def.spreadADS : w.Def.spreadHip;
            float spread = spreadBase * w.SpreadMultiplier * (1f + moveSpeedNorm * 0.9f) * (aiming ? 1f : 1f + w.Def.recoil * 0.12f);
            // camera recoil kick (degrees-ish)
            recoilKick += new Vector2(UnityEngine.Random.Range(-0.25f, 0.25f), 1f) * w.Def.recoil * (aiming ? 0.55f : 1f) * 0.35f / Mathf.Max(1f, w.Def.zoom);
            var cam = ViewCamera;
            Vector3 origin = cam != null ? cam.transform.position : transform.position + Vector3.up * 1.4f;
            Vector3 camDir = cam != null ? cam.transform.forward : transform.forward;
            Vector3 camRight = cam != null ? cam.transform.right : Vector3.right;
            Vector3 camUp = cam != null ? cam.transform.up : Vector3.up;
            Vector3 muzzle = GetMuzzleWorld();
            bool anyHit = false, anyHead = false, anyKill = false;
            for (int p = 0; p < w.Def.pellets; p++)
            {
                Vector3 dir = (camDir + camRight * UnityEngine.Random.Range(-spread, spread) + camUp * UnityEngine.Random.Range(-spread, spread)).normalized;
                var res = Ballistics.FireRay(origin, dir, w.Def, Self);
                Effects.Tracer(muzzle, res.Point);
                ApplyHitResult(res, muzzle, out bool hs, out bool killed);
                anyHit |= res.Victim != null;
                anyHead |= hs;
                anyKill |= killed;
            }
            Effects.MuzzleFlash(muzzle, camDir);
            PlayGunSound(muzzle);
            if (w.AmmoInMag == 0 && w.Reserve > 0) StartReload();
            if (Fired != null) Fired.Invoke();
            if (WeaponChanged != null) WeaponChanged.Invoke();
            if (anyHit && HitConfirmed != null) HitConfirmed.Invoke(anyHead, anyKill);
            return true;
        }

        /// <summary>Bot call: fires toward a target with skill-based error. Returns true if it fired.</summary>
        public bool BotFireAt(Vector3 targetPos, float errorRad, float burstIntervalScale = 1f)
        {
            var w = Current;
            if (w == null || Self == null || !Self.Alive) return false;
            if (w.Def.IsMelee) return TryMelee();
            if (Time.time < nextFireTime || IsReloading || Time.time < switchEndTime) return false;
            if (w.AmmoInMag <= 0)
            {
                nextFireTime = Time.time + 0.35f;
                StartReload();
                return false;
            }
            w.AmmoInMag--;
            nextFireTime = Time.time + w.Def.FireInterval * burstIntervalScale;
            Vector3 muzzle = GetMuzzleWorld();
            Vector3 baseDir = (targetPos - muzzle).normalized;
            bool anyHit = false;
            for (int p = 0; p < w.Def.pellets; p++)
            {
                Vector3 dir = Perturb(baseDir, errorRad + w.Def.spreadADS * 0.7f);
                var res = Ballistics.FireRay(muzzle, dir, w.Def, Self);
                Effects.Tracer(muzzle, res.Point);
                ApplyHitResult(res, muzzle, out _, out _);
                anyHit |= res.Victim != null;
            }
            Effects.MuzzleFlash(muzzle, baseDir);
            PlayGunSound(muzzle);
            if (w.AmmoInMag == 0) StartReload();
            if (Fired != null) Fired.Invoke();
            if (WeaponChanged != null) WeaponChanged.Invoke();
            return true;
        }

        public static Vector3 Perturb(Vector3 dir, float rad)
        {
            var right = Vector3.Cross(dir, Vector3.up);
            if (right.sqrMagnitude < 0.001f) right = Vector3.Cross(dir, Vector3.right);
            right.Normalize();
            var up = Vector3.Cross(right, dir).normalized;
            return (dir + right * UnityEngine.Random.Range(-rad, rad) + up * UnityEngine.Random.Range(-rad, rad)).normalized;
        }

        private void ApplyHitResult(Ballistics.FireResult res, Vector3 muzzle, out bool headshot, out bool killed)
        {
            headshot = false; killed = false;
            if (res.Victim != null)
            {
                headshot = res.Headshot;
                float dealt = res.Victim.TakeDamage(res.Damage, Self, res.Headshot, res.Point, Current.Def.name);
                killed = !res.Victim.Alive && dealt > 0f;
                Effects.Impact(res.Point, new Color(0.85f, 0.2f, 0.15f));
            }
            else if (res.Vehicle != null)
            {
                res.Vehicle.TakeDamage(res.Damage * 1.4f, Self);
                Effects.Impact(res.Point, new Color(0.9f, 0.75f, 0.3f));
            }
            else if (res.HitSomething)
            {
                Effects.Impact(res.Point, new Color(0.78f, 0.7f, 0.55f));
            }
        }

        public bool TryMelee()
        {
            var w = Current;
            if (w == null || !w.Def.IsMelee) return false;
            if (Time.time < nextFireTime || IsReloading) return false;
            nextFireTime = Time.time + w.Def.FireInterval;
            meleeStartTime = Time.time;
            Vector3 origin = transform.position + Vector3.up * 1.3f;
            Vector3 fwd = transform.forward;
            if (ViewCamera != null && Self.IsPlayer) fwd = ViewCamera.transform.forward;
            var res = Ballistics.FireRay(origin, fwd, w.Def, Self);
            PlaySoundLocal(Sfx.JumpWhoosh, 0.4f);
            if (res.Victim != null && Vector3.Distance(res.Victim.transform.position, transform.position) < 3.2f)
            {
                res.Victim.TakeDamage(res.Damage, Self, false, res.Point, w.Def.name);
                if (HitConfirmed != null) HitConfirmed.Invoke(false, !res.Victim.Alive);
                if (!Self.IsPlayer && AudioManager.Instance != null)
                    AudioManager.Instance.PlayAt(Sfx.LandThud, res.Point, 0.7f);
            }
            if (Fired != null) Fired.Invoke();
            return true;
        }

        public bool ThrowGrenade(Vector3 dir, float power = 17f)
        {
            if (Self == null || Self.Inv == null || !Self.Alive) return false;
            if (Self.Inv.Grenades <= 0) return false;
            if (Time.time < nextFireTime) return false;
            Self.Inv.Grenades--;
            nextFireTime = Time.time + 0.55f;
            Vector3 from = transform.position + Vector3.up * 1.45f + transform.forward * 0.5f;
            Vector3 vel = dir.normalized * power + Vector3.up * 5.5f;
            GrenadeProjectile.Spawn(from, vel, Self);
            PlaySoundLocal(Sfx.GrenadeThrow, 0.5f);
            if (WeaponChanged != null) WeaponChanged.Invoke();
            return true;
            _ = from;
        }

        // ------------------------------------------------------------------ helpers
        public Vector3 GetMuzzleWorld()
        {
            if (Self != null && Self.Model != null && Self.Model.CurrentWeaponView != null && Self.Model.CurrentWeaponView.Muzzle != null)
                return Self.Model.CurrentWeaponView.Muzzle.position;
            return transform.position + Vector3.up * 1.4f + transform.forward * 0.7f;
        }

        private AudioClip GunClipFor(WeaponDef def)
        {
            switch (def.Kind)
            {
                case WeaponKind.Shotgun: return Sfx.ShotgunBoom;
                case WeaponKind.Sniper: return Sfx.SniperBoom;
                case WeaponKind.SMG: return Sfx.SmgShot;
                default: return Sfx.Gunshot;
            }
        }

        private void PlayGunSound(Vector3 muzzle)
        {
            if (AudioManager.Instance == null) return;
            var clip = GunClipFor(Current.Def);
            float pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            if (Self.IsPlayer) AudioManager.Instance.Play(clip, 0.9f, pitch);
            else AudioManager.Instance.PlayAt(clip, muzzle, 0.95f, pitch, 300f);
        }

        private void PlaySoundLocal(AudioClip clip, float vol)
        {
            if (AudioManager.Instance == null || clip == null) return;
            if (Self != null && Self.IsPlayer) AudioManager.Instance.Play(clip, vol);
            else AudioManager.Instance.PlayAt(clip, transform.position, vol, 1f, 120f);
        }
    }
}
