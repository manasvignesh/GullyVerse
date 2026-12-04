using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace GullyVerse.Experiments.Editor
{
    public static class RefinementLab
    {
        private const string Folder = "Assets/GullyVerse/Experiments/Phase1A3";
        private const string Baseline = "Assets/GullyVerse/Experiments/Phase1A2/AaravInspection.unity";
        private const string Scene = Folder + "/AaravPresentation.unity";
        private const string Model = Folder + "/Aarav_03.fbx";
        private const string Motion = "Assets/GullyVerse/Settings/DefaultHumanoidMovement.controller";

        [MenuItem("GullyVerse/Phase 1A/Build Aarav Presentation for Windows")]
        public static void BuildWindows()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                throw new InvalidOperationException("Switch to Windows before building the presentation.");
            Prepare();
            const string player = "Builds/Windows/Phase1A3/GullyVerseAarav.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(player));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = player,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Aarav build ended with {report.summary.result}.");
            Debug.Log($"Aarav presentation built successfully: {player}, {report.summary.totalSize} bytes.");
        }

        private static void Prepare()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().Single(a => a.isValid && a.isHuman);

            EditorSceneManager.OpenScene(Baseline);
            var motor = Object.FindFirstObjectByType<CharacterMotor>();
            Object.DestroyImmediate(motor.GetComponent<CandidateEvidence>());
            var original = motor.GetComponentInChildren<Animator>();
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), motor.transform);
            hero.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = hero.GetComponent<Animator>() ?? hero.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = PrepareMotion();
            animator.applyRootMotion = false;
            hero.AddComponent<AaravLanding>();
            hero.AddComponent<AaravWristClearance>();

            Material material = Atlas();
            var skins = hero.GetComponentsInChildren<SkinnedMeshRenderer>();
            var levels = new[] { .35f, .15f, .055f };
            LOD[] lods = new LOD[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                var skin = skins.Single(r => r.name.EndsWith($"LOD{i}", StringComparison.Ordinal));
                skin.sharedMaterial = material;
                lods[i] = new LOD(levels[i], new Renderer[] { skin });
                Debug.Log($"Aarav LOD{i}: {skin.sharedMesh.GetIndexCount(0) / 3} triangles, {skin.sharedMesh.subMeshCount} submesh.");
            }
            var group = hero.GetComponent<LODGroup>() ?? hero.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(lods);
            group.RecalculateBounds();

            var stage = Object.FindFirstObjectByType<InspectionStage>();
            var camera = Object.FindFirstObjectByType<ThirdPersonCamera>();
            var cameraSettings = new SerializedObject(camera);
            cameraSettings.FindProperty("faceHeight").floatValue = 1.35f;
            cameraSettings.FindProperty("distance").floatValue = 2.75f;
            cameraSettings.FindProperty("pivotHeight").floatValue = .95f;
            cameraSettings.FindProperty("pitch").floatValue = 16f;
            cameraSettings.ApplyModifiedPropertiesWithoutUndo();

            Camera lens = camera.GetComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            lens.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            AddGrading();

            var review = motor.gameObject.AddComponent<AaravReview>();
            review.baseline = original;
            review.refined = animator;
            review.key = GameObject.Find("Neutral or warm key").GetComponent<Light>();
            review.key.shadows = LightShadows.Soft;
            review.key.shadowBias = .20f;
            review.key.shadowNormalBias = .25f;
            review.fill = GameObject.Find("Character review fill").GetComponent<Light>();
            review.rim = new GameObject("Sunlit rim", typeof(Light)).GetComponent<Light>();
            review.rim.type = LightType.Directional;
            review.rim.shadows = LightShadows.None;
            review.rim.transform.rotation = Quaternion.Euler(29f, -28f, 0f);
            ColourFloor();
            motor.GetComponent<CharacterAnimation>().SetAnimator(animator);
            stage.SetHero(hero.transform);
            original.gameObject.SetActive(false);
            if (!EditorSceneManager.SaveScene(motor.gameObject.scene, Scene, true))
                throw new IOException("Unable to save the Aarav presentation scene.");
            EditorSceneManager.OpenScene(Scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Aarav validated as Humanoid and linked to the Phase 1A movement course.");
        }

        private static Material Atlas()
        {
            var mask = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Aarav_Surface.png");
            mask.sRGBTexture = false;
            mask.alphaSource = TextureImporterAlphaSource.FromInput;
            mask.SaveAndReimport();
            string path = Folder + "/AaravSurface.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Aarav_Atlas.png"));
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Aarav_Surface.png");
            material.SetTexture("_MetallicGlossMap", map);
            material.SetTexture("_OcclusionMap", map);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", .90f);
            material.SetFloat("_OcclusionStrength", .82f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static AnimatorController PrepareMotion()
        {
            string path = Folder + "/AaravMovement.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) == null && !AssetDatabase.CopyAsset(Motion, path))
                throw new IOException("Unable to copy the Phase 1A motion controller.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;
            var machine = layers[0].stateMachine;
            var landing = machine.states.Single(s => s.state.name == "Land").state;
            landing.speed = 1.34f;
            foreach (var departure in landing.transitions.Where(t => t.destinationState?.name == "Locomotion"))
            {
                departure.exitTime = .76f;
                departure.duration = .085f;
                EditorUtility.SetDirty(departure);
            }
            EditorUtility.SetDirty(landing);
            var transitions = machine.anyStateTransitions.Concat(machine.states.SelectMany(s => s.state.transitions));
            foreach (var transition in transitions)
            {
                if (transition.destinationState?.name == "Land" && transition.conditions.Any(c => c.parameter == "Land"))
                {
                    transition.hasExitTime = false;
                    transition.hasFixedDuration = true;
                    transition.duration = .04f;
                    transition.offset = .10f;
                    EditorUtility.SetDirty(transition);
                }
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddGrading()
        {
            string path = Folder + "/AaravGrading.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.Neutral);
                AssetDatabase.AddObjectToAsset(tone, profile);
                var grade = profile.Add<ColorAdjustments>(true);
                grade.contrast.Override(3f);
                grade.saturation.Override(4f);
                grade.postExposure.Override(.02f);
                AssetDatabase.AddObjectToAsset(grade, profile);
                EditorUtility.SetDirty(profile);
            }
            var volume = new GameObject("Subtle outdoor grade", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void ColourFloor()
        {
            string path = Folder + "/CourtyardFloor.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", new Color(.70f, .63f, .49f));
                material.SetFloat("_Smoothness", .11f);
                AssetDatabase.CreateAsset(material, path);
            }
            GameObject.Find("Flat movement area").GetComponent<MeshRenderer>().sharedMaterial = material;
            GameObject.Find("Inspection platform").GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}


