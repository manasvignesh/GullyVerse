using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace GullyVerse.Editor
{
    public static class PhaseOneAProject
    {
        private const string Root = "Assets/GullyVerse";
        private const string StagePath = Root + "/Scenes/CharacterInspection.unity";
        private const string SettingsPath = Root + "/Settings";

        [InitializeOnLoadMethod]
        private static void ScheduleInitialStage()
        {
            if (!Application.isBatchMode)
                EditorApplication.delayCall += CreateInitialStageIfReady;
        }

        private static void CreateInitialStageIfReady()
        {
            Scene active = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || active.isDirty || !string.IsNullOrEmpty(active.path) ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(StagePath) != null)
                return;

            PrepareStage();
        }

        [MenuItem("GullyVerse/Phase 1A/Open or Create Inspection Scene")]
        public static void OpenOrCreateStage()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            PrepareStage();
        }

        private static void PrepareStage()
        {
            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Settings");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StagePath) == null)
            {
                ConfigureProject();
                CreateStage();
            }
            else
            {
                EditorSceneManager.OpenScene(StagePath);
            }

            var buildScenes = Array.FindAll(EditorBuildSettings.scenes, entry => entry.path != StagePath);
            var combined = new EditorBuildSettingsScene[1 + buildScenes.Length];
            combined[0] = new EditorBuildSettingsScene(StagePath, true);
            Array.Copy(buildScenes, 0, combined, 1, buildScenes.Length);
            EditorBuildSettings.scenes = combined;
            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static void ConfigureProject()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(SettingsPath + "/GullyVersePipeline.asset");
            if (pipeline == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(SettingsPath + "/GullyVerseRenderer.asset");
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, SettingsPath + "/GullyVerseRenderer.asset");
                }
                ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
                EditorUtility.SetDirty(renderer);
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.renderScale = 0.9f;
                pipeline.shadowDistance = 20f;
                pipeline.msaaSampleCount = 2;
                AssetDatabase.CreateAsset(pipeline, SettingsPath + "/GullyVersePipeline.asset");
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            PlayerSettings.productName = "GullyVerse";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gullyverse.prototype");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        }

        private static void CreateStage()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var geometry = new GameObject("Movement course").transform;
            var floor = StageMaterial("Stage floor", new Color(0.47f, 0.51f, 0.56f));
            var obstacles = StageMaterial("Course obstacles", new Color(0.61f, 0.34f, 0.21f));
            var neutral = StageMaterial("Inspection platform", new Color(0.67f, 0.65f, 0.60f));
            Block(geometry, "Flat movement area", new Vector3(0f, -0.15f, 0f), new Vector3(24f, 0.3f, 22f), floor);
            Block(geometry, "Inspection platform", new Vector3(0f, 0.025f, -3f), new Vector3(3.7f, 0.05f, 3.7f), neutral);
            Block(geometry, "Walkable ramp", new Vector3(-5f, 0.36f, 2.4f), new Vector3(2.2f, 0.2f, 3.6f), obstacles, -15f);
            Block(geometry, "Steep slope", new Vector3(-7.7f, 0.95f, 2.4f), new Vector3(2.2f, 0.18f, 3.2f), obstacles, -42f);
            for (int i = 0; i < 4; i++)
            {
                float height = 0.16f * (i + 1);
                Block(geometry, $"Stair {i + 1}", new Vector3(4f, height / 2, 1.6f + i * 0.44f),
                    new Vector3(2f, height, 0.45f), obstacles);
            }
            Block(geometry, "Stair landing", new Vector3(4f, 0.32f, 3.7f), new Vector3(2f, 0.64f, 1.13f), obstacles);
            Block(geometry, "Wall left", new Vector3(-0.95f, 1.18f, 5.8f), new Vector3(0.22f, 2.36f, 4.2f), obstacles);
            Block(geometry, "Wall right", new Vector3(0.95f, 1.18f, 5.8f), new Vector3(0.22f, 2.36f, 4.2f), obstacles);
            Block(geometry, "Low hurdle", new Vector3(4f, 0.22f, -1.9f), new Vector3(2.2f, 0.44f, 0.55f), obstacles);
            Block(geometry, "Low overhead", new Vector3(4f, 1.92f, 5.5f), new Vector3(2.2f, 0.25f, 0.85f), obstacles);

            var light = new GameObject("Neutral or warm key", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -34f, 0f);
            light.intensity = 1.15f;
            RenderSettings.sun = light;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.56f, 0.58f, 0.63f);

            var player = new GameObject("Player", typeof(CharacterController), typeof(CharacterInput),
                typeof(CharacterMotor), typeof(CharacterAnimation));
            player.layer = 2;
            player.transform.position = new Vector3(0f, 0.07f, -3f);
            var capsule = player.GetComponent<CharacterController>();
            capsule.height = 1.44f;
            capsule.center = Vector3.up * 0.72f;
            capsule.radius = 0.23f;
            capsule.stepOffset = 0.23f;
            capsule.slopeLimit = 36f;
            capsule.skinWidth = 0.026f;
            capsule.minMoveDistance = 0f;

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(ThirdPersonCamera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 1.8f, -6f), Quaternion.Euler(11f, 0f, 0f));
            var camera = cameraObject.GetComponent<Camera>();
            camera.nearClipPlane = 0.045f;
            camera.farClipPlane = 80f;
            camera.fieldOfView = 55f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.45f, 0.53f, 0.62f);
            var cameraRig = cameraObject.GetComponent<ThirdPersonCamera>();
            var input = player.GetComponent<CharacterInput>();
            cameraRig.SetTarget(player.transform, input);
            player.GetComponent<CharacterMotor>().SetView(cameraRig);

            var inspection = new GameObject("Inspection stage", typeof(InspectionStage), typeof(StagePerformance));
            inspection.GetComponent<InspectionStage>().Configure(cameraRig, input, light);
            if (!EditorSceneManager.SaveScene(scene, StagePath))
                throw new InvalidOperationException("Unity could not save the inspection scene.");
        }

        private static Material StageMaterial(string name, Color color)
        {
            string path = $"{SettingsPath}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("Unity could not load the URP Lit shader. Check the URP package import.");

            material = new Material(shader);
            material.color = color;
            material.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material, float slope = 0f)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(slope, 0f, 0f));
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            block.isStatic = true;
        }

        [MenuItem("GullyVerse/Phase 1A/Attach Selected Hero Setup")]
        private static void AttachSelectedHero()
        {
            if (!(Selection.activeObject is CharacterSetup setup))
                throw new InvalidOperationException("Select a Character and Animation Setup asset in the Project window.");
            setup.ValidateSetup();
            if (SceneManager.GetActiveScene().path != StagePath)
                throw new InvalidOperationException("Open the Character Inspection scene first.");

            var motor = UnityEngine.Object.FindFirstObjectByType<CharacterMotor>();
            var inspection = UnityEngine.Object.FindFirstObjectByType<InspectionStage>();
            if (motor == null || inspection == null)
                throw new InvalidOperationException("The scene needs a CharacterMotor and an InspectionStage.");
            if (motor.GetComponentInChildren<Animator>(true) != null)
                throw new InvalidOperationException("The player already has an Animator. Remove the old hero intentionally before attaching another.");

            var controller = setup.GenerateController(SettingsPath + "/HeroMovement.controller", motor);
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(setup.heroPrefab, motor.transform);
            Undo.RegisterCreatedObjectUndo(hero, "Attach hero");
            hero.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = hero.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            var animationDriver = motor.GetComponent<CharacterAnimation>();
            Undo.RecordObjects(new UnityEngine.Object[] { animationDriver, inspection }, "Assign hero references");
            animationDriver.SetAnimator(animator);
            inspection.SetHero(hero.transform);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        [MenuItem("GullyVerse/Phase 1A/Build Android Development APK")]
        public static void BuildAndroid()
        {
            bool previousBundleSetting = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                BuildInspectionPlayer(BuildTarget.Android, "Builds/Android/GullyVerse-Phase1A1.apk");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundleSetting;
            }
        }

        [MenuItem("GullyVerse/Phase 1A/Build Windows Development Player")]
        public static void BuildWindows()
        {
            BuildInspectionPlayer(BuildTarget.StandaloneWindows64, "Builds/Windows/Phase1A1/GullyVerse.exe");
        }

        private static void BuildInspectionPlayer(BuildTarget target, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StagePath) == null)
                throw new InvalidOperationException("Create the Character Inspection scene before building.");
            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Save scene changes before building.");
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException($"Switch the active build target to {target} before building.");

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { StagePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build for {target} ended with {report.summary.result}.");
            Debug.Log($"Built {path} ({new FileInfo(path).Length} bytes on disk).");
        }

        [MenuItem("GullyVerse/Phase 1A/Validate Included Motion Import")]
        public static void ValidateIncludedMotion()
        {
            var setup = ScriptableObject.CreateInstance<CharacterSetup>();
            try
            {
                setup.AssignIncludedMotion();
                setup.ValidateClips();
                Debug.Log("GullyVerse Phase 1A imported all nine Humanoid motion clips with the expected loop settings.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(setup);
            }
        }

        [MenuItem("GullyVerse/Phase 1A/Prepare Default Animation Assets")]
        public static void PrepareDefaultAnimationAssets()
        {
            if (Application.isBatchMode)
                PrepareStage();
            if (SceneManager.GetActiveScene().path != StagePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the inspection scene in Edit Mode before preparing animation assets.");

            const string setupPath = SettingsPath + "/HeroSetup.asset";
            var setup = AssetDatabase.LoadAssetAtPath<CharacterSetup>(setupPath);
            if (setup == null)
            {
                setup = ScriptableObject.CreateInstance<CharacterSetup>();
                try
                {
                    setup.AssignIncludedMotion();
                    setup.ValidateClips();
                    AssetDatabase.CreateAsset(setup, setupPath);
                }
                catch
                {
                    UnityEngine.Object.DestroyImmediate(setup);
                    throw;
                }
            }

            var motor = UnityEngine.Object.FindFirstObjectByType<CharacterMotor>();
            if (motor == null)
                throw new InvalidOperationException("The inspection scene needs a CharacterMotor.");
            const string controllerPath = SettingsPath + "/DefaultHumanoidMovement.controller";
            if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath) == null)
            {
                setup.ValidateClips();
                setup.GenerateController(controllerPath, motor);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"GullyVerse default animation setup: {setupPath}. Controller: {controllerPath}.");
        }

        [MenuItem("GullyVerse/Phase 1A/Export Inspection Course Preview")]
        public static void ExportCoursePreview()
        {
            if (Application.isBatchMode)
                PrepareStage();
            if (SceneManager.GetActiveScene().path != StagePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the inspection scene in Edit Mode before exporting its course preview.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("The course preview requires a graphics-enabled Unity session.");

            var camera = Camera.main;
            if (camera == null)
                throw new InvalidOperationException("The inspection scene needs a Main Camera.");
            const int width = 1280;
            const int height = 720;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previousTarget = RenderTexture.active;
            var priorPosition = camera.transform.position;
            var priorRotation = camera.transform.rotation;
            bool previousAsyncCompilation = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                var position = new Vector3(10.4f, 10.6f, -12.1f);
                camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(new Vector3(0f, 0f, 0.5f) - position));
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                pixels.Apply(false);
                Directory.CreateDirectory("Recordings");
                const string path = "Recordings/GullyVerse-Inspection-Course.png";
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                Debug.Log($"Saved Unity course preview to {Path.GetFullPath(path)}.");
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = previousAsyncCompilation;
                camera.transform.SetPositionAndRotation(priorPosition, priorRotation);
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(pixels);
            }
        }
    }
}
