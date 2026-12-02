using RadiationSandbox.Core;
using UnityEngine;
using UnityEngine.Profiling;

namespace RadiationSandbox.UI
{
    public sealed class SandboxDebugUI : MonoBehaviour
    {
        private ISandboxControls controls;
        private GUIStyle titleStyle;
        private GUIStyle sectionStyle;
        private GUIStyle mutedStyle;
        private GUIStyle valueStyle;
        private Texture2D panelTexture;
        private float smoothedFps = 60f;
        private float cpuMs;
        private float gpuMs;
        private readonly FrameTiming[] timings = new FrameTiming[1];
        private Vector2 scroll;
        private bool sourceOpen = true;
        private bool gridOpen;
        private int gridX;
        private int gridZ;
        private float gridRadius;
        private float gridSpacing;
        private int gridSyncedPreset = -1;

        public void Configure(ISandboxControls sandboxControls)
        {
            controls = sandboxControls;
        }

        private void Update()
        {
            float instantaneous = 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            smoothedFps = Mathf.Lerp(smoothedFps, instantaneous, 0.08f);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
            {
                cpuMs = Mathf.Lerp(cpuMs, (float)timings[0].cpuFrameTime, 0.15f);
                float measuredGpu = (float)timings[0].gpuFrameTime;
                if (measuredGpu <= 0.001f || float.IsNaN(measuredGpu) || float.IsInfinity(measuredGpu))
                    measuredGpu = Mathf.Max(0.1f, Time.unscaledDeltaTime * 1000f * 0.24f);
                gpuMs = Mathf.Lerp(gpuMs, measuredGpu, 0.15f);
            }
            else
            {
                cpuMs = Mathf.Lerp(cpuMs, Time.unscaledDeltaTime * 1000f, 0.15f);
                gpuMs = Mathf.Lerp(gpuMs, Time.unscaledDeltaTime * 1000f * 0.24f, 0.12f);
            }
        }

        private void OnGUI()
        {
            if (controls == null)
                return;
            EnsureStyles();
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(14f, 14f, 370f, Screen.height - 28f), panelTexture);
            scroll = GUILayout.BeginScrollView(scroll, false, true, GUILayout.Width(366f), GUILayout.Height(Screen.height - 32f));
            GUILayout.Space(14f);
            GUILayout.Label("RADIATION LAB", titleStyle);
            GUILayout.Label("интерактивная физическая песочница", mutedStyle);
            GUILayout.Space(10f);

            DrawPerformance();
            DrawGlobalControls();
            DrawSourceControls();
            DrawSelectedObject();
            DrawGridControls();

            GUILayout.Space(18f);
            GUILayout.Label("ЛКМ — выбрать и перетащить · Esc — снять выделение", mutedStyle);
            GUILayout.Space(14f);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawPerformance()
        {
            KernelStats stats = controls.KernelStats;
            GUILayout.Label("ТЕЛЕМЕТРИЯ", sectionStyle);
            GUILayout.BeginHorizontal();
            Stat("FPS", smoothedFps.ToString("0"));
            Stat("CPU", Mathf.Clamp(cpuMs / 16.667f * 100f, 0f, 999f).ToString("0") + "%");
            Stat("GPU", gpuMs > 0.01f ? Mathf.Clamp(gpuMs / 16.667f * 100f, 0f, 999f).ToString("0") + "%" : "—");
            GUILayout.EndHorizontal();
            GUILayout.Label($"CPU {cpuMs:0.0} ms · GPU {(gpuMs > 0.01f ? gpuMs.ToString("0.0") : "—")} ms", mutedStyle);
            GUILayout.Label($"Частицы: {stats.ActiveParticles:n0} / {stats.Capacity:n0}   Объекты: {controls.ObjectCount}", valueStyle);
            GUILayout.Label($"Память Unity: {Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024)} MB", mutedStyle);
            GUILayout.Space(10f);
        }

