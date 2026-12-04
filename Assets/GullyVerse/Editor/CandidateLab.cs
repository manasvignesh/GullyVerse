using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GullyVerse.Experiments.Editor
{
    public static class CandidateLab
    {
        private const string Folder = "Assets/GullyVerse/Experiments/Phase1A2";
        private const string Stage = "Assets/GullyVerse/Scenes/CharacterInspection.unity";
        private const string Lab = Folder + "/AaravInspection.unity";
        private const string Mesh = Folder + "/Aarav_01.fbx";
        private const string Controller = "Assets/GullyVerse/Settings/DefaultHumanoidMovement.controller";

        [MenuItem("GullyVerse/Phase 1A/Build Aarav Experiment for Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64,
            "Builds/Windows/Phase1A2/GullyVerseLab.exe");

        public static void BuildAndroid() => Build(BuildTarget.Android,
            "Builds/Android/GullyVerse-Phase1A2-Experiment.apk");

        private static void Build(BuildTarget target, string player)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException($"Start Unity with build target {target}.");

            var importer = AssetImporter.GetAtPath(Mesh) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("Generate Aarav_01.fbx in Blender first.");
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();

            var avatar = AssetDatabase.LoadAllAssetsAtPath(Mesh).OfType<Avatar>()
                .SingleOrDefault(a => a.isValid && a.isHuman);
            if (avatar == null)
                throw new InvalidOperationException("Unity did not produce a valid Humanoid Avatar.");

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Lab) == null && !AssetDatabase.CopyAsset(Stage, Lab))
                throw new IOException("Could not copy the Phase 1A inspection stage.");
            EditorSceneManager.OpenScene(Stage);
            var motor = Object.FindFirstObjectByType<CharacterMotor>();
            var inspection = Object.FindFirstObjectByType<InspectionStage>();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Mesh);
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(model, motor.transform);
            hero.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = hero.GetComponent<Animator>() ?? hero.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Controller);
            if (animator.runtimeAnimatorController == null)
                throw new InvalidOperationException("The Phase 1A movement controller was not found.");

            int triangles = 0;
            foreach (var skin in hero.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.sharedMaterials = skin.sharedMaterials.Select(PrepareMaterial).ToArray();
                skin.updateWhenOffscreen = true;
                triangles += (int)Enumerable.Range(0, skin.sharedMesh.subMeshCount)
                    .Sum(i => (long)skin.sharedMesh.GetIndexCount(i) / 3);
            }
            ValidateBones(animator);
            var cameraRig = Object.FindFirstObjectByType<ThirdPersonCamera>();
            var visualTop = hero.GetComponentsInChildren<SkinnedMeshRenderer>().Max(r => r.bounds.max.y)
                - hero.transform.position.y;
            var cameraSettings = new SerializedObject(cameraRig);
            cameraSettings.FindProperty("faceHeight").floatValue = visualTop - 0.15f;
            cameraSettings.FindProperty("distance").floatValue = 2.4f;
            cameraSettings.ApplyModifiedPropertiesWithoutUndo();

            var fill = new GameObject("Character review fill", typeof(Light)).GetComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(1f, .94f, .88f);
            fill.intensity = .78f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(23f, 155f, 0f);

            motor.GetComponent<CharacterAnimation>().SetAnimator(animator);
            motor.gameObject.AddComponent<CandidateEvidence>();
            inspection.SetHero(hero.transform);
            if (!EditorSceneManager.SaveScene(motor.gameObject.scene, Lab, true))
                throw new IOException("Could not save the separate candidate inspection scene.");
            EditorSceneManager.OpenScene(Lab);
            AssetDatabase.SaveAssets();
            Debug.Log($"Aarav Unity import: Humanoid={avatar.isHuman}, valid={avatar.isValid}, triangles={triangles}, height={visualTop:F3} m.");

            Directory.CreateDirectory(Path.GetDirectoryName(player));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Lab },
                target = target,
                locationPathName = player,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Candidate build ended with {report.summary.result}.");
            Debug.Log($"GullyVerse candidate build succeeded: {player} ({report.summary.totalSize} bytes).");
        }

        private static void ValidateBones(Animator animator)
        {
            foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftLowerArm,
                         HumanBodyBones.RightLowerArm, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
                         HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                if (animator.GetBoneTransform(bone) == null)
                    throw new InvalidOperationException($"Humanoid bone {bone} is missing.");
            }
        }

        private static Material PrepareMaterial(Material source)
        {
            if (source == null)
                throw new InvalidOperationException("A character submesh has no material.");
            string name = source.name;
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", name switch
            {
                "Aarav_Skin" => new Color32(174, 108, 74, 255),
                "Aarav_Hair" => new Color32(40, 27, 24, 255),
                "Aarav_Denim" => new Color32(55, 72, 93, 255),
                "Aarav_Canvas" => new Color32(43, 52, 70, 255),
                "Aarav_Rubber" => new Color32(231, 219, 199, 255),
                "Aarav_Sclera" => new Color32(225, 218, 202, 255),
                "Aarav_Iris" => new Color32(65, 39, 26, 255),
                "Aarav_Pupil" => new Color32(20, 13, 12, 255),
                _ => Color.white
            });
            material.SetFloat("_Smoothness", 0.16f);
            if (name == "Aarav_StripedCotton")
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Aarav_Stripes.png"));
            if (name == "Aarav_Brows")
            {
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Aarav_Brows.png"));
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", .45f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}

