#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RadiationSandbox.Editor
{
    public static class SandboxBuild
    {
        private const string ScenePath = "Assets/Scenes/RadiationLab.unity";

        [MenuItem("Radiation Sandbox/Create Main Scene")]
        public static void CreateMainScene()
        {
            EnsureRuntimeMaterials();
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject marker = new GameObject("Runtime bootstrap creates the complete sandbox");
            marker.SetActive(false);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Radiation Sandbox/Build Windows x64")]
        public static void BuildWindows()
        {
            CreateMainScene();
            PlayerSettings.companyName = "NTO 26-27 Team";
            PlayerSettings.productName = "Radiation Lab";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            string outputDirectory = Path.GetFullPath("Build/Windows");
            Directory.CreateDirectory(outputDirectory);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = Path.Combine(outputDirectory, "RadiationLab.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Windows build failed: " + report.summary.result);
            Debug.Log($"BUILD_OK size={report.summary.totalSize} bytes path={options.locationPathName}");
        }

        public static void PerformBuild() => BuildWindows();

        private static void EnsureRuntimeMaterials()
        {
            const string directory = "Assets/Resources/RuntimeMaterials";
            Directory.CreateDirectory(directory);
            CreateOrUpdateMaterial(directory + "/StandardTemplate.mat", Shader.Find("Standard"));
            CreateOrUpdateMaterial(directory + "/UnlitTemplate.mat", Shader.Find("Unlit/Color"));
            CreateOrUpdateMaterial(directory + "/ParticleTemplate.mat", AssetDatabase.LoadAssetAtPath<Shader>("Assets/RadiationSandbox/Shaders/Particle.shader"));
            CreateOrUpdateMaterial(directory + "/OutlineTemplate.mat", AssetDatabase.LoadAssetAtPath<Shader>("Assets/RadiationSandbox/Shaders/Outline.shader"));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void CreateOrUpdateMaterial(string path, Shader shader)
        {
            if (shader == null)
                throw new BuildFailedException("Required shader was not found for " + path);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }
        }
    }
}
#endif
