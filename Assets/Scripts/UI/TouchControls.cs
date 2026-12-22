using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Voidstrike
{
    /// <summary>
    /// On-screen Android controls matching the reference layout:
    /// dynamic left joystick, drag-to-look right side, FIRE / AIM big cluster,
    /// jump, reload, grenade, heal, crouch/prone, weapon cycle, emote, pause
    /// and a contextual action button (JUMP / OPEN PARACHUTE / PICK UP / ENTER).
    /// Desktop keyboard+mouse is merged in by PlayerController.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        public Vector2 MoveAxis { get; private set; }
        public bool FireHeld { get; private set; }
        public bool SprintLatched { get; internal set; }
        public bool VehicleModeActive { get; private set; }
        public float VehicleThrottle { get; private set; }
        public bool VehicleHandbrake { get; private set; }

        private int jumpF = -1, reloadF = -1, grenadeF = -1, healF = -1, crouchF = -1, proneF = -1,
            cycleF = -1, interactF = -1, emoteF = -1, pauseF = -1, contextF = -1, aimF = -1;

        public bool JumpPressedEdge => jumpF == Time.frameCount;
        public bool ReloadPressedEdge => reloadF == Time.frameCount;
        public bool GrenadePressedEdge => grenadeF == Time.frameCount;
        public bool HealPressedEdge => healF == Time.frameCount;
        public bool CrouchPressedEdge => crouchF == Time.frameCount;
        public bool PronePressedEdge => proneF == Time.frameCount;
        public bool CyclePressedEdge => cycleF == Time.frameCount;
        public bool InteractPressedEdge => interactF == Time.frameCount;
        public bool EmotePressedEdge => emoteF == Time.frameCount;
        public bool PausePressedEdge => pauseF == Time.frameCount;
        public bool ContextPressed => contextF == Time.frameCount;
        public bool AimPressedEdge => aimF == Time.frameCount;

        private Vector2 lookAccum;
        public Vector2 ConsumeLook()
        {
            var v = lookAccum;
            lookAccum = Vector2.zero;
            return v;
        }
        public void AddLook(Vector2 d) { lookAccum += d; }

        private GameObject contextButtonGo;
        private Text contextLabel;
        private GameObject vehiclePanel;
        private Image aimBtnImage;
        private bool aimVisualState;

        private Transform canvasRoot;

        public void BuildUI(RectTransform rootRect)
        {
            canvasRoot = rootRect;

            // ---- look-drag surface (right 62% of screen), below buttons in hierarchy
            var lookZone = UIFactory.Image(rootRect, "LookZone", new Color(0, 0, 0, 0), null,
                new Vector2(0.38f, 0f), Vector2.one, Vector2.zero, Vector2.zero, true);
            lookZone.rectTransform.offsetMin = Vector2.zero;
            lookZone.rectTransform.offsetMax = Vector2.zero;
            var lookHandler = lookZone.gameObject.AddComponent<LookDragHandler>();
            lookHandler.Owner = this;

            // ---- joystick zone (left-bottom)
            var joyZone = UIFactory.Rect(rootRect, "JoystickZone", Vector2.zero, new Vector2(0.42f, 0.62f), Vector2.zero, Vector2.zero);
            joyZone.offsetMin = Vector2.zero; joyZone.offsetMax = Vector2.zero;
            var joyImg = joyZone.gameObject.AddComponent<Image>();
            joyImg.color = new Color(0, 0, 0, 0);
            joyImg.raycastTarget = true;
            var joy = joyZone.gameObject.AddComponent<JoystickHandler>();
            joy.Owner = this;
            joy.Build(joyZone);

            var v = Vector2.one;
            _ = v;

            // ---- right-side action cluster (positions mirror reference HUD)
            // FIRE (big)
            var fireBtn = UIFactory.Button(rootRect, "BtnFire", "FIRE", 30, new Color(0.9f, 0.25f, 0.08f, 0.85f), Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-118, 268), new Vector2(168, 168), null, UIFactory.CircleSprite);
            AddHold(fireBtn.gameObject, h => FireHeld = h);
            fireBtn.onClick.AddListener(() => ClickSound());

            // AIM (above fire)
            var aimBtn = UIFactory.Button(rootRect, "BtnAim", "AIM", 26, new Color(0.1f, 0.16f, 0.26f, 0.85f), Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-132, 448), new Vector2(118, 118),
                () => { aimF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);
            aimBtnImage = aimBtn.targetGraphic as Image;

            // JUMP (right of fire)
            UIFactory.Button(rootRect, "BtnJump", "JUMP", 24, new Color(0.1f, 0.16f, 0.26f, 0.85f), Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-322, 240), new Vector2(112, 112),
                () => { jumpF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);

            // RELOAD (left of fire, lower)
            UIFactory.Button(rootRect, "BtnReload", "RELOAD", 19, new Color(0.1f, 0.16f, 0.26f, 0.8f), Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-330, 372), new Vector2(104, 104),
                () => { reloadF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);

            // GRENADE (above reload)
            UIFactory.Button(rootRect, "BtnGrenade", "FRAG", 20, new Color(0.14f, 0.2f, 0.12f, 0.85f), Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-316, 492), new Vector2(104, 104),
                () => { grenadeF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);

            // CROUCH + PRONE (right edge stack)
            UIFactory.Button(rootRect, "BtnCrouch", "CROUCH", 17, new Color(0.1f, 0.16f, 0.26f, 0.8f), Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-58, 560), new Vector2(96, 84),
                () => { crouchF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);
            UIFactory.Button(rootRect, "BtnProne", "PRONE", 17, new Color(0.1f, 0.16f, 0.26f, 0.8f), Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-58, 656), new Vector2(96, 84),
                () => { proneF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);

            // left-top helpers: pause + emote
            UIFactory.Button(rootRect, "BtnPause", "| |", 26, new Color(0.06f, 0.09f, 0.14f, 0.8f), Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(52, -150), new Vector2(64, 64),
                () => { pauseF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);
            UIFactory.Button(rootRect, "BtnEmote", "EMOTE", 17, new Color(0.18f, 0.12f, 0.26f, 0.8f), Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, -150), new Vector2(96, 64),
                () => { emoteF = Time.frameCount; ClickSound(); }, UIFactory.CircleSprite);

            // ---- contextual button (JUMP / OPEN PARACHUTE / PICK UP / ENTER VEHICLE)
            var ctxBtn = UIFactory.Button(rootRect, "BtnContext", "JUMP!", 30, new Color(1f, 0.5f, 0.08f, 0.95f), Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-300, 10), new Vector2(270, 96),
                () => { contextF = Time.frameCount; interactF = Time.frameCount; ClickSound(); },
                UIFactory.GradientOrange);
            contextButtonGo = ctxBtn.gameObject;
            contextLabel = ctxBtn.GetComponentInChildren<Text>();
            contextButtonGo.SetActive(false);

            // ---- vehicle panel (gas / brake / handbrake), hidden until driving
            vehiclePanel = new GameObject("VehiclePanel", typeof(RectTransform));
            vehiclePanel.transform.SetParent(rootRect, false);
            var vpRect = vehiclePanel.GetComponent<RectTransform>();
            vpRect.anchorMin = new Vector2(1, 0); vpRect.anchorMax = new Vector2(1, 0);
            vpRect.anchoredPosition = new Vector2(-150, 300);
            vpRect.sizeDelta = new Vector2(320, 360);
            var gasBtn = UIFactory.Button(vehiclePanel.transform, "BtnGas", "GAS", 26, new Color(0.12f, 0.45f, 0.16f, 0.9f), Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -70), new Vector2(130, 130), null, UIFactory.CircleSprite);
            AddHold(gasBtn.gameObject, h => { if (h) VehicleThrottle = 1f; else if (VehicleThrottle > 0f) VehicleThrottle = 0f; });
            var brakeBtn = UIFactory.Button(vehiclePanel.transform, "BtnBrake", "BRAKE", 22, new Color(0.7f, 0.15f, 0.1f, 0.9f), Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70, -230), new Vector2(130, 130), null, UIFactory.CircleSprite);
            AddHold(brakeBtn.gameObject, h => { if (h) VehicleThrottle = -1f; else if (VehicleThrottle < 0f) VehicleThrottle = 0f; });
            var hbBtn = UIFactory.Button(vehiclePanel.transform, "BtnHandbrake", "HANDBRAKE", 15, new Color(0.1f, 0.16f, 0.26f, 0.9f), Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -70), new Vector2(130, 76), null, null);
            AddHold(hbBtn.gameObject, h => VehicleHandbrake = h);
            vehiclePanel.SetActive(false);
            _ = canvasRoot;
        }

        private static void AddHold(GameObject go, Action<bool> onHold)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onHold(true));
            trigger.triggers.Add(down);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onHold(false));
            trigger.triggers.Add(up);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => onHold(false));
            trigger.triggers.Add(exit);
        }

        private void ClickSound()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.UiClick, 0.5f);
        }

        public void SetContext(string label, bool show)
        {
            if (contextButtonGo == null) return;
            if (contextButtonGo.activeSelf != show) contextButtonGo.SetActive(show);
            if (show && contextLabel != null && !string.IsNullOrEmpty(label)) contextLabel.text = label;
        }

        public void SetVehicleMode(bool active)
        {
            VehicleModeActive = active;
            if (vehiclePanel != null) vehiclePanel.SetActive(active);
            if (!active) { VehicleThrottle = 0f; VehicleHandbrake = false; }
        }

        public void SetAimVisual(bool aiming)
        {
            if (aimBtnImage == null) return;
            if (aimVisualState == aiming) return;
            aimVisualState = aiming;
            aimBtnImage.color = aiming ? new Color(1f, 0.55f, 0.15f, 0.95f) : new Color(0.1f, 0.16f, 0.26f, 0.85f);
        }

        internal void SetMoveAxis(Vector2 axis)
        {
            MoveAxis = Vector2.ClampMagnitude(axis, 1f);
            SprintLatched = MoveAxis.magnitude > 0.94f;
        }

        // ---------------------------------------------------------------- handlers
        private class LookDragHandler : MonoBehaviour, IDragHandler, IPointerDownHandler
        {
            public TouchControls Owner;
            public void OnDrag(PointerEventData e) { if (Owner != null) Owner.AddLook(e.delta); }
            public void OnPointerDown(PointerEventData e) { }
        }

        private class JoystickHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public TouchControls Owner;
            private RectTransform zone;
            private RectTransform baseRect;
            private RectTransform knobRect;
            private Vector2 originLocal;
            private bool active;
            private const float Radius = 62f;

            public void Build(RectTransform zoneRect)
            {
                zone = zoneRect;
                var baseImg = UIFactory.Image(zone, "JoystickBase", new Color(0.08f, 0.1f, 0.14f, 0.45f), UIFactory.CircleSprite,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-160, -40), new Vector2(150, 150), false);
                baseRect = baseImg.rectTransform;
                var knobImg = UIFactory.Image(zone, "JoystickKnob", new Color(0.85f, 0.88f, 0.92f, 0.75f), UIFactory.CircleSprite,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-160, -40), new Vector2(66, 66), false);
                knobRect = knobImg.rectTransform;
                // d-pad hint cross inside base
                UIFactory.Text(baseRect, "Hint", "MOVE", 18, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            private Vector2 ToLocal(PointerEventData e)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, e.position, e.pressEventCamera, out var local))
                    return local;
                return Vector2.zero;
            }

            public void OnPointerDown(PointerEventData e)
            {
                originLocal = ToLocal(e);
                baseRect.anchoredPosition = originLocal;
                knobRect.anchoredPosition = originLocal;
                active = true;
            }

            public void OnDrag(PointerEventData e)
            {
                if (!active || Owner == null) return;
                Vector2 local = ToLocal(e);
                Vector2 delta = local - originLocal;
                if (delta.magnitude > Radius) delta = delta.normalized * Radius;
                knobRect.anchoredPosition = originLocal + delta;
                Owner.SetMoveAxis(new Vector2(delta.x / Radius, delta.y / Radius));
            }

            public void OnPointerUp(PointerEventData e)
            {
                active = false;
                if (Owner != null) Owner.SetMoveAxis(Vector2.zero);
                // ease back to default resting spot
                baseRect.anchoredPosition = new Vector2(-160, -40);
                knobRect.anchoredPosition = new Vector3(-160, -40, 0);
            }
        }
    }
}
