using System.Collections.Generic;
using RadiationSandbox.Core;
using RadiationSandbox.Interaction;
using RadiationSandbox.Scenes;
using RadiationSandbox.Simulation;
using UnityEngine;

namespace RadiationSandbox.UI
{
    public sealed class SimulationFacade : MonoBehaviour, ISandboxControls
    {
        private RadiationSimulationWorld world;
        private ObjectSelectionController selection;
        private int currentPresetIndex;

        public IReadOnlyList<string> PresetNames => ScenarioFactory.PresetNames;
        public int CurrentPresetIndex => currentPresetIndex;
        public bool Paused => world != null && world.Paused;
        public float SimulationSpeed => world != null ? world.SimulationSpeed : 1f;
        public KernelStats KernelStats => world != null && world.Kernel != null ? world.Kernel.Stats : default;
        public int ObjectCount
        {
            get
            {
                if (world == null) return 0;
                int count = 0;
                for (int i = 0; i < world.Objects.Count; i++)
                    if (world.Objects[i] != null) count++;
                return count;
            }
        }
        public SourceSettings Source => world != null ? world.GetSource() : SourceSettings.Default;

        public SelectedObjectInfo SelectedObject
        {
            get
            {
                SimObject obj = selection != null ? selection.Selected : null;
                if (obj == null) return default;
                return new SelectedObjectInfo(true, obj.DisplayName, obj.PrimaryPropertyName, obj.PrimaryProperty, obj.PrimaryRange,
                    obj.SecondaryPropertyName, obj.SecondaryProperty, obj.SecondaryRange, obj.HasToggle, obj.ToggleName, obj.ToggleValue, obj.SizeMultiplier);
            }
        }

        public DosimeterGridInfo Grid
        {
            get
            {
                if (world == null || world.SceneRoot == null) return default;
                DosimeterGridController grid = world.SceneRoot.GetComponentInChildren<DosimeterGridController>();
                return grid == null ? default : new DosimeterGridInfo(true, grid.CountX, grid.CountZ, grid.Radius, grid.Spacing);
            }
        }

        public void Configure(RadiationSimulationWorld simulationWorld, ObjectSelectionController selectionController)
        {
            world = simulationWorld;
            selection = selectionController;
        }

        public void LoadPreset(int index)
        {
            currentPresetIndex = Mathf.Clamp(index, 0, ScenarioFactory.PresetNames.Length - 1);
            if (selection != null) selection.Select(null);
            world.ClearAndReset();
            world.CurrentPreset = ScenarioFactory.PresetNames[currentPresetIndex];
            ScenarioFactory.Build(world, currentPresetIndex);
            world.NotifyChanged();
        }

        public void ResetPreset() => LoadPreset(currentPresetIndex);
        public void SetPaused(bool value) => world.Paused = value;
        public void SetSimulationSpeed(float value) => world.SimulationSpeed = Mathf.Clamp(value, 0.1f, 4f);
        public void SetSource(SourceSettings settings) => world.SetSource(settings);

        public void SetSelectedPrimary(float value)
        {
            if (selection.Selected != null) selection.Selected.PrimaryProperty = value;
        }

        public void SetSelectedSecondary(float value)
        {
            if (selection.Selected != null) selection.Selected.SecondaryProperty = value;
        }

        public void SetSelectedToggle(bool value)
        {
            if (selection.Selected != null) selection.Selected.ToggleValue = value;
        }

        public void SetSelectedSize(float value)
        {
            if (selection.Selected != null) selection.Selected.SetSizeMultiplier(value);
        }

        public void ConfigureGrid(int countX, int countZ, float radius, float spacing)
        {
            DosimeterGridController grid = world.SceneRoot.GetComponentInChildren<DosimeterGridController>();
            if (grid != null)
                grid.Rebuild(countX, countZ, radius, spacing);
        }
    }
}
