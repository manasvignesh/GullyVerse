using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GullyVerse.Experiments
{
    public sealed class CandidateEvidence : MonoBehaviour
    {
        private string phase;
        private int index;

        private IEnumerator Start()
        {
            if (!Environment.GetCommandLineArgs().Contains("-gullyVerseCandidateEvidence"))
                yield break;

            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Time.captureFramerate = 60;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            var motor = GetComponent<CharacterMotor>();
            var animator = GetComponentInChildren<Animator>();
            var camera = FindFirstObjectByType<ThirdPersonCamera>();
            string folder = Path.GetFullPath(Path.Combine("Recordings", "Phase1A2"));
            string frames = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frames);
            foreach (var prior in Directory.EnumerateFiles(frames, "frame_*.png"))
                File.Delete(prior);
            var endOfFrame = new WaitForEndOfFrame();

            var views = new[] { ("Front", 180f, false), ("Side", 90f, false),
                ("Rear", 0f, false), ("Face", 180f, true) };
            foreach (var (label, degrees, face) in views)
            {
                camera.SetInspectionView(degrees, face);
                yield return null;
                yield return endOfFrame;
                Capture(Path.Combine(folder, $"Unity-{label}.png"));
            }

            camera.SetInspection(false);
            // Clear the two corridor panels for the motion recording only.
            // This keeps feet and floor visible while using the normal motor and course.
            GameObject.Find("Wall left")?.SetActive(false);
            GameObject.Find("Wall right")?.SetActive(false);
            var timeline = new[]
            {
                ("Idle", 30, Array.Empty<Key>()),
                ("Walk", 58, new[] { Key.W, Key.LeftCtrl }),
                ("Run", 46, new[] { Key.W }),
                ("Sprint", 36, new[] { Key.W, Key.LeftShift }),
                ("Turn", 41, new[] { Key.A }),
                ("Settle", 14, Array.Empty<Key>()),
                ("Jump and airborne", 28, new[] { Key.Space }),
                ("Landing", 51, Array.Empty<Key>())
            };
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            using (var log = File.CreateText(Path.Combine(folder, "unity-movement.csv")))
            {
                log.WriteLine("tick,phase,speed,grounded,jumped,landed,yaw,x,y,z,animator_state,left_foot_y,right_foot_y");
                int tick = 0;
                foreach (var (label, duration, keys) in timeline)
                {
                    phase = label;
                    for (int elapsed = 0; elapsed < duration; elapsed++, tick++)
                    {
                        keyboard.MakeCurrent();
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                        yield return null;
                        yield return endOfFrame;
                        var position = motor.transform.position;
                        log.WriteLine(FormattableString.Invariant(
                            $"{tick},{label},{motor.Speed:F3},{motor.Grounded},{motor.JumpedThisFrame},{motor.LandedThisFrame},{motor.transform.eulerAngles.y:F2},{position.x:F3},{position.y:F3},{position.z:F3},{animator.GetCurrentAnimatorStateInfo(0).shortNameHash},{leftFoot.position.y:F3},{rightFoot.position.y:F3}"));
                        if (tick % 5 == 0)
                            Capture(Path.Combine(frames, $"frame_{index++:D4}.png"));
                        if (elapsed == duration / 2 &&
                            (label == "Walk" || label == "Run" || label == "Sprint" ||
                             label == "Turn" || label == "Jump and airborne"))
                            Capture(Path.Combine(folder, $"Unity-{(label == "Jump and airborne" ? "Airborne" : label)}.png"));
                        if (motor.JumpedThisFrame)
                            Capture(Path.Combine(folder, "Unity-Takeoff.png"));
                        if (motor.LandedThisFrame)
                            Capture(Path.Combine(folder, "Unity-Landing.png"));
                    }
                }
            }
            InputSystem.RemoveDevice(keyboard);
            Time.captureFramerate = 0;
            Debug.Log($"GullyVerse captured {index} rendered motion frames and motor telemetry to {folder}.");
            Application.Quit();
        }

        private void Capture(string path)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(path, image.EncodeToPNG()); }
            finally { Destroy(image); }
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(phase))
                return;
            GUI.Label(new Rect(14, Screen.height - 45, 240, 30), $"Aarav experiment  |  {phase}");
        }
    }
}


