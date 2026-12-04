using UnityEngine;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace GullyVerse.Cricket
{
    internal sealed class CricketControls
    {
        public float Aim { get; private set; }
        public float Power { get; private set; } = .66f;
        public bool TouchSeen { get; private set; }
        public ShotStyle Shot { get; private set; } = ShotStyle.Drive;
        public DeliveryLength Length { get; private set; } = DeliveryLength.Good;
        private Vector2 touchOrigin;
        private int finger = -1;

        public (bool act, bool pause) Read(bool batting, bool live, Rect actionArea, Rect gestureArea)
        {
            var keys = Keyboard.current;
            bool acted = false;
            bool pause = false;
            if (keys != null)
            {
                if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame)
                    AdjustAim(-.42f);
                if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)
                    AdjustAim(.42f);
                if (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame)
                    AdjustPower(.16f);
                if (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame)
                    AdjustPower(-.16f);
                if (live)
                {
                    if (keys.digit1Key.wasPressedThisFrame) SetChoice(batting,1);
                    if (keys.digit2Key.wasPressedThisFrame) SetChoice(batting,2);
                    if (keys.digit3Key.wasPressedThisFrame) SetChoice(batting,3);
                }
                acted = keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame;
                pause = keys.escapeKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (live && mouse != null && !Application.isMobilePlatform && mouse.leftButton.wasPressedThisFrame)
                acted |= gestureArea.Contains(ToHud(mouse.position.ReadValue()));
            var screen = Touchscreen.current;
            if (screen == null)
                return (acted,pause);
            foreach (var touch in screen.touches)
            {
                TouchPhase phase = touch.phase.ReadValue();
                Vector2 point = ToHud(touch.position.ReadValue());
                int id = touch.touchId.ReadValue();
                if (phase == TouchPhase.Began && finger < 0 && gestureArea.Contains(point) &&
                    !actionArea.Contains(point) && live)
                {
                    finger = id;
                    touchOrigin = point;
                    TouchSeen = true;
                }
                if (id != finger || !live)
                    continue;
                if (phase == TouchPhase.Ended)
                {
                    Vector2 delta = point - touchOrigin;
                    float width = Mathf.Max(52f, gestureArea.width*.20f);
                    if (batting && delta.sqrMagnitude >= 324f)
                    {
                        AdjustFromSwipe(delta, width);
                        acted = true;
                    }
                    else if (!batting && delta.sqrMagnitude >= 324f)
                    {
                        Aim = Mathf.Clamp(delta.x / width, -1f, 1f);
                        Power = Mathf.Clamp01(.66f - delta.y / width * .7f);
                    }
                    finger = -1;
                }
                else if (phase == TouchPhase.Canceled)
                    finger = -1;
            }
            if (!live)
                finger = -1;
            return (acted,pause);
        }

        private void AdjustFromSwipe(Vector2 delta, float width)
        {
            if (delta.sqrMagnitude < 324f)
                return;
            Aim = Mathf.Clamp(delta.x / width, -1f, 1f);
            Power = Mathf.Clamp01(.58f + delta.magnitude / width * .43f);
        }

        public void AdjustAim(float change) => Aim = Mathf.Clamp(Aim + change,-1f,1f);
        public void AdjustPower(float change) => Power = Mathf.Clamp01(Power + change);
        public void SetChoice(bool batting,int index)
        {
            if (batting) Shot = (ShotStyle)index;
            else Length = (DeliveryLength)index;
        }
        public void Reset()
        {
            finger = -1;
            Aim = 0f;
            Power = .66f;
            Shot = ShotStyle.Drive;
            Length = DeliveryLength.Good;
        }

        private static Vector2 ToHud(Vector2 point) => new(point.x,Screen.height-point.y);
    }
}
