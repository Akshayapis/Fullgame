using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// Shrinking safe zone: wait/shrink phases with a glowing blue wall,
    /// white "next zone" preview ring, escalating out-of-zone damage and
    /// HUD/minimap sync data.
    /// </summary>
    public class SafeZone : MonoBehaviour
    {
        public Vector3 Center { get; private set; }
        public float Radius { get; private set; }
        public Vector3 TargetCenter { get; private set; }
        public float TargetRadius { get; private set; }
        public bool Active { get; private set; }
        public bool Shrinking { get; private set; }
        public int Phase { get; private set; }
        /// <summary>Seconds until shrink finishes (when shrinking) or starts (when waiting).</summary>
        public float PhaseTimer { get; private set; }
        public float DamagePerSecond { get; private set; }

        public event Action ShrinkStarted;
        public event Action PhaseWarning;

        private static readonly float[] WaitTimes = { 20f, 18f, 16f, 14f, 12f, 10f };
        private static readonly float[] ShrinkTimes = { 22f, 20f, 18f, 15f, 12f, 10f };
        private static readonly float[] RadiusFrac = { 0.62f, 0.4f, 0.24f, 0.13f, 0.07f, 0.02f };
        private static readonly float[] DamageSteps = { 2f, 4f, 6f, 9f, 12f, 16f };

        private Vector3 shrinkFromCenter;
        private float shrinkFromRadius;
        private float shrinkDuration = 1f;
        private float damageTickAcc;
        private GameObject wallGo, previewGo;
        private Mesh wallMesh;

        public void Init(float initialRadius)
        {
            Center = new Vector3(UnityEngine.Random.Range(-40f, 40f), 0, UnityEngine.Random.Range(-40f, 40f));
            Radius = initialRadius;
            TargetCenter = Center;
            TargetRadius = Radius;
            Phase = 0;
            DamagePerSecond = DamageSteps[0];
            PhaseTimer = WaitTimes[0];
            shrinkFromCenter = Center;
            shrinkFromRadius = Radius;
            BuildWallMesh();
            wallGo = MakeWall(new Color(0.15f, 0.55f, 1f, 0.30f), "ZoneWall");
            previewGo = MakeWall(new Color(1f, 1f, 1f, 0.22f), "ZonePreview");
            UpdateVisuals();
        }

        public void Begin()
        {
            Active = true;
            if (Phase < RadiusFrac.Length && Mathf.Approximately(TargetRadius, Radius)) ChooseNextTarget();
        }

        private void BuildWallMesh()
        {
            const int seg = 48;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * 2f * Mathf.PI / seg;
                float x = Mathf.Cos(a), z = Mathf.Sin(a);
                verts.Add(new Vector3(x, -0.5f, z));
                verts.Add(new Vector3(x, 0.5f, z));
                uvs.Add(new Vector2(i / (float)seg * 24f, 0));
                uvs.Add(new Vector2(i / (float)seg * 24f, 1));
            }
            for (int i = 0; i < seg; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
            }
            wallMesh = new Mesh { name = "ZoneWall" };
            wallMesh.vertices = verts.ToArray();
            wallMesh.uv = uvs.ToArray();
            wallMesh.triangles = tris.ToArray();
            wallMesh.RecalculateNormals();
        }

        private GameObject MakeWall(Color color, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = wallMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Standard"));
            mat.color = color;
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(color.r, color.g, color.b, 1f) * 1.4f);
            }
            mr.material = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private void ChooseNextTarget()
        {
            float frac = Phase < RadiusFrac.Length ? RadiusFrac[Phase] : 0.02f;
            TargetRadius = Mathf.Max(12f, Radius * frac / Mathf.Max(0.02f, RadiusFrac[Mathf.Min(Phase, RadiusFrac.Length - 1)]) * frac);
            // simpler & stable: next radius is an absolute fraction of the *initial* playable size
            TargetRadius = Mathf.Max(12f, 430f * (Phase < RadiusFrac.Length ? RadiusFrac[Phase] : 0.02f));
            TargetRadius = Mathf.Min(TargetRadius, Radius * 0.95f);
            // next centre somewhere inside the current circle
            float maxOff = Mathf.Max(0f, Radius - TargetRadius) * 0.8f;
            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float off = UnityEngine.Random.Range(0f, maxOff);
            TargetCenter = Center + new Vector3(Mathf.Cos(ang) * off, 0, Mathf.Sin(ang) * off);
        }

        public void Tick(float dt, List<Combatant> combatants)
        {
            if (!Active) return;

            if (!Shrinking)
            {
                PhaseTimer -= dt;
                if (PhaseTimer <= 0f && Phase < RadiusFrac.Length)
                {
                    ChooseNextTarget();
                    shrunkFrom();
                    Shrinking = true;
                    shrinkDuration = ShrinkTimes[Math.min(Phase, ShrinkTimes.Length - 1)];
                    PhaseTimer = shrinkDuration;
                    DamagePerSecond = DamageSteps[Math.min(Phase, DamageSteps.Length - 1)];
                    if (ShrinkStarted != null) ShrinkStarted.Invoke();
                }
            }
            else
            {
                PhaseTimer -= dt;
                float t = 1f - Mathf.Clamp01(PhaseTimer / shrinkDuration);
                float ease = t * t * (3f - 2f * t); // smoothstep
                Center = Vector3.Lerp(shrinkFromCenter, TargetCenter, ease);
                Radius = Mathf.Lerp(shrinkFromRadius, TargetRadius, ease);
                if (PhaseTimer <= 0f)
                {
                    Shrinking = false;
                    Phase++;
                    PhaseTimer = Phase < WaitTimes.Length ? WaitTimes[Phase] : 9999f;
                    if (PhaseWarning != null && Phase < WaitTimes.Length) PhaseWarning.Invoke();
                }
            }

            // out-of-zone damage ticks
            damageTickAcc += dt;
            if (damageTickAcc >= 1f && combatants != null)
            {
                damageTickAcc = 0f;
                foreach (var c in combatants)
                {
                    if (c == null || !c.Alive || !c.Landed || c.InVehicle == null && false) continue;
                    if (IsOutside(c.transform.position, 0f))
                    {
                        c.TakeDamage(DamagePerSecond, null, false, c.transform.position, "Safe Zone");
                    }
                }
            }

            UpdateVisuals();
        }

        private void shrunkFrom()
        {
            shrinkFromCenter = Center;
            shrinkFromRadius = Radius;
        }

        private void UpdateVisuals()
        {
            if (wallGo == null) return;
            wallGo.transform.position = new Vector3(Center.x, 30f, Center.z);
            wallGo.transform.localScale = new Vector3(Radius * 2f, 65f, Radius * 2f);
            wallGo.SetActive(Active);
            bool showPreview = Active && !Shrinking && Phase < RadiusFrac.Length;
            previewGo.SetActive(showPreview);
            if (showPreview)
            {
                // preview target chosen lazily for display
                if (Mathf.Approximately(TargetRadius, Radius) && Phase < RadiusFrac.Length)
                {
                    TargetRadius = Mathf.Max(12f, 430f * RadiusFrac[Math.min(Phase, RadiusFrac.Length - 1)]);
                    TargetRadius = Mathf.Min(TargetRadius, Radius * 0.95f);
                }
                previewGo.transform.position = new Vector3(TargetCenter.x, 30f, TargetCenter.z);
                previewGo.transform.localScale = new Vector3(TargetRadius * 2f, 65f, TargetRadius * 2f);
            }
        }

        public bool IsOutside(Vector3 pos, float margin = 0f)
        {
            Vector2 d = new Vector2(pos.x - Center.x, pos.z - Center.z);
            return d.magnitude > Radius + margin;
        }

        public Vector3 PointInsideRadius(float frac, Vector3 fromPos)
        {
            Vector3 toCenter = Center - fromPos;
            toCenter.y = 0f;
            float dist = toCenter.magnitude;
            Vector3 dir = dist > 0.01f ? toCenter / dist : Vector3.forward;
            float r = Radius * Mathf.Clamp01(frac);
            Vector3 p = Center + dir * -r * 0.4f + new Vector3(UnityEngine.Random.Range(-r, r) * 0.4f, 0,
                        UnityEngine.Random.Range(-r, r) * 0.4f);
            p.y = 0f;
            // clamp inside circle
            Vector2 off = new Vector2(p.x - Center.x, p.z - Center.z);
            if (off.magnitude > r && off.sqrMagnitude > 0.01f)
            {
                off = off.normalized * r;
                p.x = Center.x + off.x; p.z = Center.z + off.y;
            }
            p.y = WorldGenerator.GroundHeight(p.x, p.z);
            return p;
        }

        private void OnDestroy()
        {
            if (wallMesh != null) Destroy(wallMesh);
        }
    }
}
