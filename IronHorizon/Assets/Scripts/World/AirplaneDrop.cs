using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.World
{
    /// <summary>Transport plane flight path providing jump position, camera view and bot drop timing.</summary>
    public class AirplaneDrop : MonoBehaviour
    {
        public event Action OnPlanePassed;

        private Vector3 _start;
        private Vector3 _end;
        private float _speed = GameConstants.PlaneSpeed;
        private bool _flying;
        private bool _passedEvent;
        private Transform _planeModel;
        private float _length;

        public bool IsFlying { get { return _flying; } }
        public Vector3 Position { get { return transform.position; } }
        public float Progress { get { return _length > 0f ? Vector3.Distance(transform.position, _start) / _length : 0f; } }

        public void StartFlight(MapDefinition map, System.Random rng)
        {
            float half = map.HalfSize;
            float sign = rng != null && rng.NextDouble() < 0.5 ? -1f : 1f;
            float offset = (float)(rng != null ? (rng.NextDouble() - 0.5) * half * 0.8 : 0);
            float y = GameConstants.PlaneAltitude;
            if (sign > 0)
            {
                _start = new Vector3(-half - 140f, y, offset - half * 0.45f);
                _end = new Vector3(half + 140f, y, offset + half * 0.45f);
            }
            else
            {
                _start = new Vector3(half + 140f, y, offset + half * 0.45f);
                _end = new Vector3(-half - 140f, y, offset - half * 0.45f);
            }
            _length = Vector3.Distance(_start, _end);
            transform.position = _start;
            transform.rotation = Quaternion.LookRotation((_end - _start).normalized, Vector3.up);
            BuildPlane();
            _flying = true;
            _passedEvent = false;
        }

        private void BuildPlane()
        {
            _planeModel = new GameObject("CargoPlaneModel").transform;
            _planeModel.SetParent(transform, false);
            Material hull = Utilities.GetSolidMaterial(new Color(0.42f, 0.46f, 0.50f));
            Material accent = Utilities.GetSolidMaterial(new Color(0.85f, 0.50f, 0.16f));
            Material glass = Utilities.GetSolidMaterial(new Color(0.16f, 0.24f, 0.32f));

            AddPart("Fuselage", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.8f, 11f, 2.8f), Quaternion.Euler(90f, 0, 0), hull);
            AddPart("Nose", PrimitiveType.Sphere, new Vector3(0, 0, 10.5f), new Vector3(2.7f, 2.7f, 3.5f), Quaternion.identity, hull);
            AddPart("Cockpit", PrimitiveType.Cube, new Vector3(0, 0.9f, 9.5f), new Vector3(2.2f, 0.9f, 2.2f), Quaternion.identity, glass);
            AddPart("Wings", PrimitiveType.Cube, new Vector3(0, -0.3f, 0.5f), new Vector3(22f, 0.4f, 3.6f), Quaternion.identity, hull);
            AddPart("TailFin", PrimitiveType.Cube, new Vector3(0, 2.4f, -10f), new Vector3(0.4f, 4.5f, 3.2f), Quaternion.identity, accent);
            AddPart("TailWings", PrimitiveType.Cube, new Vector3(0, 0.6f, -10f), new Vector3(9f, 0.35f, 2f), Quaternion.identity, hull);
            AddPart("EngineL", PrimitiveType.Cylinder, new Vector3(-5.5f, -0.8f, 2.5f), new Vector3(1.4f, 3.6f, 1.4f), Quaternion.Euler(90f, 0, 0), accent);
            AddPart("EngineR", PrimitiveType.Cylinder, new Vector3(5.5f, -0.8f, 2.5f), new Vector3(1.4f, 3.6f, 1.4f), Quaternion.Euler(90f, 0, 0), accent);
        }

        private void AddPart(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(_planeModel, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
        }

        private void Update()
        {
            if (!_flying) return;
            Vector3 dir = (_end - _start).normalized;
            transform.position += dir * _speed * Time.deltaTime;
            if (_planeModel != null)
                _planeModel.localPosition = Vector3.up * Mathf.Sin(Time.time * 2f) * 0.25f;

            if (!_passedEvent && Progress > 0.92f)
            {
                _passedEvent = true;
                if (OnPlanePassed != null) OnPlanePassed();
            }
            if (Vector3.Distance(transform.position, _end) < 2f) _flying = false;
        }

        public Vector3 GetJumpPoint(float lateralSpread = 0f, float forwardJitter = 0f)
        {
            Vector3 dir = (_end - _start).normalized;
            Vector3 right = Vector3.Cross(dir, Vector3.up).normalized;
            return transform.position + right * lateralSpread + dir * forwardJitter - Vector3.up * 3f;
        }

        public Vector3 GetChaseCameraPosition()
        {
            Vector3 dir = (_end - _start).normalized;
            return transform.position - dir * 22f + Vector3.up * 9f;
        }
    }
}
