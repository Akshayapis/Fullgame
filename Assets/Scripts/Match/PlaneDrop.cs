using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// Cargo plane that carries all 50 fighters across the island.
    /// Procedural model with spinning propellers + engine audio.
    /// </summary>
    public class PlaneDrop : MonoBehaviour
    {
        public Vector3 Velocity { get; private set; }
        public float Progress01 { get; private set; }
        public Vector3 StartPos { get; private set; }
        public Vector3 EndPos { get; private set; }
        public Transform SeatAnchor { get; private set; }

        private Transform propL, propR;
        private AudioSource engineAudio;
        private float speed = 58f;

        public static PlaneDrop Spawn(Vector3 start, Vector3 end)
        {
            var go = new GameObject("CargoPlane");
            go.transform.position = start;
            go.transform.LookAt(end);
            var plane = go.AddComponent<PlaneDrop>();
            plane.StartPos = start;
            plane.EndPos = end;
            plane.Velocity = (end - start).normalized * plane.speed;
            plane.BuildModel();
            return plane;
        }

        private void BuildModel()
        {
            var matBody = MatLib.Solid(new Color(0.32f, 0.38f, 0.34f), 0.45f, 0.35f);
            var matDark = MatLib.Solid(new Color(0.1f, 0.11f, 0.12f), 0.4f, 0.4f);
            var matAccent = MatLib.Solid(new Color(0.9f, 0.45f, 0.08f), 0.3f, 0.4f);
            var matGlass = MatLib.Solid(new Color(0.12f, 0.25f, 0.38f), 0.7f, 0.15f);

            // fuselage (cylinder axis along Z after rotation)
            var fus = Dyn.Mesh(gameObject, matBody, MeshLib.Cylinder, Vector3.zero, new Vector3(5.2f, 30f, 5.2f), "Fuselage");
            fus.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            // nose + tail cones
            var nose = Dyn.Mesh(gameObject, matBody, MeshLib.Sphere, new Vector3(0, 0, 15f), new Vector3(5.2f, 5.2f, 6f), "Nose");
            _ = nose;
            Dyn.Box(gameObject, matGlass, new Vector3(0, 1.3f, 12.5f), new Vector3(3.6f, 1.1f, 2.2f), "Cockpit");
            // tail taper
            var tail = Dyn.Mesh(gameObject, matBody, MeshLib.Cone, new Vector3(0, 0.8f, -17f), new Vector3(4.4f, 7f, 4.4f), "TailCone");
            tail.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
            // main wing + tail fins
            Dyn.Box(gameObject, matBody, new Vector3(0, -0.6f, 1f), new Vector3(27f, 0.45f, 4.6f), "MainWing");
            Dyn.Box(gameObject, matAccent, new Vector3(0, 2.6f, -18f), new Vector3(0.5f, 5f, 3.4f), "TailFin");
            Dyn.Box(gameObject, matBody, new Vector3(0, 0.6f, -18.5f), new Vector3(9f, 0.4f, 2.6f), "TailWing");
            // engines + propellers
            foreach (float sx in new float[] { -1f, 1f })
            {
                var eng = Dyn.Mesh(gameObject, matDark, MeshLib.Cylinder, new Vector3(sx * 7.5f, -1.2f, 2.6f), new Vector3(1.7f, 6f, 1.7f), "Engine");
                eng.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var prop = new GameObject("Propeller");
                prop.transform.SetParent(gameObject);
                prop.transform.localPosition = new Vector3(sx * 7.5f, -1.2f, 5.9f);
                Dyn.Box(prop, matDark, Vector3.zero, new Vector3(0.35f, 7.4f, 0.12f), "BladeA");
                Dyn.Box(prop, matDark, Vector3.zero, new Vector3(7.4f, 0.35f, 0.12f), "BladeB");
                Dyn.Box(prop, matAccent, Vector3.zero, new Vector3(0.9f, 0.9f, 0.5f), "Hub");
                if (sx < 0) propL = prop.transform; else propR = prop.transform;
            }
            // passenger windows strip
            for (int i = 0; i < 7; i++)
            {
                foreach (float sx in new float[] { -1f, 1f })
                    Dyn.Box(gameObject, matGlass, new Vector3(sx * 2.55f, 0.9f, -8f + i * 2.6f), new Vector3(0.15f, 0.7f, 1.1f), "Window");
            }
            // open jump door (dark recess + frame) on the right side aft
            Dyn.Box(gameObject, matDark, new Vector3(2.55f, -0.3f, -10.5f), new Vector3(0.3f, 3f, 3.4f), "JumpDoor");
            Dyn.Box(gameObject, matAccent, new Vector3(2.62f, 1.35f, -10.5f), new Vector3(0.34f, 0.35f, 3.6f), "DoorFrameTop");

            SeatAnchor = new GameObject("SeatAnchor");
            SeatAnchor.transform.SetParent(gameObject);
            SeatAnchor.transform.localPosition = new Vector3(1.2f, -0.6f, -10.5f);

            // remove colliders everywhere on the plane (Dyn adds none; ensure clean)
            foreach (var col in GetComponentsInChildren<Collider>(true)) Destroy(col);
        }

        private void Update()
        {
            transform.position += Velocity * Time.deltaTime;
            float len = Vector3.Distance(StartPos, EndPos);
            float travelled = Vector3.Distance(StartPos, transform.position);
            Progress01 = len > 0.01f ? Mathf.Clamp01(travelled / len) : 1f;
            float spin = Time.deltaTime * 42f;
            if (propL != null) propL.Rotate(0, 0, spin);
            if (propR != null) propR.Rotate(0, 0, -spin);
            // gentle banking/bob for life
            float bob = Mathf.Sin(Time.time * 1.3f) * 0.4f;
            transform.rotation = Quaternion.LookRotation((EndPos - StartPos).normalized, Vector3.up)
                                 * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 0.7f) * 2f);
            transform.position += Vector3.up * bob * Time.deltaTime;
        }

        public void StartEngineAudio()
        {
            if (engineAudio == null && AudioManager.Instance != null)
            {
                engineAudio = AudioManager.Instance.CreateLoopSource("PlaneEngine", Sfx.PlaneLoop, true, 0.85f);
                engineAudio.transform.SetParent(transform);
                engineAudio.transform.localPosition = Vector3.zero;
                engineAudio.maxDistance = 900f;
            }
            if (engineAudio != null && !engineAudio.isPlaying) engineAudio.Play();
        }

        public void StopEngineAudio()
        {
            if (engineAudio != null) engineAudio.Stop();
        }

        private void OnDestroy()
        {
            StopEngineAudio();
        }
    }
}
