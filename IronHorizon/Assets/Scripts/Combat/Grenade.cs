using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.Combat
{
    /// <summary>Physics frag and smoke grenades with fuse, bounce and radial damage.</summary>
    public class Grenade : MonoBehaviour
    {
        public GrenadeType type = GrenadeType.Frag;
        public string ownerId = "";
        public string ownerName = "";
        public float fuse = 3.2f;
        public float explosionRadius = 11f;
        public float maxDamage = 115f;

        private Rigidbody _rb;
        private bool _armed;
        private float _detonateAt;

        public static Grenade Throw(Vector3 origin, Vector3 direction, float force, GrenadeType type,
                                    string ownerId, string ownerName)
        {
            GameObject go = PrefabFactory.Instantiate("Grenade", origin, Quaternion.identity);
            go.name = "Grenade_" + type;
            go.layer = GameConstants.LayerDefault;
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = Vector3.one * 0.18f;
            visual.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(type == GrenadeType.Frag ?
                new Color(0.22f, 0.28f, 0.20f) : new Color(0.72f, 0.72f, 0.74f));
            Object.Destroy(visual.GetComponent<Collider>());
            go.GetOrAdd<SphereCollider>().radius = 0.09f;

            Rigidbody rb = go.GetOrAdd<Rigidbody>();
            rb.mass = 0.6f;
            rb.drag = 0.2f;
            rb.angularDrag = 0.4f;
            rb.useGravity = true;
            rb.velocity = direction.normalized * force + Vector3.up * 2.5f;
            rb.angularVelocity = new Vector3(7f, 3f, 5f);

            Grenade g = go.GetOrAdd<Grenade>();
            g.type = type;
            g.ownerId = ownerId;
            g.ownerName = ownerName;
            g.fuse = type == GrenadeType.Frag ? 3.2f : 2.4f;
            g._rb = rb;
            g.Arm();
            return g;
        }

        public void Arm()
        {
            _armed = true;
            _detonateAt = Time.time + fuse;
        }

        private void Update()
        {
            if (!_armed) return;
            if (Time.time >= _detonateAt) Detonate();
        }

        private void Detonate()
        {
            _armed = false;
            Vector3 pos = transform.position;

            if (type == GrenadeType.Frag)
            {
                CombatEffects fx = CombatEffects.Ensure();
                if (fx != null) fx.SpawnExplosion(pos, explosionRadius);

                Collider[] hits = Physics.OverlapSphere(pos, explosionRadius, GameConstants.ShotMask);
                for (int i = 0; i < hits.Length; i++)
                {
                    HealthComponent target = hits[i].GetComponentInParent<HealthComponent>();
                    if (target == null || !target.IsAlive || target.EntityId == ownerId) continue;
                    float dist = Vector3.Distance(pos, target.WorldPosition);
                    float falloff = 1f - Mathf.Clamp01(dist / explosionRadius);
                    if (falloff <= 0.02f) continue;
                    // Simple obstacle occlusion check
                    Vector3 dir = (target.WorldPosition + Vector3.up - pos).normalized;
                    RaycastHit obstacle;
                    if (Physics.Raycast(pos, dir, out obstacle, dist - 0.6f, GameConstants.VisionMask) &&
                        obstacle.collider.GetComponentInParent<HealthComponent>() == null)
                        falloff *= 0.35f;

                    target.ApplyDamage(new DamageInfo(maxDamage * falloff, DamageCause.Grenade,
                                                      ownerId, ownerName, false, target.WorldPosition, dir));
                }
            }
            else
            {
                SpawnSmoke(pos);
                AudioManager audio = ServiceLocator.Get<AudioManager>();
                if (audio != null) audio.Play(SoundId.Parachute, pos, 0.7f);
            }
            Destroy(gameObject);
        }

        private void SpawnSmoke(Vector3 pos)
        {
            CombatEffects fx = CombatEffects.Ensure();
            if (fx == null) return;
            for (int i = 0; i < 6; i++)
            {
                Vector3 offset = Random.insideUnitSphere * 2.5f;
                offset.y = Mathf.Abs(offset.y) * 0.5f + 0.5f;
                fx.SpawnTracer(pos, pos + offset, new Color(0.65f, 0.68f, 0.70f, 0.45f));
            }
        }
    }
}
