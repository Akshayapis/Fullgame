using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// Over-shoulder third-person camera: touch-drag / mouse orbit, shoulder
    /// offset, ADS zoom (FOV scales with weapon zoom incl. scopes), wall
    /// collision pull-in, recoil kick recovery and trauma shake.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform Target;
        public float Yaw;
        public float Pitch = 8f;
        public Vector2 LookDelta;      // filled by PlayerController each frame
        public float Sensitivity = 1f;
        public bool Aiming;
        public float AdsZoom = 1f;
        public float Distance = 4.4f;

        private float smoothedDist = 4.4f;
        private Vector2 recoil;
        private bool snapNext = true;

        public float BaseFov = 62f;

        public void Snap()
        {
            snapNext = true;
        }

        public void AddRecoil(Vector2 kick)
        {
            recoil += kick;
            recoil = new Vector2(Mathf.Clamp(recoil.x, -6f, 6f), Mathf.Clamp(recoil.y, -2f, 10f));
        }

        public Vector3 ForwardFlat
        {
            get
            {
                float y = Yaw * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(y), 0, Mathf.Cos(y));
            }
        }

        private void LateUpdate()
        {
            if (Target == null) return;

            // consume look input
            float sens = Sensitivity * (Aiming ? 0.55f : 1f) * (AdsZoom > 2f && Aiming ? 0.6f : 1f);
            Yaw += LookDelta.x * 0.16f * sens;
            Pitch -= LookDelta.y * 0.16f * sens;
            Pitch = Mathf.Clamp(Pitch, -38f, 62f);
            LookDelta = Vector2.zero;

            // recoil recovery
            recoil.y = Mathf.Lerp(recoil.y, 0f, Time.deltaTime * 7f);
            recoil.x = Mathf.Lerp(recoil.x, 0f, Time.deltaTime * 7f);

            float targetDist = Aiming ? (AdsZoom >= 3f ? 1.35f : 2.1f) : Distance;
            smoothedDist = Mathf.Lerp(smoothedDist, targetDist, Time.deltaTime * 10f);

            float yawRad = (Yaw + recoil.x) * Mathf.Deg2Rad;
            float pitchRad = (Pitch + recoil.y) * Mathf.Deg2Rad;
            var rot = Quaternion.Euler(-pitchRad * Mathf.Rad2Deg * 0f + (-(Pitch + recoil.y)), Yaw + recoil.x, 0);
            // simpler: build from yaw/pitch directly
            Vector3 forward = new Vector3(
                Mathf.Sin(yawRad) * Mathf.Cos(pitchRad),
                Mathf.Sin(pitchRad),
                Mathf.Cos(yawRad) * Mathf.Cos(pitchRad)).normalized;
            _ = rot;

            Vector3 anchor = Target.position + Vector3.up * 1.55f;
            float shoulder = Aiming ? 0.62f : 0.35f;
            Vector3 right = Vector3.Cross(forward, Vector3.up).normalized;
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            Vector3 desired = anchor - forward * smoothedDist + right * shoulder + Vector3.up * 0.25f;

            // wall collision pull-in
            Vector3 toCam = desired - anchor;
            float dist = toCam.magnitude;
            if (Physics.Raycast(anchor, toCam.normalized, out var hit, dist, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                float d = Mathf.Max(0.4f, hit.distance - 0.25f);
                desired = anchor + toCam.normalized * d;
            }

            var shakeOff = Shake.Offset();
            if (snapNext)
            {
                transform.position = desired;
                snapNext = false;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(Time.deltaTime * 22f));
            }
            transform.position += shakeOff * 0.35f;
            transform.rotation = Quaternion.LookRotation(forward + shakeOff * 0.4f, Vector3.up);

            // FOV zoom for ADS / scopes
            float targetFov = Aiming ? Mathf.Clamp(BaseFov / Mathf.Max(1f, AdsZoom), 11f, BaseFov) : BaseFov;
            CurrentFov = Mathf.Lerp(CurrentFov, targetFov, Time.deltaTime * 11f);
            if (Camera.main != null && Camera.main != GetComponent<Camera>())
            {
                // camera component is on this object normally; keep main in sync if different
            }
        }

        private float cameraFov = 62f;
        private new Camera camera;
        private void Awake()
        {
            camera = GetComponent<Camera>();
            if (camera != null) cameraFov = camera.fieldOfView;
        }

        public float CurrentFov
        {
            get { return camera != null ? camera.fieldOfView : cameraFov; }
            set { cameraFov = value; if (camera != null) camera.fieldOfView = value; }
        }
    }
}
