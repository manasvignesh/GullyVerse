using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace GullyVerse.Editor
{
    [CreateAssetMenu(menuName = "GullyVerse/Character and Animation Setup")]
    public sealed class CharacterSetup : ScriptableObject
    {
        public GameObject heroPrefab;
        public AnimationClip idle;
        public AnimationClip walk;
        public AnimationClip run;
        public AnimationClip sprint;
        public AnimationClip jump;
        public AnimationClip airborne;
        public AnimationClip land;
        public AnimationClip wave;
        public AnimationClip interaction;
        [Min(0.1f)] public float walkClipMetersPerSecond = 1.45f;
        [Min(0.1f)] public float runClipMetersPerSecond = 3.35f;
        [Min(0.1f)] public float sprintClipMetersPerSecond = 5.1f;

        [ContextMenu("Assign Included Motion Clips")]
        internal void AssignIncludedMotion()
        {
            const string path = "Assets/GullyVerse/Animation/Quaternius/UAL1_Standard.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                throw new InvalidOperationException("The included Quaternius FBX has not imported.");

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var clips = importer.defaultClipAnimations;
            const string idleName = "Idle_Loop";
            const string walkName = "Walk_Loop";
            const string jogName = "Jog_Fwd_Loop";
            const string sprintName = "Sprint_Loop";
            const string startName = "Jump_Start";
            const string airName = "Jump_Loop";
            const string landName = "Jump_Land";
            const string interactionName = "Interact";
            var selected = Array.FindAll(clips, clip => ShortName(clip.name) is idleName or walkName or jogName
                or sprintName or startName or airName or landName or interactionName);
            if (selected.Length != 8)
                throw new InvalidOperationException($"Expected eight source takes, found {selected.Length}. Check the FBX Animations tab.");

            foreach (var clip in selected)
            {
                clip.name = ShortName(clip.name);
                clip.loopTime = clip.name.EndsWith("_Loop", StringComparison.Ordinal);
                clip.loopPose = clip.loopTime;
                clip.lockRootRotation = true;
                clip.lockRootPositionXZ = true;
                clip.lockRootHeightY = clip.name != startName && clip.name != airName && clip.name != landName;
            }
            importer.clipAnimations = selected;
            importer.SaveAndReimport();
            var imported = Array.ConvertAll(AssetDatabase.LoadAllAssetsAtPath(path), item => item as AnimationClip);
            Undo.RecordObject(this, "Assign included motion clips");
            idle = FindClip(imported, idleName);
            walk = FindClip(imported, walkName);
            run = FindClip(imported, jogName);
            sprint = FindClip(imported, sprintName);
            jump = FindClip(imported, startName);
            airborne = FindClip(imported, airName);
            land = FindClip(imported, landName);
            interaction = FindClip(imported, interactionName);
            if (wave == null)
                wave = ImportGreeting();
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
        }

        private static string ShortName(string name) => name.Substring(name.LastIndexOf('|') + 1);

        private static AnimationClip FindClip(AnimationClip[] clips, string name)
        {
            var found = Array.Find(clips, clip => clip != null && clip.name == name && clip.humanMotion);
            if (found == null)
                throw new InvalidOperationException($"Missing imported Humanoid clip {name}. Check the source Avatar mapping.");
            return found;
        }

        private static AnimationClip ImportGreeting()
        {
            const string path = "Assets/GullyVerse/Animation/GullyVerse_Wave.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
                return null;

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            var clips = importer.defaultClipAnimations;
            if (clips.Length != 1)
                throw new InvalidOperationException("The greeting FBX must contain one animation take.");
            clips[0].name = "GullyVerse_Wave";
            clips[0].loopTime = false;
            clips[0].lockRootRotation = true;
            clips[0].lockRootHeightY = true;
            clips[0].lockRootPositionXZ = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return FindClip(Array.ConvertAll(AssetDatabase.LoadAllAssetsAtPath(path), item => item as AnimationClip), "GullyVerse_Wave");
        }

        [ContextMenu("Report Hero Geometry and Textures")]
        private void ReportHeroGeometry()
        {
            if (heroPrefab == null)
                throw new InvalidOperationException("Assign the hero prefab before measuring geometry.");

            var meshes = new System.Collections.Generic.HashSet<Mesh>();
            var materials = new System.Collections.Generic.HashSet<Material>();
            var textures = new System.Collections.Generic.HashSet<Texture>();
            var report = new System.Text.StringBuilder($"Hero asset metrics — {heroPrefab.name}\n");
            foreach (var renderer in heroPrefab.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null && meshes.Add(mesh))
                {
                    long triangles = 0;
                    for (int index = 0; index < mesh.subMeshCount; index++)
                    {
                        if (mesh.GetTopology(index) == MeshTopology.Triangles)
                            triangles += mesh.GetIndexCount(index) / 3;
                    }
                    report.AppendLine($"{mesh.name}: {triangles:N0} triangles");
                }
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !materials.Add(material))
                        continue;
                    foreach (string property in material.GetTexturePropertyNames())
                    {
                        Texture texture = material.GetTexture(property);
                        if (texture != null && textures.Add(texture))
                            report.AppendLine($"{texture.name}: {texture.width} × {texture.height}");
                    }
                }
            }
            report.AppendLine($"{meshes.Count} unique meshes and {materials.Count} unique materials across all LODs.");
            Debug.Log(report.ToString());
        }

        internal void ValidateSetup()
        {
            if (heroPrefab == null)
                throw new InvalidOperationException("Assign an imported hero prefab.");
            var animator = heroPrefab.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                throw new InvalidOperationException("The hero prefab requires a valid Humanoid Avatar on its root Animator.");
            if (heroPrefab.GetComponentInChildren<SkinnedMeshRenderer>(true) == null)
                throw new InvalidOperationException("The hero prefab requires a skinned mesh.");
            if (heroPrefab.GetComponentInChildren<Collider>(true) != null || heroPrefab.GetComponentInChildren<Rigidbody>(true) != null)
                throw new InvalidOperationException("Use a visual-only hero prefab. The player object owns its collision and motor.");

            ValidateClips();
        }

        internal void ValidateClips()
        {
            AnimationClip[] clips = { idle, walk, run, sprint, jump, airborne, land, wave, interaction };
            foreach (var clip in clips)
            {
                if (clip == null || clip.legacy || !clip.humanMotion)
                    throw new InvalidOperationException("Assign all nine non-legacy Humanoid animation clips.");
            }
            if (!idle.isLooping || !walk.isLooping || !run.isLooping || !sprint.isLooping || !airborne.isLooping)
                throw new InvalidOperationException("Enable Loop Time for idle, walk, run, sprint and airborne.");
            if (jump.isLooping || land.isLooping || wave.isLooping || interaction.isLooping)
                throw new InvalidOperationException("Disable Loop Time for jump, land, wave and interaction.");
        }

        internal AnimatorController GenerateController(string path, CharacterMotor motor)
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(AssetDatabase.GenerateUniqueAssetPath(path));
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            foreach (string trigger in new[] { "Jump", "Land", "Wave", "Interact" })
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var locomotionTree);
            locomotionTree.blendType = BlendTreeType.Simple1D;
            locomotionTree.blendParameter = "Speed";
            locomotionTree.useAutomaticThresholds = false;
            locomotionTree.children = new[]
            {
                Child(idle, 0f, 1f),
                Child(walk, motor.WalkSpeed, motor.WalkSpeed / walkClipMetersPerSecond),
                Child(run, motor.RunSpeed, motor.RunSpeed / runClipMetersPerSecond),
                Child(sprint, motor.SprintSpeed, motor.SprintSpeed / sprintClipMetersPerSecond)
            };
            locomotion.iKOnFeet = true;
            machine.defaultState = locomotion;

            var jumpState = State(machine, "Jump", jump, false);
            var airState = State(machine, "Airborne", airborne, false);
            var landState = State(machine, "Land", land, true);
            var waveState = State(machine, "Wave", wave, true);
            var interactionState = State(machine, "Interact", interaction, true);
            AddTrigger(machine, jumpState, "Jump", 0.07f);
            AddTrigger(machine, landState, "Land", 0.08f);
            Exit(jumpState, airState, 0.72f, 0.08f);
            Exit(landState, locomotion, 0.75f, 0.13f);

            var falling = Transition(locomotion.AddTransition(airState), 0.12f);
            falling.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            var grounded = Transition(airState.AddTransition(locomotion), 0.12f);
            grounded.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            AddGesture(locomotion, waveState, airState, "Wave");
            AddGesture(locomotion, interactionState, airState, "Interact");
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static ChildMotion Child(AnimationClip clip, float threshold, float playback)
        {
            return new ChildMotion { motion = clip, threshold = threshold, timeScale = playback };
        }

        private static AnimatorState State(AnimatorStateMachine machine, string name, AnimationClip clip, bool feet)
        {
            var state = machine.AddState(name);
            state.motion = clip;
            state.iKOnFeet = feet;
            return state;
        }

        private static AnimatorStateTransition Transition(AnimatorStateTransition transition, float duration)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            return transition;
        }

        private static void Exit(AnimatorState from, AnimatorState to, float exitTime, float duration)
        {
            var transition = Transition(from.AddTransition(to), duration);
            transition.hasExitTime = true;
            transition.exitTime = exitTime;
        }

        private static void AddTrigger(AnimatorStateMachine machine, AnimatorState state, string parameter, float duration)
        {
            var transition = Transition(machine.AddAnyStateTransition(state), duration);
            transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.If, 0f, parameter);
        }

        private static void AddGesture(AnimatorState locomotion, AnimatorState gesture, AnimatorState airborneState, string trigger)
        {
            var enter = Transition(locomotion.AddTransition(gesture), 0.12f);
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");
            enter.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");

            var fall = Transition(gesture.AddTransition(airborneState), 0.09f);
            fall.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            var resume = Transition(gesture.AddTransition(locomotion), 0.12f);
            resume.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
            Exit(gesture, locomotion, 0.87f, 0.14f);
        }
    }
}
