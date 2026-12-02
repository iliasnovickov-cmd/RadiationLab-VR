using System.Collections;
using System.IO;
using RadiationSandbox.UI;
using UnityEngine;

namespace RadiationSandbox.Runtime
{
    public sealed class AutomatedCapture : MonoBehaviour
    {
        private SimulationFacade facade;
        private string outputDirectory;

        public void Configure(SimulationFacade simulationFacade, string directory)
        {
            facade = simulationFacade;
            outputDirectory = directory;
            Directory.CreateDirectory(outputDirectory);
            StartCoroutine(CaptureAll());
        }

        private IEnumerator CaptureAll()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            for (int i = 0; i < facade.PresetNames.Count; i++)
            {
                facade.LoadPreset(i);
                yield return new WaitForSecondsRealtime(3.5f);
                string path = Path.Combine(outputDirectory, $"scenario-{i + 1}.png");
                ScreenCapture.CaptureScreenshot(path, 1);
                Debug.Log("CAPTURE_OK " + path);
                yield return new WaitForSecondsRealtime(1.2f);
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit(0);
        }
    }
}
