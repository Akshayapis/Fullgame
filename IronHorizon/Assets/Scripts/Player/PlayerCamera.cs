using UnityEngine;
using IronHorizon.Core;
using IronHorizon.World;

namespace IronHorizon.Player
{
    /// <summary>Over-the-shoulder orbit camera with ADS zoom, collision avoidance and drop/vehicle views.</summary>
    public class PlayerCamera : MonoBehaviour
    {
        public Camera Camera;
        public float Sensitivity = 1f;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = -6f;

        private Vector3 _smoothedPos;
        private float _shake;
        private bool _initialized;

        public static PlayerCamera Ensure(Transform parent)
        {
            GameObject go = new GameObject("PlayerCameraRig");
            go.transform.SetParent(parent, false);
            return go.AddComponent<PlayerCamera>();
        }

        private void Awake()
        {
            Camera = Camera.main;
            if (Camera == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                Camera = camGo.AddComponent<Camera>();
            }
            Camera.clearFlags = CameraClearFlags.Skybox;
            Camera.nearClipPlane = 0.15f;
            Camera.farClipPlane = 900f;
        }

        public void HandleLook(Vector2 delta)
        {
            Yaw = (Yaw + delta.x * Sensitivity * 1.8f) % 360f;
            Pitch = Mathf.Clamp(Pitch - delta.y * Sensitivity * 1.5f, -78f, 55f);
        }

        public void SetYaw(float yaw) { Yaw = yaw % 360f; }
        public void AddShake(float amount) { _shake = Mathf.Min(1.5f, _shake + amount); }

        public Vector3 GetAimDirection()
        {
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            return rot * Vector3.forward;
        }

        public Vector3 GetAimPoint(Vector3 origin, float range)
        {
            return origin + GetAimDirection() * range;
        }

        public void UpdateCamera(Transform player, DropState drop, bool aiming, bool inVehicle,
                                 float adsFov, float hipFov, AirplaneDrop plane, float dt)
        {
            if (plane != null && drop == DropState.InPlane)
            {
                Vector3 camPos = plane.GetChaseCameraPosition();
                Camera.transform.position = Vector3.Lerp(Camera.transform.position, camPos, Mathf.Clamp01(dt * 6f));
                Camera.transform.LookAt(plane.Position + Vector3.up * 1f);
                Camera.fieldOfView = Mathf.Lerp(Camera.fieldOfView, 68f, dt * 4f);
                _initialized = false;
                return;
            }
            if (player == null) return;

            Vector3 pivot = player.position + Vector3.up * (drop == DropState.Grounded ? 1.55f : 1.2f);
            float distance = inVehicle ? 9.5f : (drop == DropState.Parachute ? 7.5f : (drop == DropState.Freefall ? 6.5f : (aiming ? 2.6f : 4.1f)));
            float height = inVehicle ? 3.2f : (drop == DropState.Grounded ? 0.35f : 1.6f);
            float shoulder = aiming ? 0.72f : 0.45f;

            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 back = rot * new Vector3(shoulder, height, -distance);
            Vector3 desired = pivot + back;

            // Prevent camera clipping through terrain/buildings
            RaycastHit hit;
            if (Physics.Linecast(pivot, desired, out hit, GameConstants.ShotMask))
                desired = pivot + (desired - pivot).normalized * Mathf.Max(0.6f, hit.distance - 0.25f);

            if (!_initialized)
            {
                _smoothedPos = desired;
                _initialized = true;
            }
            _smoothedPos = Vector3.Lerp(_smoothedPos, desired, Mathf.Clamp01(dt * 14f));
            Camera.transform.position = _smoothedPos;

            Vector3 lookAt = pivot + rot * Vector3.forward * (aiming ? 25f : 10f);
            if (_shake > 0.01f)
            {
                Camera.transform.position += Random.insideUnitSphere * _shake * 0.18f;
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 3.5f);
            }
            Camera.transform.LookAt(lookAt);
            float targetFov = aiming ? adsFov : (inVehicle ? 75f : hipFov);
            Camera.fieldOfView = Mathf.Lerp(Camera.fieldOfView, targetFov, Mathf.Clamp01(dt * 10f));
        }
    }
}
