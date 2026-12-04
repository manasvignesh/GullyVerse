using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GullyVerse.Experiments
{
    [DefaultExecutionOrder(-40)]
    public sealed class AaravReview : MonoBehaviour
    {
        public Animator baseline;
        public Animator refined;
        public Light key;
        public Light fill;
        public Light rim;

        private Animator actor;
        private CharacterMotor motor;
        private ThirdPersonCamera cameraRig;
        private Camera renderCamera;
        private string phase;
        private bool before;
        private int frame;
        private Mesh baked;

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            before = args.Contains("-aaravBefore");
            actor = before ? baseline : refined;
            baseline.gameObject.SetActive(before);
            refined.gameObject.SetActive(!before);
            motor = GetComponent<CharacterMotor>();
            GetComponent<CharacterAnimation>().SetAnimator(actor);
            FindFirstObjectByType<InspectionStage>().SetHero(actor.transform);

            if (args.Contains("-gullyVerseSampleCourse"))
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                if (args.Contains("-aaravLod1"))
                    actor.GetComponent<LODGroup>()?.ForceLOD(1);
            }
        }

        private IEnumerator Start()
        {
            cameraRig = FindFirstObjectByType<ThirdPersonCamera>();
            renderCamera = cameraRig.GetComponent<Camera>();
            yield return null;
            Lighting(true);

            if (!Environment.GetCommandLineArgs().Contains("-aaravCapture"))
                yield break;

            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Time.captureFramerate = 60;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            string folder = Path.GetFullPath(Path.Combine("Recordings", "Phase1A3", before ? "Before" : "After"));
            string frames = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frames);
            foreach (var prior in Directory.EnumerateFiles(frames, "frame_*.png"))
                File.Delete(prior);
            var rendered = new WaitForEndOfFrame();

            cameraRig.SetInspection(true);
            cameraRig.enabled = false;
            var head = actor.GetBoneTransform(HumanBodyBones.Head);
            // Use identical framing and lighting in the paired captures.
            var views = new[]
            {
                ("Full", new Vector3(0f, .90f, 2.35f), new Vector3(0f, .76f, 0f), 43f, false),
                ("Face", new Vector3(.07f, 1.27f, .82f), new Vector3(0f, 1.244f, .02f), 38f, false),
                ("Side", new Vector3(2.35f, .93f, 0f), new Vector3(0f, .76f, 0f), 43f, false),
                ("Rear", new Vector3(0f, 1f, -2.35f), new Vector3(0f, .78f, 0f), 43f, false),
                ("Hair", new Vector3(-.48f, 1.59f, .56f), new Vector3(0f, 1.32f, .03f), 34f, false),
                ("Warm", new Vector3(.96f, .97f, 1.88f), new Vector3(0f, .80f, 0f), 45f, true),
                ("Distant", new Vector3(0f, 1.12f, 5.65f), new Vector3(0f, .79f, 0f), 43f, true)
            };
            foreach (var (label, position, look, fov, warm) in views)
            {
                Lighting(warm);
                renderCamera.fieldOfView = fov;
                renderCamera.transform.position = motor.transform.TransformPoint(position);
                renderCamera.transform.LookAt(motor.transform.TransformPoint(look));
                yield return null;
                yield return rendered;
                Capture(Path.Combine(folder, $"Unity-{label}.png"));
            }
            Debug.Log($"Aarav {head.name} mapped, presentation captures complete.");

            cameraRig.enabled = true;
            cameraRig.SetInspection(false);
            renderCamera.fieldOfView = 54f;
            Lighting(true);
            GameObject.Find("Wall left")?.SetActive(false);
            GameObject.Find("Wall right")?.SetActive(false);
            var route = new[]
            {
                ("Idle", 30, Array.Empty<Key>()),
                ("Walk", 58, new[] { Key.W, Key.LeftCtrl }),
                ("Run", 46, new[] { Key.W }),
                ("Sprint", 36, new[] { Key.W, Key.LeftShift }),
                ("Turn", 41, new[] { Key.A }),
                ("Settle", 14, Array.Empty<Key>()),
                ("Jump", 28, new[] { Key.Space }),
                ("Land", 56, Array.Empty<Key>())
            };
            var item = actor.GetComponent<LODGroup>();
            item?.ForceLOD(0);
            var skins = item != null
                ? item.GetLODs()[0].renderers.OfType<SkinnedMeshRenderer>().ToArray()
                : actor.GetComponentsInChildren<SkinnedMeshRenderer>();
            baked = new Mesh();
            int tick = 0;
            int impact = -1;
            using (var log = File.CreateText(Path.Combine(folder, "movement.csv")))
            {
                log.WriteLine("tick,phase,speed_mps,grounded,jumped,landed,yaw,actor_y,state,left_sole_m,right_sole_m");
                foreach (var (label, duration, keys) in route)
                {
                    phase = label;
                    for (int step = 0; step < duration; step++, tick++)
                    {
                        keyboard.MakeCurrent();
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                        yield return null;
                        yield return rendered;
                        bool landed = motor.LandedThisFrame;
                        if (landed)
                            impact = tick;
                        bool sampled = tick % 4 == 0 || (impact >= 0 && tick <= impact + 16);
                        var soles = sampled ? MeasureSoles(skins) : (float.NaN, float.NaN);
                        log.WriteLine(FormattableString.Invariant(
                            $"{tick},{label},{motor.Speed:F3},{motor.Grounded},{motor.JumpedThisFrame},{landed},{motor.transform.eulerAngles.y:F2},{motor.transform.position.y:F3},{actor.GetCurrentAnimatorStateInfo(0).shortNameHash},{soles.Item1:F4},{soles.Item2:F4}"));
                        if (tick % 4 == 0)
                            Capture(Path.Combine(frames, $"frame_{frame++:D4}.png"));
                        if (step == duration / 2 && label is "Walk" or "Run" or "Sprint" or "Turn" or "Jump")
                            Capture(Path.Combine(folder, $"Unity-{label}.png"));
                        if (landed)
                            Capture(Path.Combine(folder, "Unity-Contact.png"));
                        if (impact >= 0 && tick == impact + 10)
                            Capture(Path.Combine(folder, "Unity-LandRecovery.png"));
                        if (tick == 109)
                            Capture(Path.Combine(folder, "Unity-Gameplay.png"));
                    }
                }
            }
            Destroy(baked);
            InputSystem.RemoveDevice(keyboard);
            Time.captureFramerate = 0;
            Debug.Log($"Aarav captured {frame} frames, impact tick {impact}, in {folder}.");
            Application.Quit(impact < 0 ? 1 : 0);
        }

        private (float, float) MeasureSoles(SkinnedMeshRenderer[] skins)
        {
            float left = float.PositiveInfinity;
            float right = float.PositiveInfinity;
            foreach (var skin in skins)
            {
                skin.BakeMesh(baked);
                var pose = skin.transform;
                // The default BakeMesh already includes the FBX renderer scale.
                var toWorld = Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one);
                var root = motor.transform;
                foreach (var point in baked.vertices)
                {
                    Vector3 world = toWorld.MultiplyPoint3x4(point);
                    if (Vector3.Dot(world - root.position, root.right) < 0f)
                        left = Mathf.Min(left, world.y);
                    else
                        right = Mathf.Min(right, world.y);
                }
            }
            // The recorded landing is on the course's flat surface at y = 0.
            return (left, right);
        }

        private void Lighting(bool warm)
        {
            key.color = warm ? new Color(1f, .81f, .65f) : new Color(1f, .94f, .87f);
            key.intensity = warm ? 1.45f : 1.27f;
            key.transform.rotation = Quaternion.Euler(39f, 147f, 0f);
            fill.color = new Color(.71f, .83f, 1f);
            fill.intensity = warm ? .40f : .54f;
            rim.color = new Color(1f, .76f, .45f);
            rim.intensity = warm ? .80f : .39f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = warm ? new Color(.62f, .54f, .45f) : new Color(.61f, .61f, .62f);
            renderCamera.backgroundColor = warm ? new Color(.43f, .57f, .61f) : new Color(.33f, .44f, .49f);
        }

        private void Capture(string path)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(path, image.EncodeToPNG()); }
            finally { Destroy(image); }
        }

        private void OnGUI()
        {
            if (!string.IsNullOrEmpty(phase))
                GUI.Label(new Rect(14, Screen.height - 40, 260, 28), $"{(before ? "Phase 1A.2" : "Phase 1A.3")}  |  {phase}");
        }
    }
}

