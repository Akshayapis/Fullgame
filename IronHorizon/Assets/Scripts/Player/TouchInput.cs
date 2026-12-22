using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IronHorizon.Core;

namespace IronHorizon.Player
{
    /// <summary>Android multi-touch joystick, look pad and action buttons with desktop keyboard/mouse fallback.</summary>
    public class TouchInput : MonoBehaviour
    {
        public static readonly HashSet<int> ReservedTouchIds = new HashSet<int>();

        public Vector2 MoveInput { get; private set; }
        public bool IsFiring { get; private set; }
        public bool IsAiming { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool CrouchPressed { get; private set; }
        public bool PronePressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool UsePressed { get; private set; }
        public bool GrenadePressed { get; private set; }
        public bool VehiclePressed { get; private set; }
        public bool SwapPressed { get; private set; }
        public int WeaponSlotRequest { get; private set; } = -1;
        public bool InventoryPressed { get; private set; }

        private Vector2 _lookDelta;
        private int _joyTouchId = -100;
        private Vector2 _joyOrigin;
        private float _joyRadius = 95f;
        private GameObject _knob;
        private Vector2 _lastMouse;

        public bool UiBlocking { get; set; }

        public static TouchInput Ensure(Transform parent)
        {
            GameObject go = new GameObject("TouchControls");
            go.transform.SetParent(parent, false);
            return go.AddComponent<TouchInput>();
        }

        private void Awake()
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            BuildUI();
        }

        private void BuildUI()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Transform root = transform;

            // Left joystick base
            Image baseImg = MakeImage("JoystickBase", root, new Vector2(195, 210), new Vector2(230, 230),
                                      new Color(0.08f, 0.11f, 0.16f, 0.45f));
            baseImg.raycastTarget = false;
            _knob = MakeImage("JoystickKnob", root, new Vector2(195, 210), new Vector2(95, 95),
                              new Color(0.95f, 0.65f, 0.25f, 0.72f)).gameObject;
            _knob.GetComponent<Image>().raycastTarget = false;

