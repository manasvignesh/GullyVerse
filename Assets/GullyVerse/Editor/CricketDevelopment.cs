using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GullyVerse.Editor
{
    public static class CricketDevelopment
    {
        private const string NeemGali = "Assets/GullyVerse/Scenes/NeemGali.unity";

        [MenuItem("GullyVerse/Phase 1C/Build Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Phase1C/GullyVerse.exe");

        [MenuItem("GullyVerse/Phase 1C/Build Android APK")]
        public static void BuildAndroid() => BuildAndroid("Builds/Android/GullyVerse-Phase1C.apk",false);

        [MenuItem("GullyVerse/Phase 1D/Build Windows")]
        public static void BuildStreetWindows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Phase1D/GullyVerse.exe");

        [MenuItem("GullyVerse/Phase 1D/Build Android APK")]
        public static void BuildStreetAndroid() => BuildAndroid("Builds/Android/GullyVerse-Phase1D.apk",true);

        [MenuItem("GullyVerse/Phase 1E/Build Windows")]
        public static void BuildLanWindows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Phase1E/GullyVerse.exe");

        [MenuItem("GullyVerse/Phase 1E/Build Validation Windows")]
        public static void BuildLanValidationWindows() => Build(BuildTarget.StandaloneWindows64,"Builds/Windows/Phase1E-Validation/GullyVerse.exe");

        [MenuItem("GullyVerse/Phase 1E/Build Android APK")]
        public static void BuildLanAndroid() => BuildLanApk("Builds/Android/GullyVerse-Phase1E.apk");

        [MenuItem("GullyVerse/Phase 1E/Build Validation Android APK")]
        public static void BuildLanValidationAndroid() => BuildLanApk("Builds/Android/GullyVerse-Phase1E-Validation.apk");

        private static void BuildLanApk(string path)
        {
            bool previous = PlayerSettings.Android.forceInternetPermission;
            try
            {
                PlayerSettings.Android.forceInternetPermission = true;
                BuildAndroid(path,true);
            }
            finally { PlayerSettings.Android.forceInternetPermission = previous; }
        }

        private static void BuildAndroid(string output,bool street)
        {
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool strip = PlayerSettings.stripEngineCode;
            var mode = PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.Android);
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                string[] arguments = Environment.GetCommandLineArgs();
                if (street)
                    PlayerSettings.stripEngineCode = true;
                else if (Array.IndexOf(arguments,"-cricketUnstrippedDev") >= 0)
                    PlayerSettings.stripEngineCode = false;
                else if (Array.IndexOf(arguments,"-cricketProbeEngineStrip") >= 0)
                    PlayerSettings.stripEngineCode = true;
                PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android,Il2CppCodeGeneration.OptimizeSize);
                Build(BuildTarget.Android,output);
            }
            finally
            {
                PlayerSettings.stripEngineCode = strip;
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android,mode);
            }
        }

        private static void Build(BuildTarget target, string path)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException($"Switch the active project build target to {target}.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] {NeemGali}, target = target, locationPathName = path, options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Cricket build for {target} failed.");
            Debug.Log($"Cricket {target} build succeeded: {path}");
        }
    }
}
