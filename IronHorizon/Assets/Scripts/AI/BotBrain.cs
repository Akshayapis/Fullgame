using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Combat;
using IronHorizon.World;

namespace IronHorizon.AI
{
    /// <summary>Decision helpers for bot target selection, cover, loot priority and zone rotation.</summary>
    public static class BotBrain
    {
        public static Vector3 SamplePointInCircle(Vector2 center, float radius)
        {
            float a = Random.value * Mathf.PI * 2f;
            float r = Mathf.Sqrt(Random.value) * Mathf.Max(2f, radius);
            return new Vector3(center.x + Mathf.Cos(a) * r, 0f, center.y + Mathf.Sin(a) * r);
        }

        public static bool HasLineOfSight(Vector3 from, Vector3 to, int mask = 0)
        {
            Vector3 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.5f) return true;
            RaycastHit hit;
            if (!Physics.Raycast(from, dir.normalized, out hit, dist, mask > 0 ? mask : GameConstants.VisionMask))
                return true;
            return hit.collider.GetComponentInParent<HealthComponent>() != null;
        }

        public static Vector3 FindCover(Vector3 botPos, Vector3 threatPos, List<Vector3> coverPoints, int maxSamples = 40)
        {
            if (coverPoints == null || coverPoints.Count == 0) return Vector3.zero;
            Vector3 best = Vector3.zero;
            float bestScore = float.MaxValue;
            int start = Random.Range(0, coverPoints.Count);
            for (int k = 0; k < Mathf.Min(maxSamples, coverPoints.Count); k++)
            {
                Vector3 c = coverPoints[(start + k) % coverPoints.Count];
                float distBot = Vector3.Distance(botPos, c);
                if (distBot > 45f || distBot < 3f) continue;
                Vector3 eye = c + Vector3.up * 1.4f;
                Vector3 threatEye = threatPos + Vector3.up * 1.4f;
                if (HasLineOfSight(eye, threatEye)) continue;
                float score = distBot + Vector3.Distance(c, threatPos) * 0.12f;
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        public static bool IsWeaponUpgrade(WeaponInstance current, WeaponInstance candidate)
        {
            if (current == null) return true;
            if (candidate == null) return false;
            WeaponDefinition a = current.Definition;
            WeaponDefinition b = candidate.Definition;
            float scoreA = a.damage * a.fireRate * (a.magazineSize / (float)(a.magazineSize + 20f));
            float scoreB = b.damage * b.fireRate * (b.magazineSize / (float)(b.magazineSize + 20f));
            return scoreB > scoreA * 1.12f;
        }

        public static Vector3 LeadTarget(Vector3 shooter, Vector3 targetPos, Vector3 targetVelocity, float bulletSpeed)
        {
            float dist = Vector3.Distance(shooter, targetPos);
            float t = Mathf.Clamp(dist / Mathf.Max(40f, bulletSpeed), 0f, 0.45f);
            return targetPos + targetVelocity * t;
        }
    }
}