            // Action buttons (right thumb cluster)
            MakeButton("FIRE", root, new Vector2(1720, 235), new Vector2(175, 175),
                       new Color(0.86f, 0.24f, 0.16f, 0.82f), () => IsFiring = true, () => IsFiring = false);
            MakeButton("AIM", root, new Vector2(1550, 380), new Vector2(110, 110),
                       new Color(0.20f, 0.36f, 0.56f, 0.78f), () => IsAiming = true, () => IsAiming = false);
            MakeButton("JUMP", root, new Vector2(1780, 460), new Vector2(100, 100),
                       new Color(0.22f, 0.28f, 0.34f, 0.78f), () => JumpPressed = true, null);
            MakeButton("CROUCH", root, new Vector2(1620, 530), new Vector2(92, 92),
                       new Color(0.22f, 0.28f, 0.34f, 0.78f), () => CrouchPressed = true, null);
            MakeButton("RELOAD", root, new Vector2(1440, 175), new Vector2(92, 92),
                       new Color(0.28f, 0.34f, 0.40f, 0.78f), () => ReloadPressed = true, null);
            MakeButton("USE", root, new Vector2(1360, 360), new Vector2(100, 100),
                       new Color(0.18f, 0.54f, 0.34f, 0.85f), () => UsePressed = true, null);
            MakeButton("NADE", root, new Vector2(1280, 500), new Vector2(88, 88),
                       new Color(0.62f, 0.34f, 0.12f, 0.82f), () => GrenadePressed = true, null);
            MakeButton("DRIVE", root, new Vector2(1240, 190), new Vector2(90, 90),
                       new Color(0.30f, 0.44f, 0.62f, 0.80f), () => VehiclePressed = true, null);
            MakeButton("SPRINT", root, new Vector2(340, 370), new Vector2(92, 92),
                       new Color(0.22f, 0.28f, 0.34f, 0.78f), () => IsSprinting = true, () => IsSprinting = false);
            MakeButton("BAG", root, new Vector2(1840, 780), new Vector2(105, 105),
                       new Color(0.36f, 0.28f, 0.48f, 0.82f), () => InventoryPressed = true, null);

            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                MakeButton("W" + (i + 1), root, new Vector2(880 + i * 105, 105), new Vector2(88, 78),
                           new Color(0.14f, 0.18f, 0.24f, 0.75f), () => WeaponSlotRequest = slot, null);
            }
        }

        private static Image MakeImage(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return img;
        }

        private static TouchButton MakeButton(string label, Transform parent, Vector2 pos, Vector2 size,
                                              Color color, System.Action onDown, System.Action onUp)
        {
            Image img = MakeImage(label, parent, pos, size, color);
            GameObject go = img.gameObject;
            Text txt = new GameObject("Label").AddComponent<Text>();
            txt.transform.SetParent(go.transform, false);
            txt.font = UIFonts.Default;
            txt.text = label;
            txt.fontSize = label == "FIRE" ? 34 : 22;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(1f, 0.96f, 0.88f);
            txt.raycastTarget = false;
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            TouchButton btn = go.AddComponent<TouchButton>();
            btn.OnDown = onDown;
            btn.OnUp = onUp;
            return btn;
        }

        private void Update()
        {
            HandleTouch();
            HandleDesktop();
        }

        private void HandleTouch()
        {
            int count = Input.touchCount;
            bool joyFound = false;
            for (int i = 0; i < count; i++)
            {
                Touch t = Input.GetTouch(i);
                if (ReservedTouchIds.Contains(t.fingerId)) continue;

                if (t.fingerId == _joyTouchId || (t.phase == TouchPhase.Began && IsInJoystickZone(t.position)))
                {
                    if (t.phase == TouchPhase.Began && _joyTouchId == -100)
                    {
                        _joyTouchId = t.fingerId;
                        _joyOrigin = t.position;
                    }
                    if (t.fingerId == _joyTouchId)
                    {
                        joyFound = true;
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                        {
                            _joyTouchId = -100;
                            MoveInput = Vector2.zero;
                            if (_knob != null) _knob.GetComponent<RectTransform>().anchoredPosition = new Vector2(195, 210);
                        }
                        else
                        {
                            Vector2 d = (t.position - _joyOrigin) / _joyRadius;
                            if (d.magnitude > 1f) d.Normalize();
                            MoveInput = d;
                            if (_knob != null)
                                _knob.GetComponent<RectTransform>().anchoredPosition = new Vector2(195, 210) + d * _joyRadius;
                        }
                    }
                }
                else if (IsInLookZone(t.position))
                {
                    if (t.phase == TouchPhase.Moved)
                        _lookDelta += t.deltaPosition * 0.085f;
                }
            }
            if (!joyFound && _joyTouchId != -100)
            {
                _joyTouchId = -100;
                MoveInput = Vector2.zero;
            }
        }

        private void HandleDesktop()
        {
            if (Input.touchCount > 0) return;
            float x = 0f, y = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (x != 0f || y != 0f) MoveInput = new Vector2(x, y).normalized;
            else if (_joyTouchId == -100) MoveInput = Vector2.zero;

            if (Input.GetKey(KeyCode.LeftShift)) IsSprinting = true;
            if (Input.GetMouseButton(0)) IsFiring = true;
            if (Input.GetMouseButton(1)) IsAiming = true;
            if (Input.GetKeyDown(KeyCode.Space)) JumpPressed = true;
            if (Input.GetKeyDown(KeyCode.C)) CrouchPressed = true;
            if (Input.GetKeyDown(KeyCode.Z)) PronePressed = true;
            if (Input.GetKeyDown(KeyCode.R)) ReloadPressed = true;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)) UsePressed = true;
            if (Input.GetKeyDown(KeyCode.G)) GrenadePressed = true;
            if (Input.GetKeyDown(KeyCode.V)) VehiclePressed = true;
            if (Input.GetKeyDown(KeyCode.Q)) SwapPressed = true;
            if (Input.GetKeyDown(KeyCode.Tab)) InventoryPressed = true;
            if (Input.GetKeyDown(KeyCode.Alpha1)) WeaponSlotRequest = 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) WeaponSlotRequest = 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) WeaponSlotRequest = 2;

            Vector2 mouse = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
            if (_lastMouse != Vector2.zero && (Input.GetMouseButton(1) || Cursor.lockState == CursorLockMode.Locked))
                _lookDelta += new Vector2(mouse.x - _lastMouse.x, mouse.y - _lastMouse.y) * 0.16f;
            _lastMouse = mouse;
        }

        private bool IsInJoystickZone(Vector2 screenPos)
        {
            float w = Screen.width, h = Screen.height;
            return screenPos.x < w * 0.30f && screenPos.y < h * 0.45f;
        }

        private bool IsInLookZone(Vector2 screenPos)
        {
            return screenPos.x > Screen.width * 0.25f && screenPos.y > Screen.height * 0.12f;
        }

        public Vector2 ConsumeLookDelta()
        {
            Vector2 d = _lookDelta;
            _lookDelta = Vector2.zero;
            return d;
        }

        public void ClearFrameInputs()
        {
            JumpPressed = false;
            CrouchPressed = false;
            PronePressed = false;
            ReloadPressed = false;
            UsePressed = false;
            GrenadePressed = false;
            VehiclePressed = false;
            SwapPressed = false;
            WeaponSlotRequest = -1;
            InventoryPressed = false;
        }
    }

    /// <summary>UGUI button that tracks touch IDs so look-drag ignores button presses.</summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action OnDown;
        public System.Action OnUp;
        private int _fingerId = -100;

        public void OnPointerDown(PointerEventData eventData)
        {
            _fingerId = eventData.pointerId;
            TouchInput.ReservedTouchIds.Add(_fingerId);
            if (OnDown != null) OnDown();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            TouchInput.ReservedTouchIds.Remove(_fingerId);
            _fingerId = -100;
            if (OnUp != null) OnUp();
        }
    }

    public static class UIFonts
    {
        private static Font _default;
        public static Font Default
        {
            get
            {
                if (_default == null)
                {
                    _default = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_default == null) _default = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _default;
            }
        }
    }
}
