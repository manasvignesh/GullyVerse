using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace GullyVerse
{
    public sealed class InspectionStage : MonoBehaviour
    {
        [SerializeField] private ThirdPersonCamera view;
        [SerializeField] private CharacterInput input;
        [SerializeField] private Light key;
        [SerializeField] private Transform hero;
        private bool warmLight;
        private bool turntable;
        private float orbitAngle;
        private bool captureInProgress;

        public bool HasVisibleHero => hero != null && hero.gameObject.activeInHierarchy;

        public void Configure(ThirdPersonCamera cameraRig, CharacterInput controls, Light keyLight)
        {
            view = cameraRig;
            input = controls;
            key = keyLight;
        }

        public void SetHero(Transform model) => hero = model;

        private void Start()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = 30;
            ApplyLight();
        }

        private void Update()
        {
            if (!view.IsInspecting || input.LookDegrees.sqrMagnitude > 0f)
                turntable = false;
            if (turntable)
            {
                orbitAngle = Mathf.Repeat(orbitAngle + 26f * Time.unscaledDeltaTime, 360f);
                view.SetInspectionView(orbitAngle, false, false);
            }

            if (view.IsInspecting)
            {
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    PressInspectionControl(mouse.position.ReadValue());
                foreach (var touch in Touch.activeTouches)
                {
                    if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                        PressInspectionControl(touch.screenPosition);
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.f1Key.wasPressedThisFrame) Inspect(180f, false);
            if (keyboard.f2Key.wasPressedThisFrame) Inspect(90f, false);
            if (keyboard.f3Key.wasPressedThisFrame) Inspect(0f, false);
            if (keyboard.f4Key.wasPressedThisFrame) Inspect(180f, true);
            if (keyboard.f5Key.wasPressedThisFrame) ToggleLight();
            if (keyboard.f6Key.wasPressedThisFrame && !captureInProgress)
                StartCoroutine(Capture());
        }

        private void Inspect(float angle, bool face)
        {
            turntable = false;
            view.SetInspectionView(angle, face);
        }

        private void ToggleLight()
        {
            warmLight = !warmLight;
            ApplyLight();
        }

        private void ApplyLight()
        {
            key.color = warmLight ? new Color(1f, 0.78f, 0.56f) : Color.white;
            key.intensity = warmLight ? 1.4f : 1.15f;
            key.transform.rotation = Quaternion.Euler(warmLight ? 36f : 50f, -34f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = warmLight ? new Color(0.51f, 0.49f, 0.48f) : new Color(0.56f, 0.58f, 0.63f);
        }

        private IEnumerator Capture()
        {
            captureInProgress = true;
            yield return new WaitForEndOfFrame();
            string folder = Path.Combine(Application.isEditor ? Directory.GetCurrentDirectory() : Application.persistentDataPath, "Recordings");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, $"GullyVerse-{System.DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                File.WriteAllBytes(path, image.EncodeToPNG());
                Debug.Log($"Saved Unity screenshot at {path}");
            }
            finally
            {
                Destroy(image);
                captureInProgress = false;
            }
        }

        private static Rect ControlRect(int index)
        {
            Rect safe = Screen.safeArea;
            float left = safe.x + 12f;
            float row = Screen.height - safe.yMax + 46f;
            return index < 4 ? new Rect(left + index * 59f, row, 55f, 30f)
                : new Rect(left + (index - 4) * 79f, row + 34f, 75f, 30f);
        }

        private void PressInspectionControl(Vector2 screenPoint)
        {
            var point = new Vector2(screenPoint.x, Screen.height - screenPoint.y);
            if (ControlRect(0).Contains(point)) Inspect(180f, false);
            else if (ControlRect(1).Contains(point)) Inspect(90f, false);
            else if (ControlRect(2).Contains(point)) Inspect(0f, false);
            else if (ControlRect(3).Contains(point)) Inspect(180f, true);
            else if (ControlRect(4).Contains(point))
            {
                turntable = !turntable;
                orbitAngle = 180f;
            }
            else if (ControlRect(5).Contains(point)) ToggleLight();
            else if (ControlRect(6).Contains(point)) view.SetInspection(false);
        }

        private void OnGUI()
        {
            if (captureInProgress || Event.current.type != EventType.Repaint)
                return;

            Rect safe = Screen.safeArea;
            float left = safe.x + 12f;
            float top = Screen.height - safe.yMax + 12f;
            if (hero == null)
                GUI.Box(new Rect(left, top, 248f, 28f), "Controller test · Awaiting hero");
            if (!view.IsInspecting)
            {
                if (!input.ShowTouchControls)
                    GUI.Label(new Rect(left, top + 33f, 630f, 24f), "WASD Move  ·  Ctrl Walk  ·  Shift Sprint  ·  Space Jump  ·  RMB Look  ·  I Inspect");
                return;
            }

            GUI.Box(ControlRect(0), "Front");
            GUI.Box(ControlRect(1), "Side");
            GUI.Box(ControlRect(2), "Rear");
            GUI.Box(ControlRect(3), "Face");
            GUI.Box(ControlRect(4), "Turntable");
            GUI.Box(ControlRect(5), warmLight ? "Neutral" : "Warm");
            GUI.Box(ControlRect(6), "Return");
        }
    }
}
