using System.Collections.Generic;
using RadiationSandbox.Core;
using UnityEngine;

namespace RadiationSandbox.UI
{
    public readonly struct SelectedObjectInfo
    {
        public readonly bool Exists;
        public readonly string Name;
        public readonly string PrimaryName;
        public readonly float PrimaryValue;
        public readonly Vector2 PrimaryRange;
        public readonly string SecondaryName;
        public readonly float SecondaryValue;
        public readonly Vector2 SecondaryRange;
        public readonly bool HasToggle;
        public readonly string ToggleName;
        public readonly bool ToggleValue;
        public readonly float Size;

        public SelectedObjectInfo(bool exists, string name, string primaryName, float primaryValue, Vector2 primaryRange,
            string secondaryName, float secondaryValue, Vector2 secondaryRange, bool hasToggle, string toggleName, bool toggleValue, float size)
        {
            Exists = exists; Name = name; PrimaryName = primaryName; PrimaryValue = primaryValue; PrimaryRange = primaryRange;
            SecondaryName = secondaryName; SecondaryValue = secondaryValue; SecondaryRange = secondaryRange;
            HasToggle = hasToggle; ToggleName = toggleName; ToggleValue = toggleValue; Size = size;
        }
    }

    public readonly struct DosimeterGridInfo
    {
        public readonly bool Exists;
        public readonly int CountX;
        public readonly int CountZ;
        public readonly float Radius;
        public readonly float Spacing;

        public DosimeterGridInfo(bool exists, int countX, int countZ, float radius, float spacing)
        {
            Exists = exists; CountX = countX; CountZ = countZ; Radius = radius; Spacing = spacing;
        }
    }

    public interface ISandboxControls
    {
        IReadOnlyList<string> PresetNames { get; }
        int CurrentPresetIndex { get; }
        bool Paused { get; }
        float SimulationSpeed { get; }
        KernelStats KernelStats { get; }
        int ObjectCount { get; }
        SourceSettings Source { get; }
        SelectedObjectInfo SelectedObject { get; }
        DosimeterGridInfo Grid { get; }

        void LoadPreset(int index);
        void ResetPreset();
        void SetPaused(bool value);
        void SetSimulationSpeed(float value);
        void SetSource(SourceSettings settings);
        void SetSelectedPrimary(float value);
        void SetSelectedSecondary(float value);
        void SetSelectedToggle(bool value);
        void SetSelectedSize(float value);
        void ConfigureGrid(int countX, int countZ, float radius, float spacing);
    }
}
