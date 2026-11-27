using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lunex.Diagnostics
{
    public static class AL01AndroidBuild
    {
        private const string ScenePath = "Assets/Diagnostics/AL01.unity";
        private const string MobilePipelinePath = "Assets/Settings/Mobile_RPAsset.asset";

        public static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Start Unity with -buildTarget Android.");

            int quality = Array.IndexOf(QualitySettings.names, "Mobile");
            if (quality < 0 || !Array.Exists(QualitySettings.GetActiveQualityLevelsForPlatform("Android"), level => level == quality))
                throw new BuildFailedException("Enable the Mobile quality level for Android.");
            var pipeline = QualitySettings.GetRenderPipelineAssetAt(quality);
            if (AssetDatabase.GetAssetPath(pipeline) != MobilePipelinePath)
                throw new BuildFailedException("Mobile quality must use Mobile_RPAsset.");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.lunex.ashes.al01");
            EditorUserBuildSettings.buildAppBundle = false;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                new GameObject("AL-01 Diagnostic").AddComponent<AL01Diagnostic>();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new BuildFailedException($"Failed to save {ScenePath}.");
            }

            AssetDatabase.SaveAssets();
            string apk = Path.GetFullPath("Builds/AL-01/Lunex-AL-01.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            Debug.Log($"AL-01 target={EditorUserBuildSettings.activeBuildTarget} backend={PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)} architecture={PlayerSettings.Android.targetArchitectures} orientation={PlayerSettings.defaultInterfaceOrientation} portrait={PlayerSettings.allowedAutorotateToPortrait}/{PlayerSettings.allowedAutorotateToPortraitUpsideDown} landscape={PlayerSettings.allowedAutorotateToLandscapeLeft}/{PlayerSettings.allowedAutorotateToLandscapeRight} quality={QualitySettings.names[quality]} pipeline={AssetDatabase.GetAssetPath(pipeline)}");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"AL-01 build {report.summary.result}, errors: {report.summary.totalErrors}.");

            Debug.Log($"AL-01 build succeeded: {report.summary.outputPath} ({report.summary.totalSize} bytes)");
        }
    }
}
