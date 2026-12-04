using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GullyVerse.Editor
{
    [InitializeOnLoad]
    public static class PhaseOneASmoke
    {
        private const string Pending = "GullyVerse.Phase1A.SmokePending";
        private static Keyboard keyboard;
        private static Touchscreen touchscreen;
        private static CharacterMotor motor;
        private static ThirdPersonCamera cameraRig;
        private static double started;
        private static double deadline;
        private static int step;
        private static float baselineHeight;
        private static float jumpPeak;
        private static Vector3 origin;
        private static InputSettings.EditorInputBehaviorInPlayMode previousEditorRouting;
        private static InputSettings.BackgroundBehavior previousBackgroundBehavior;
        private static bool changedInputSettings;
        private static Vector2 stickOrigin;
        private static Vector2 lookOrigin;
        private static float priorYaw;

        static PhaseOneASmoke()
        {
            EditorApplication.playModeStateChanged += PlayModeChanged;
        }

        [MenuItem("GullyVerse/Phase 1A/Run Controller Smoke Test")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before starting the smoke test.");
            PhaseOneAProject.OpenOrCreateStage();
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        private static void PlayModeChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false))
                return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                started = EditorApplication.timeSinceStartup;
                deadline = started + 12d;
                step = 0;
                EditorApplication.update += Tick;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Pending);
                EditorApplication.update -= Tick;
            }
        }

        private static void Tick()
        {
            try
            {
                double now = EditorApplication.timeSinceStartup;
                if (now > deadline)
                    throw new InvalidOperationException($"The controller did not reach smoke test step {step} in time.");
                if (step == 0)
                {
                    if (now < started + 0.55d)
                        return;
                    motor = UnityEngine.Object.FindFirstObjectByType<CharacterMotor>();
                    cameraRig = UnityEngine.Object.FindFirstObjectByType<ThirdPersonCamera>();
                    if (motor == null || cameraRig == null || !motor.Grounded)
                        return;
                    var settings = InputSystem.settings;
                    previousEditorRouting = settings.editorInputBehaviorInPlayMode;
                    previousBackgroundBehavior = settings.backgroundBehavior;
                    settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    changedInputSettings = true;
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    origin = motor.transform.position;
                    Drive(Key.W, Key.LeftCtrl);
                    Advance(1);
                }
                else if (step == 1 && now >= started + 0.55d)
                {
                    Assert(motor.Speed > 0.8f && motor.Speed < 1.95f,
                        $"Walk speed was {motor.Speed:F2} m/s. W={keyboard.wKey.isPressed}, Ctrl={keyboard.leftCtrlKey.isPressed}, current={Keyboard.current == keyboard}.");
                    Drive(Key.W);
                    Advance(2);
                }
                else if (step == 2 && now >= started + 0.55d)
                {
                    Assert(motor.Speed > 2.5f && motor.Speed < 4.1f, $"Run speed was {motor.Speed:F2} m/s.");
                    Drive(Key.W, Key.LeftShift);
                    Advance(3);
                }
                else if (step == 3 && now >= started + 0.55d)
                {
                    Assert(motor.Speed > 4.3f && motor.transform.position.z > origin.z + 3f,
                        $"Sprint speed was {motor.Speed:F2} m/s or forward movement was too short.");
                    Drive();
                    Advance(4);
                }
                else if (step == 4 && now >= started + 0.55d)
                {
                    Assert(motor.Grounded && motor.Speed < 0.15f, "The player did not settle after input release.");
                    baselineHeight = motor.transform.position.y;
                    jumpPeak = baselineHeight;
                    Drive(Key.Space);
                    Advance(5);
                }
                else if (step == 5)
                {
                    jumpPeak = Mathf.Max(jumpPeak, motor.transform.position.y);
                    if (now >= started + 0.9d)
                    {
                        Assert(jumpPeak - baselineHeight > 0.48f && motor.Grounded, "The player did not jump and return to the ground.");
                        Drive(Key.I);
                        Advance(6);
                    }
                }
                else if (step == 6 && now >= started + 0.25d)
                {
                    Assert(cameraRig.IsInspecting, "The inspection input did not switch the camera.");
                    var offset = cameraRig.transform.position - motor.transform.position;
                    Assert(Vector3.Dot(offset, motor.transform.forward) > 0.4f, "The inspection camera did not face the player from the front.");
                    cameraRig.SetInspection(false);
                    var capsule = motor.GetComponent<CharacterController>();
                    capsule.enabled = false;
                    motor.transform.position = new Vector3(0f, 0.02f, 5.8f);
                    capsule.enabled = true;
                    Drive(Key.D);
                    Advance(7);
                }
                else if (step == 7 && now >= started + 0.55d)
                {
                    Assert(motor.transform.position.x > 0.4f && motor.transform.position.x < 0.76f && motor.Speed < 0.2f,
                        $"The passage wall failed to stop the player. Position X={motor.transform.position.x:F2}, speed={motor.Speed:F2}.");
                    Assert(Vector3.Dot(motor.transform.forward, Vector3.right) > 0.97f, "The player did not turn toward the movement direction.");
                    cameraRig.SetInspectionView(180f, false);
                    Drive();
                    Advance(8);
                }
                else if (step == 8 && now >= started + 0.25d)
                {
                    Vector3 cameraOffset = cameraRig.transform.position - motor.transform.position;
                    Assert(cameraOffset.x >= 0f && cameraOffset.x < 0.31f, "The camera did not move inside the near wall.");
                    Debug.Log($"GullyVerse Phase 1A controller smoke passed. Jump height was {jumpPeak - baselineHeight:F2} m.");
                    Rect safe = Screen.safeArea;
                    if (safe.width < 400 || safe.height < 240)
                    {
                        Debug.Log("GullyVerse synthetic touch skipped because this session has no usable game surface.");
                        Finish(0);
                        return;
                    }
                    cameraRig.SetInspection(false);
                    touchscreen = InputSystem.AddDevice<Touchscreen>();
                    stickOrigin = new Vector2(safe.xMin + safe.width * 0.18f, safe.yMin + safe.height * 0.18f);
                    lookOrigin = new Vector2(safe.xMin + safe.width * 0.69f, safe.yMin + safe.height * 0.64f);
                    priorYaw = cameraRig.Yaw;
                    SendTouch(1, stickOrigin, UnityEngine.InputSystem.TouchPhase.Began);
                    SendTouch(2, lookOrigin, UnityEngine.InputSystem.TouchPhase.Began);
                    Advance(9);
                }
                else if (step == 9 && now >= started + 0.18d)
                {
                    SendTouch(1, stickOrigin + Vector2.up * 65f, UnityEngine.InputSystem.TouchPhase.Moved);
                    SendTouch(2, lookOrigin + Vector2.right * 45f, UnityEngine.InputSystem.TouchPhase.Moved);
                    Advance(10);
                }
                else if (step == 10 && now >= started + 0.22d)
                {
                    var input = motor.GetComponent<CharacterInput>();
                    Assert(input.Movement.y > 0.4f && Mathf.Abs(Mathf.DeltaAngle(priorYaw, cameraRig.Yaw)) > 2f,
                        $"Simultaneous touch failed. Move={input.Movement}, delta yaw={Mathf.DeltaAngle(priorYaw, cameraRig.Yaw):F2}.");
                    SendTouch(1, stickOrigin + Vector2.up * 65f, UnityEngine.InputSystem.TouchPhase.Ended);
                    SendTouch(2, lookOrigin + Vector2.right * 45f, UnityEngine.InputSystem.TouchPhase.Ended);
                    Advance(11);
                }
                else if (step == 11 && now >= started + 0.22d)
                {
                    Assert(motor.GetComponent<CharacterInput>().Movement == Vector2.zero, "Movement input was not cleared after touch release.");
                    Debug.Log("GullyVerse synthetic touch passed. Two simultaneous pointers moved the joystick and orbit, then released movement.");
                    Finish(0);
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Finish(1);
            }
        }

        private static void Drive(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            keyboard.MakeCurrent();
        }

        private static void SendTouch(int id, Vector2 position, UnityEngine.InputSystem.TouchPhase phase)
        {
            InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = id, position = position, phase = phase });
        }

        private static void Advance(int next)
        {
            step = next;
            started = EditorApplication.timeSinceStartup;
        }

        private static void Assert(bool expected, string message)
        {
            if (!expected)
                throw new InvalidOperationException(message);
        }

        private static void Finish(int result)
        {
            EditorApplication.update -= Tick;
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            keyboard = null;
            if (touchscreen != null)
                InputSystem.RemoveDevice(touchscreen);
            touchscreen = null;
            if (changedInputSettings)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorRouting;
                InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
                changedInputSettings = false;
            }
            SessionState.EraseBool(Pending);
            if (Application.isBatchMode)
                EditorApplication.Exit(result);
            else
                EditorApplication.ExitPlaymode();
        }
    }
}