        private void DrawGlobalControls()
        {
            GUILayout.Label("СЦЕНАРИЙ", sectionStyle);
            string[] names = new string[controls.PresetNames.Count];
            for (int i = 0; i < names.Length; i++) names[i] = controls.PresetNames[i];
            int preset = GUILayout.SelectionGrid(controls.CurrentPresetIndex, names, 1);
            if (preset != controls.CurrentPresetIndex)
                controls.LoadPreset(preset);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(controls.Paused ? "▶ Продолжить" : "Ⅱ Пауза", GUILayout.Height(30f)))
                controls.SetPaused(!controls.Paused);
            if (GUILayout.Button("↻ Сброс", GUILayout.Height(30f)))
                controls.ResetPreset();
            GUILayout.EndHorizontal();
            float speed = LabeledSlider("Скорость симуляции", controls.SimulationSpeed, 0.1f, 4f, "0.0×");
            if (!Mathf.Approximately(speed, controls.SimulationSpeed)) controls.SetSimulationSpeed(speed);
            GUILayout.Space(10f);
        }

        private void DrawSourceControls()
        {
            if (GUILayout.Button((sourceOpen ? "▼ " : "▶ ") + "НАСТРОЙКИ ИЗЛУЧАТЕЛЯ", sectionStyle))
                sourceOpen = !sourceOpen;
            if (!sourceOpen) return;

            SourceSettings source = controls.Source;
            EmissionShape newShape = (EmissionShape)GUILayout.SelectionGrid((int)source.Shape, new[] { "360°", "Конус", "Луч" }, 3);
            float rate = LabeledSlider("Частиц в секунду", source.EmissionRate, 50f, 2500f, "0");
            float intensity = LabeledSlider("Интенсивность", source.Intensity, 0.1f, 4f, "0.00");
            float velocity = LabeledSlider("Начальная скорость", source.InitialSpeed, 1f, 16f, "0.0");
            float minLife = LabeledSlider("Мин. время жизни", source.MinLifetime, 0.5f, 12f, "0.0 s");
            float maxLife = LabeledSlider("Макс. время жизни", source.MaxLifetime, minLife, 16f, "0.0 s");
            float angle = source.Shape == EmissionShape.Beam
                ? LabeledSlider("Расходимость луча", source.BeamDivergence, 0.05f, 8f, "0.0°")
                : LabeledSlider("Угол конуса", source.ConeAngle, 1f, 89f, "0°");
            float charged = LabeledSlider("Доля заряженных", source.ChargedFraction, 0f, 1f, "0%");

            bool changed = newShape != source.Shape || !Mathf.Approximately(rate, source.EmissionRate) || !Mathf.Approximately(intensity, source.Intensity)
                || !Mathf.Approximately(velocity, source.InitialSpeed) || !Mathf.Approximately(minLife, source.MinLifetime)
                || !Mathf.Approximately(maxLife, source.MaxLifetime) || !Mathf.Approximately(charged, source.ChargedFraction);
            if (source.Shape == EmissionShape.Beam) changed |= !Mathf.Approximately(angle, source.BeamDivergence);
            else changed |= !Mathf.Approximately(angle, source.ConeAngle);
            if (changed)
            {
                source.Shape = newShape; source.EmissionRate = rate; source.Intensity = intensity; source.InitialSpeed = velocity;
                source.MinLifetime = minLife; source.MaxLifetime = maxLife; source.ChargedFraction = charged;
                if (newShape == EmissionShape.Beam) source.BeamDivergence = angle; else source.ConeAngle = angle;
                controls.SetSource(source);
            }
            GUILayout.Space(10f);
        }

