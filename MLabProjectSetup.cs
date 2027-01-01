using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MLab.Editor
{
    public static class MLabProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/MLabArena.unity";
        private const string RuntimeMaterialPath =
            "Assets/Resources/MLab/RuntimeMaterial.mat";

        [MenuItem("M Lab/Create Stage 1 Arena")]
        public static void CreateStageOneProject()
        {
            PlayerSettings.companyName = "M Lab";
            PlayerSettings.productName = "M Lab";
            PlayerSettings.applicationIdentifier = "com.mlab.mobiletrainer";
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetApplicationIdentifier(
                NamedBuildTarget.Android,
                "com.mlab.mobiletrainer"
            );
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP
            );
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            EnsureRuntimeMaterial();
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            var bootstrap = new GameObject("MLab Stage 1 Bootstrap");
            bootstrap.AddComponent<MLabSceneBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log(
                "M Lab Stage 1 scene created at Assets/Scenes/MLabArena.unity."
            );
        }

        public static void BuildStageOneAndroid()
        {
            var outputPath = "Builds/Android/MLab-Stage1.apk";
            Directory.CreateDirectory("Builds/Android");
            EnsureRuntimeMaterial();
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP
            );
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            var report = BuildPipeline.BuildPlayer(
                new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                }
            );
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"Android build failed: {report.summary.result}"
                );
            }

            Debug.Log(
                $"M Lab Stage 1 APK built at {outputPath} "
                    + $"({report.summary.totalSize} bytes)."
            );
        }

        private static void EnsureRuntimeMaterial()
        {
            if (
                AssetDatabase.LoadAssetAtPath<Material>(RuntimeMaterialPath)
                != null
            )
            {
                return;
            }

            var shader = Shader.Find("Standard");
            if (shader == null)
            {
                throw new BuildFailedException(
                    "Could not find the built-in Standard shader."
                );
            }

            Directory.CreateDirectory("Assets/Resources/MLab");
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, RuntimeMaterialPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
    }
}
