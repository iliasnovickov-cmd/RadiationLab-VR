using RadiationSandbox.Interaction;
using RadiationSandbox.Rendering;
using RadiationSandbox.Simulation;
using RadiationSandbox.UI;
using System;
using System.IO;
using UnityEngine;

namespace RadiationSandbox.Runtime
{
    public static class SandboxBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (UnityEngine.Object.FindFirstObjectByType<RadiationSimulationWorld>() != null)
                return;

            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            CreateEnvironment();

            GameObject app = new GameObject("Radiation Sandbox Application");
            RadiationSimulationWorld world = app.AddComponent<RadiationSimulationWorld>();
            app.AddComponent<InstancedParticleRenderer>();
            ObjectSelectionController selection = app.AddComponent<ObjectSelectionController>();
            SimulationFacade facade = app.AddComponent<SimulationFacade>();
            facade.Configure(world, selection);
            SandboxDebugUI ui = app.AddComponent<SandboxDebugUI>();
            ui.Configure(facade);
            facade.LoadPreset(0);

            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; i++)
            {
                if (arguments[i] != "-captureAll")
                    continue;
                string directory = i + 1 < arguments.Length
                    ? arguments[i + 1]
                    : Path.Combine(Application.dataPath, "..", "Captures");
                AutomatedCapture capture = app.AddComponent<AutomatedCapture>();
                capture.Configure(facade, Path.GetFullPath(directory));
                break;
            }
        }

        private static void CreateEnvironment()
        {
            GameObject cameraObject = new GameObject("Static Laboratory Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.021f, 0.028f);
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 120f;
            camera.allowHDR = true;
            cameraObject.transform.position = new Vector3(15f, 12f, -18f);
            cameraObject.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 2.2f, 0f) - cameraObject.transform.position, Vector3.up);

            GameObject key = new GameObject("Laboratory Key Light");
            Light keyLight = key.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.73f, 0.88f, 1f);
            keyLight.intensity = 1.15f;
            keyLight.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            GameObject fill = new GameObject("Warm Fill Light");
            Light fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = new Color(1f, 0.32f, 0.1f);
            fillLight.intensity = 4.5f;
            fillLight.range = 18f;
            fill.transform.position = new Vector3(-5f, 7f, -5f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.25f, 0.29f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.1f, 0.12f);
            RenderSettings.ambientGroundColor = new Color(0.025f, 0.03f, 0.035f);
        }
    }
}
