using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;

namespace GullyVerse
{
    public sealed class StagePerformance : MonoBehaviour
    {
        private const float SampleSeconds = 15f;
        [SerializeField] private string sceneScope;

        public void SetSceneScope(string label) => sceneScope = label;
        private readonly List<float> frameTimes = new List<float>(2048);
        private RenderCounter drawCalls;
        private RenderCounter triangles;
        private RenderCounter passes;
        private InspectionStage inspection;
        private long peakTrackedBytes;
        private float elapsed;
        private bool sampling;
        private bool standaloneDiagnostic;

        private void Start()
        {
            inspection = GetComponent<InspectionStage>();
            standaloneDiagnostic = Application.platform == RuntimePlatform.WindowsPlayer && Debug.isDebugBuild &&
                Array.IndexOf(Environment.GetCommandLineArgs(), "-gullyVerseSampleCourse") >= 0;
            if (standaloneDiagnostic)
            {
                Application.runInBackground = true;
                Invoke(nameof(BeginSample), 3f);
            }
        }

        private void Update()
        {
            if (Keyboard.current?.f9Key.wasPressedThisFrame == true && !sampling)
                BeginSample();
            if (!sampling)
                return;

            float seconds = Time.unscaledDeltaTime;
            if (seconds <= 0f)
                return;

            frameTimes.Add(seconds * 1000f);
            elapsed += seconds;
            drawCalls.Sample();
            triangles.Sample();
            passes.Sample();
            peakTrackedBytes = Math.Max(peakTrackedBytes, Profiler.GetTotalAllocatedMemoryLong());
            if (elapsed >= SampleSeconds)
                End();
        }

        private void BeginSample()
        {
            if (sampling)
                return;
            frameTimes.Clear();
            elapsed = 0f;
            peakTrackedBytes = 0;
            drawCalls = new RenderCounter("Draw Calls Count");
            triangles = new RenderCounter("Triangles Count");
            passes = new RenderCounter("SetPass Calls Count");
            sampling = true;
        }

        private void End()
        {
            sampling = false;
            DisposeCounters();

            frameTimes.Sort();
            int p95Index = Mathf.Clamp(Mathf.CeilToInt(frameTimes.Count * 0.95f) - 1, 0, frameTimes.Count - 1);
            string mode = Application.isEditor ? Application.isBatchMode ? "Unity Editor (batch mode)" : "Unity Editor"
                : Application.platform.ToString();
            string scope = !string.IsNullOrWhiteSpace(sceneScope) ? sceneScope :
                inspection != null && inspection.HasVisibleHero ? "Inspection course with hero" : "Inspection course only";
            string contents = FormattableString.Invariant(
                $"Mode: {mode}\nScope: {scope}\nRendered draws observed: {drawCalls.HasNonzeroSamples}\nDevice: {SystemInfo.deviceModel}\nOS: {SystemInfo.operatingSystem}\nGPU: {SystemInfo.graphicsDeviceName}\nAPI: {SystemInfo.graphicsDeviceType}\nResolution: {Screen.width}x{Screen.height}\nVSync: {QualitySettings.vSyncCount}\nTarget frame rate: {Application.targetFrameRate}\nDuration seconds: {elapsed:F2}\nFrames: {frameTimes.Count}\nAverage FPS: {frameTimes.Count / elapsed:F2}\nP95 frame time ms: {frameTimes[p95Index]:F2}\nMean draw calls: {drawCalls.Mean}\nMean rendered triangles: {triangles.Mean}\nMean SetPass calls: {passes.Mean}\nPeak Unity-tracked allocated bytes: {peakTrackedBytes}\n");

            string folder = Path.Combine(Application.isEditor || standaloneDiagnostic ? Directory.GetCurrentDirectory() : Application.persistentDataPath, "Recordings");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, $"GullyVerse-performance-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");
            File.WriteAllText(path, contents);
            Debug.Log($"Saved stage performance to {path}\n{contents}");
            if (standaloneDiagnostic)
                Application.Quit(drawCalls.HasNonzeroSamples ? 0 : 1);
        }

        private void OnDisable()
        {
            DisposeCounters();
            sampling = false;
        }

        private void DisposeCounters()
        {
            drawCalls.Dispose();
            triangles.Dispose();
            passes.Dispose();
        }

        private struct RenderCounter
        {
            private ProfilerRecorder recorder;
            private long sum;
            private int count;

            public RenderCounter(string name)
            {
                recorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, name, 1);
                sum = 0;
                count = 0;
            }

            public bool HasNonzeroSamples => count > 0 && sum > 0;
            public string Mean => count == 0 ? "unavailable" : ((double)sum / count).ToString("F2", CultureInfo.InvariantCulture);

            public void Sample()
            {
                if (!recorder.Valid || recorder.Count == 0)
                    return;

                sum += recorder.LastValue;
                count++;
            }

            public void Dispose()
            {
                if (recorder.Valid)
                    recorder.Dispose();
                recorder = default;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.MouseDown)
                return;

            Rect safe = Screen.safeArea;
            var button = new Rect(safe.x + 12f, Screen.height - safe.yMax + 118f, 120f, 28f);
            if (sampling)
                GUI.Box(button, $"Profiling {Mathf.CeilToInt(SampleSeconds - elapsed)} s");
            else if (Application.isMobilePlatform)
                GUI.Box(button, "Sample frames");
        }

        private void LateUpdate()
        {
            if (sampling || !Application.isMobilePlatform)
                return;

            Rect safe = Screen.safeArea;
            var button = new Rect(safe.x + 12f, Screen.height - safe.yMax + 118f, 120f, 28f);
            foreach (var touch in UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches)
            {
                Vector2 point = touch.screenPosition;
                point.y = Screen.height - point.y;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began && button.Contains(point))
                {
                    BeginSample();
                    break;
                }
            }
        }
    }
}