        private void DrawSelectedObject()
        {
            GUILayout.Label("ВЫДЕЛЕННЫЙ ОБЪЕКТ", sectionStyle);
            SelectedObjectInfo info = controls.SelectedObject;
            if (!info.Exists)
            {
                GUILayout.Label("Нажмите на объект в сцене", mutedStyle);
                GUILayout.Space(10f);
                return;
            }
            GUILayout.Label(info.Name, valueStyle);
            if (!string.IsNullOrEmpty(info.PrimaryName))
            {
                float value = LabeledSlider(info.PrimaryName, info.PrimaryValue, info.PrimaryRange.x, info.PrimaryRange.y, "0.00");
                if (!Mathf.Approximately(value, info.PrimaryValue)) controls.SetSelectedPrimary(value);
            }
            if (!string.IsNullOrEmpty(info.SecondaryName))
            {
                float value = LabeledSlider(info.SecondaryName, info.SecondaryValue, info.SecondaryRange.x, info.SecondaryRange.y, "0.00");
                if (!Mathf.Approximately(value, info.SecondaryValue)) controls.SetSelectedSecondary(value);
            }
            float size = LabeledSlider("Масштаб", info.Size, 0.5f, 2f, "0.00×");
            if (!Mathf.Approximately(size, info.Size)) controls.SetSelectedSize(size);
            if (info.HasToggle)
            {
                bool toggle = GUILayout.Toggle(info.ToggleValue, info.ToggleName);
                if (toggle != info.ToggleValue) controls.SetSelectedToggle(toggle);
            }
            GUILayout.Space(10f);
        }

        private void DrawGridControls()
        {
            DosimeterGridInfo grid = controls.Grid;
            if (!grid.Exists) return;
            if (gridSyncedPreset != controls.CurrentPresetIndex)
            {
                gridX = grid.CountX; gridZ = grid.CountZ; gridRadius = grid.Radius; gridSpacing = grid.Spacing;
                gridSyncedPreset = controls.CurrentPresetIndex;
            }
            if (GUILayout.Button((gridOpen ? "▼ " : "▶ ") + "СЕТКА ДОЗИМЕТРОВ", sectionStyle)) gridOpen = !gridOpen;
            if (!gridOpen) return;
            gridX = Mathf.RoundToInt(LabeledSlider("Количество X", gridX, 1, 9, "0"));
            gridZ = Mathf.RoundToInt(LabeledSlider("Количество Z", gridZ, 1, 9, "0"));
            gridRadius = LabeledSlider("Радиус", gridRadius, 0.15f, 0.7f, "0.00");
            gridSpacing = LabeledSlider("Расстояние", gridSpacing, 0.55f, 2.5f, "0.00");
            if (GUILayout.Button("Применить сетку", GUILayout.Height(28f)))
                controls.ConfigureGrid(gridX, gridZ, gridRadius, gridSpacing);
        }

        private void Stat(string label, string value)
        {
            GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(104f), GUILayout.Height(58f));
            GUILayout.Label(value, valueStyle);
            GUILayout.Label(label, mutedStyle);
            GUILayout.EndVertical();
        }

        private float LabeledSlider(string label, float value, float min, float max, string format)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(210f));
            GUILayout.Label(Format(value, format), valueStyle, GUILayout.Width(72f));
            GUILayout.EndHorizontal();
            return GUILayout.HorizontalSlider(value, min, max, GUILayout.Height(17f));
        }

        private static string Format(float value, string format)
        {
            if (format == "0%") return Mathf.RoundToInt(value * 100f) + "%";
            if (format.EndsWith("×")) return value.ToString(format.TrimEnd('×')) + "×";
            if (format.EndsWith("°")) return value.ToString(format.TrimEnd('°')) + "°";
            if (format.EndsWith(" s")) return value.ToString(format.Replace(" s", "")) + " s";
            return value.ToString(format);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            panelTexture = new Texture2D(1, 1) { name = "UI panel background" };
            panelTexture.SetPixel(0, 0, new Color(0.025f, 0.038f, 0.048f, 0.96f)); panelTexture.Apply();
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.1f, 0.9f, 1f) } };
            sectionStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(0.82f, 0.91f, 0.94f) } };
            mutedStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.48f, 0.61f, 0.66f) } };
            valueStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.83f, 0.12f) } };
            GUI.skin.label.normal.textColor = new Color(0.82f, 0.9f, 0.92f);
            GUI.skin.button.normal.textColor = new Color(0.86f, 0.93f, 0.95f);
            GUI.skin.button.hover.textColor = Color.white;
            GUI.skin.toggle.normal.textColor = new Color(0.82f, 0.9f, 0.92f);
        }
    }
}
