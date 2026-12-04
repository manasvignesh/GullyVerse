using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace GullyVerse
{
    [DefaultExecutionOrder(-30)]
    public sealed class CharacterInput : MonoBehaviour
    {
        private enum TouchControl { None, Move, Look, Jump, Sprint, Wave, Interact, Inspect }

        private int moveFinger = -1;
        private int lookFinger = -1;
        private int sprintFinger = -1;
        private Vector2 moveOrigin;
        private Vector2 touchMovement;
        private bool sawTouch;
        private bool touchEnabled;
        private const float StickDeadZone = 0.12f;

        public Vector2 Movement { get; private set; }
        public Vector2 LookDegrees { get; private set; }
        public bool Walk { get; private set; }
        public bool Sprint { get; private set; }
        public bool Jump { get; private set; }
        public bool Wave { get; private set; }
        public bool Interact { get; private set; }
        public bool Inspect { get; private set; }
        public bool ShowTouchControls => Application.isMobilePlatform || sawTouch;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            touchEnabled = true;
        }

        private void OnDisable()
        {
            ResetTouches();
            if (touchEnabled)
            {
                EnhancedTouchSupport.Disable();
                touchEnabled = false;
            }
            UnlockCursor();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                ResetTouches();
                UnlockCursor();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                ResetTouches();
        }

        private static void UnlockCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            Vector2 desktopMove = Vector2.zero;
            LookDegrees = Vector2.zero;
            Walk = false;
            Sprint = false;
            Jump = false;
            Wave = false;
            Interact = false;
            Inspect = false;

            if (keyboard != null)
            {
                desktopMove.x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                    keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
                desktopMove.y = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                    keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
                Walk = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
                Sprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                Jump = keyboard.spaceKey.wasPressedThisFrame;
                Wave = keyboard.qKey.wasPressedThisFrame;
                Interact = keyboard.eKey.wasPressedThisFrame;
                Inspect = keyboard.iKey.wasPressedThisFrame;
                if (keyboard.escapeKey.wasPressedThisFrame)
                    UnlockCursor();
            }

            if (mouse != null && mouse.rightButton.isPressed && !Application.isMobilePlatform)
            {
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                if (Cursor.lockState == CursorLockMode.Locked)
                    LookDegrees = mouse.delta.ReadValue() * 0.17f;
            }
            else
            {
                UnlockCursor();
            }

            ReadTouches();
            Sprint |= sprintFinger != -1;
            Movement = Vector2.ClampMagnitude(moveFinger == -1 ? desktopMove : touchMovement, 1f);
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }

        private void ReadTouches()
        {
            var area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0)
                return;

            float scale = UiScale(area);
            bool hasMove = false;
            bool hasLook = false;
            bool hasSprint = false;
            foreach (var touch in Touch.activeTouches)
            {
                int id = touch.touchId;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                    touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                    continue;

                sawTouch = true;
                Vector2 position = ToGui(touch.screenPosition);
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                    BeginTouch(id, position, SafeGuiArea(area), scale);

                if (id == moveFinger)
                {
                    hasMove = true;
                    Vector2 offset = position - moveOrigin;
                    offset.y = -offset.y;
                    Vector2 raw = offset / (54f * scale);
                    float strength = Mathf.InverseLerp(StickDeadZone, 1f, raw.magnitude);
                    touchMovement = raw.normalized * strength;
                }
                if (id == lookFinger)
                {
                    hasLook = true;
                    if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved)
                        LookDegrees += touch.delta * (0.22f / scale);
                }
                hasSprint |= id == sprintFinger;
            }
            if (!hasMove)
            {
                moveFinger = -1;
                touchMovement = Vector2.zero;
            }
            if (!hasLook)
                lookFinger = -1;
            if (!hasSprint)
                sprintFinger = -1;
        }

        private void BeginTouch(int id, Vector2 position, Rect area, float scale)
        {
            if (!area.Contains(position))
                return;

            TouchControl control = TouchControl.None;
            for (int index = (int)TouchControl.Jump; index <= (int)TouchControl.Inspect; index++)
            {
                if (ButtonRect((TouchControl)index, area, scale).Contains(position))
                {
                    control = (TouchControl)index;
                    break;
                }
            }
            if (control == TouchControl.None)
                control = position.x < area.x + area.width * 0.43f && position.y > area.y + area.height * 0.42f
                    ? TouchControl.Move : TouchControl.Look;

            switch (control)
            {
                case TouchControl.Move when moveFinger == -1:
                    moveFinger = id;
                    moveOrigin = position;
                    break;
                case TouchControl.Look when lookFinger == -1: lookFinger = id; break;
                case TouchControl.Sprint when sprintFinger == -1: sprintFinger = id; break;
                case TouchControl.Jump: Jump = true; break;
                case TouchControl.Wave: Wave = true; break;
                case TouchControl.Interact: Interact = true; break;
                case TouchControl.Inspect: Inspect = true; break;
            }
        }

        private void ResetTouches()
        {
            moveFinger = -1;
            lookFinger = -1;
            sprintFinger = -1;
            touchMovement = Vector2.zero;
        }

        private static Vector2 ToGui(Vector2 point) => new Vector2(point.x, Screen.height - point.y);
        private static Rect SafeGuiArea(Rect area) => new Rect(area.xMin, Screen.height - area.yMax, area.width, area.height);
        private static float UiScale(Rect area) => Mathf.Clamp(Mathf.Min(area.width / 700f, area.height / 390f), 0.65f, 2.5f);

        private static Rect ButtonRect(TouchControl control, Rect area, float scale)
        {
            float right = area.xMax - 14f * scale;
            float bottom = area.yMax - 14f * scale;
            float width = 78f * scale;
            float height = 44f * scale;
            return control switch
            {
                TouchControl.Jump => new Rect(right - width, bottom - height, width, height),
                TouchControl.Sprint => new Rect(right - width, bottom - height * 2.15f, width, height),
                TouchControl.Wave => new Rect(right - width * 2.12f, bottom - height, width, height),
                TouchControl.Interact => new Rect(right - width * 2.12f, bottom - height * 2.15f, width, height),
                _ => new Rect(right - width, area.y + 14f * scale, width, height)
            };
        }

        private void OnGUI()
        {
            if (!ShowTouchControls || Event.current.type != EventType.Repaint)
                return;

            Rect area = SafeGuiArea(Screen.safeArea);
            float scale = UiScale(area);
            GUI.Box(ButtonRect(TouchControl.Jump, area, scale), "Jump");
            GUI.Box(ButtonRect(TouchControl.Sprint, area, scale), "Sprint");
            GUI.Box(ButtonRect(TouchControl.Wave, area, scale), "Wave");
            GUI.Box(ButtonRect(TouchControl.Interact, area, scale), "Interact");
            GUI.Box(ButtonRect(TouchControl.Inspect, area, scale), "Inspect");
            Vector2 center = moveFinger == -1 ? new Vector2(area.x + 76f * scale, area.yMax - 76f * scale) : moveOrigin;
            GUI.Box(new Rect(center.x - 52f * scale, center.y - 52f * scale, 104f * scale, 104f * scale), "");
            Vector2 knob = center + new Vector2(touchMovement.x, -touchMovement.y) * (34f * scale);
            GUI.Box(new Rect(knob.x - 16f * scale, knob.y - 16f * scale, 32f * scale, 32f * scale), "");
        }
    }
}
