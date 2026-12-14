using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StreetRacer.Editor
{
    /// <summary>
    /// Creates the initial game scene and builds the Android APK for CI.
    /// </summary>
    public static class AndroidBuild
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string OutputPath = "Builds/StreetRacer.apk";
        private const string BootstrapTypeName = "StreetRacer.StreetRacerBootstrap";

        public static void BuildAndroid()
        {
            ConfigureAndroidPlayer();
            CreateBootstrapScene();

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
            {
                throw new InvalidOperationException(
                    "Android APK build failed. Result: " + summary.result +
                    "; errors: " + summary.totalErrors +
                    "; warnings: " + summary.totalWarnings +
                    ". See the Unity build log for details.");
            }

            Debug.Log("Android APK built successfully: " + OutputPath);
        }

        private static void ConfigureAndroidPlayer()
        {
            PlayerSettings.productName = "STREET RACER";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.amir.streetracer");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        }

        private static void CreateBootstrapScene()
        {
            Type bootstrapType = FindBootstrapType();
            if (bootstrapType == null)
            {
                throw new InvalidOperationException(
                    "Required runtime component '" + BootstrapTypeName + "' was not found. " +
                    "Add the StreetRacer.StreetRacerBootstrap MonoBehaviour before building.");
            }

            if (!typeof(Component).IsAssignableFrom(bootstrapType) || bootstrapType.IsAbstract)
            {
                throw new InvalidOperationException(
                    "Type '" + BootstrapTypeName + "' must be a concrete Unity Component.");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("STREET RACER");
            root.AddComponent(bootstrapType);

            string absoluteScenePath = Path.GetFullPath(ScenePath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException("Could not save generated bootstrap scene to " + ScenePath + ".");
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static Type FindBootstrapType()
        {
            Type type = Type.GetType(BootstrapTypeName + ", Assembly-CSharp");
            if (type != null)
            {
                return type;
            }

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                type = assembly.GetType(BootstrapTypeName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }
    }
}
