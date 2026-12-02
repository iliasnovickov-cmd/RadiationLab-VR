using RadiationSandbox.Core;
using RadiationSandbox.Rendering;
using RadiationSandbox.Simulation;
using UnityEngine;

namespace RadiationSandbox.Scenes
{
    public static class ScenarioFactory
    {
        public static readonly string[] PresetNames =
        {
            "1. Затухание в бетоне",
            "2. Зеркало и магниты",
            "3. Вторичная эмиссия"
        };

        private static Material darkMetal;
        private static Material lightMetal;
        private static Material concrete;
        private static Material mirror;
        private static Material cyanGlow;
        private static Material orangeGlow;
        private static Material graphite;
        private static Material gas;
        private static Material floorMaterial;

        public static void Build(RadiationSimulationWorld world, int presetIndex)
        {
            EnsureMaterials();
            CreateFloor(world.SceneRoot);
            switch (Mathf.Clamp(presetIndex, 0, PresetNames.Length - 1))
            {
                case 1: BuildMirrorScenario(world); break;
                case 2: BuildSecondaryEmissionScenario(world); break;
                default: BuildConcreteScenario(world); break;
            }
        }

        private static void BuildConcreteScenario(RadiationSimulationWorld world)
        {
            SourceSettings source = SourceSettings.Default;
            source.Position = new Vector3(-8.05f, 2.2f, 0f);
            source.Direction = Vector3.right;
            source.Shape = EmissionShape.Cone;
            source.ConeAngle = 15f;
            source.EmissionRate = 1050f;
            source.Intensity = 1.25f;
            source.InitialSpeed = 8.5f;
            world.SetSource(source);
            CreateSource(world, new Vector3(-9f, 2.2f, 0f), Vector3.right);

            float[] xs = { -2.2f, 1.0f, 4.3f };
            float[] thickness = { 0.35f, 0.8f, 1.45f };
            float[] density = { 1.5f, 2.3f, 3.1f };
            for (int i = 0; i < xs.Length; i++)
                CreateAttenuatingBarrier(world, new Vector3(xs[i], 2f, 0f), new Vector3(1f, 3.6f, 5.2f), thickness[i], density[i], "Бетон " + (i + 1));

            DosimeterGridController grid = CreateGrid(world, new Vector3(6.7f, 0f, 0f), 3, 5, 0.32f, 1.05f);
            grid.name = "Дозиметры после экранов";
            CreateLabelBoard(world.SceneRoot, new Vector3(-0.5f, 0.25f, -4.7f), new Vector3(8.5f, 0.16f, 0.7f));
        }

        private static void BuildMirrorScenario(RadiationSimulationWorld world)
        {
            Vector3 sourceBase = new Vector3(-8.5f, 2.3f, -3.8f);
            Vector3 mirrorPoint = new Vector3(-2f, 2.3f, -0.6f);
            Vector3 targetPoint = new Vector3(5.0f, 2.3f, 2.1f);
            Vector3 incoming = (mirrorPoint - (sourceBase + Vector3.right * 0.95f)).normalized;
            Vector3 outgoing = (targetPoint - mirrorPoint).normalized;

            SourceSettings source = SourceSettings.Default;
            source.Position = sourceBase + incoming * 0.95f;
            source.Direction = incoming;
            source.Shape = EmissionShape.Beam;
            source.BeamDivergence = 1.1f;
            source.EmissionRate = 850f;
            source.Intensity = 1.2f;
            source.InitialSpeed = 7.5f;
            world.SetSource(source);
            CreateSource(world, sourceBase, incoming);

            Vector3 mirrorNormal = (incoming - outgoing).normalized;
            CreateMirror(world, mirrorPoint, mirrorNormal, new Vector3(0.18f, 3.2f, 3.6f));

            CreateMagnet(world, new Vector3(0.4f, 1.65f, 0.15f), 3.2f, 4.2f, true, "Магнит A — активен");
            CreateMagnet(world, new Vector3(2.5f, 1.65f, 0.95f), 3.2f, 3.6f, false, "Магнит B — резерв");
            CreateMagnet(world, new Vector3(4.2f, 1.65f, 1.7f), 3.2f, 3.2f, false, "Магнит C — резерв");

            Vector3 c = new Vector3(6f, 2f, 2.5f);
            CreateOpaqueBarrier(world, c + new Vector3(1.65f, 0f, 0f), new Vector3(0.22f, 3.6f, 4.2f), "Задняя стенка");
            CreateOpaqueBarrier(world, c + new Vector3(0f, 0f, 2.05f), new Vector3(3.4f, 3.6f, 0.22f), "Стенка коробки");
            CreateOpaqueBarrier(world, c + new Vector3(0f, 0f, -2.05f), new Vector3(3.4f, 3.6f, 0.22f), "Стенка коробки");
            CreateOpaqueBarrier(world, c + new Vector3(0f, 1.75f, 0f), new Vector3(3.4f, 0.22f, 4.2f), "Крышка коробки");
            CreateOpaqueBarrier(world, c + new Vector3(0f, -1.75f, 0f), new Vector3(3.4f, 0.22f, 4.2f), "Дно коробки");
            CreateOpaqueBarrier(world, c + new Vector3(-1.65f, 0.95f, 0f), new Vector3(0.22f, 1.5f, 4.2f), "Передняя стенка верх");
            CreateOpaqueBarrier(world, c + new Vector3(-1.65f, -0.95f, 0f), new Vector3(0.22f, 1.5f, 4.2f), "Передняя стенка низ");

            CreateGrid(world, c + new Vector3(0.45f, -1.0f, 0f), 2, 3, 0.3f, 0.9f);
        }

        private static void BuildSecondaryEmissionScenario(RadiationSimulationWorld world)
        {
            SourceSettings source = SourceSettings.Default;
            source.Position = new Vector3(-8.05f, 2.1f, 0f);
            source.Direction = Vector3.right;
            source.Shape = EmissionShape.Cone;
            source.ConeAngle = 9f;
            source.EmissionRate = 980f;
            source.Intensity = 1.25f;
            source.InitialSpeed = 8f;
            world.SetSource(source);
            CreateSource(world, new Vector3(-9f, 2.1f, 0f), Vector3.right);

            CreateSlowZone(world, new Vector3(-2.7f, 2f, 0f), new Vector3(4.2f, 3.5f, 4.2f), 0.3f);
            CreateSecondaryEmitter(world, new Vector3(1.0f, 2f, 0f));
            CreateOpaqueBarrier(world, new Vector3(5.8f, 2f, 0f), new Vector3(0.3f, 4f, 6.5f), "Защитная стенка");

            CreateGrid(world, new Vector3(3.4f, 0f, 0f), 3, 5, 0.3f, 1.0f);
        }

        private static RadiationSourceHandle CreateSource(RadiationSimulationWorld world, Vector3 position, Vector3 direction)
        {
            GameObject root = NewRoot(world, "Излучатель", position, Quaternion.FromToRotation(Vector3.right, direction));
            RadiationSourceHandle handle = root.AddComponent<RadiationSourceHandle>();
            handle.Configure(world);
            VisualModelFactory.BuildEmitterModel(root.transform, darkMetal, cyanGlow);
            SphereCollider collider = root.AddComponent<SphereCollider>();
            collider.radius = 0.82f;
            collider.isTrigger = true;
            world.Register(handle, collider);
            return handle;
        }

        private static AttenuatingBarrier CreateAttenuatingBarrier(RadiationSimulationWorld world, Vector3 position, Vector3 modelSize, float thickness, float densityValue, string name)
        {
            GameObject root = NewRoot(world, name, position, Quaternion.identity);
            AttenuatingBarrier barrier = root.AddComponent<AttenuatingBarrier>();
            VisualModelFactory.BuildBarrierModel(root.transform, modelSize, concrete, darkMetal);
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = modelSize;
            barrier.Configure(densityValue, thickness);
            world.Register(barrier, collider);
            return barrier;
        }

        private static OpaqueBarrier CreateOpaqueBarrier(RadiationSimulationWorld world, Vector3 position, Vector3 size, string name)
        {
            GameObject root = NewRoot(world, name, position, Quaternion.identity);
            OpaqueBarrier barrier = root.AddComponent<OpaqueBarrier>();
            VisualModelFactory.BuildBarrierModel(root.transform, size, darkMetal, lightMetal);
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = size;
            world.Register(barrier, collider);
            return barrier;
        }

        private static ReflectionMirror CreateMirror(RadiationSimulationWorld world, Vector3 position, Vector3 normal, Vector3 size)
        {
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, normal);
            GameObject root = NewRoot(world, "Угловое зеркало", position, rotation);
            ReflectionMirror component = root.AddComponent<ReflectionMirror>();
            VisualModelFactory.BuildMirrorModel(root.transform, size, mirror, darkMetal);
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = size;
            world.Register(component, collider);
            return component;
        }

        private static MagneticFieldObject CreateMagnet(RadiationSimulationWorld world, Vector3 position, float strength, float radius, bool enabled, string name)
        {
            GameObject root = NewRoot(world, name, position, Quaternion.identity);
            MagneticFieldObject magnetComponent = root.AddComponent<MagneticFieldObject>();
            magnetComponent.Configure(strength, radius, enabled);
            VisualModelFactory.BuildMagnetModel(root.transform, new Material(darkMetal), orangeGlow, enabled);
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(2f, 2.2f, 1.2f);
            collider.center = new Vector3(0f, 0.05f, 0f);
            collider.isTrigger = true;
            world.Register(magnetComponent, collider);
            return magnetComponent;
        }

        private static SlowZone CreateSlowZone(RadiationSimulationWorld world, Vector3 position, Vector3 size, float factor)
        {
            GameObject root = NewRoot(world, "Камера газового замедлителя", position, Quaternion.identity);
            SlowZone zone = root.AddComponent<SlowZone>();
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            zone.Configure(size, factor);
            VisualModelFactory.AddPart(root.transform, "Газовый объём", ProceduralMeshFactory.CreateBox(size, "SlowGasVolumeMesh"), gas, Vector3.zero, Quaternion.identity, Vector3.one);
            Vector3[] posts =
            {
                new Vector3(-size.x, -size.y, -size.z) * 0.5f, new Vector3(size.x, -size.y, -size.z) * 0.5f,
                new Vector3(-size.x, -size.y, size.z) * 0.5f, new Vector3(size.x, -size.y, size.z) * 0.5f
            };
            for (int i = 0; i < posts.Length; i++)
                VisualModelFactory.AddPart(root.transform, "Chamber post " + i, ProceduralMeshFactory.CreateBox(new Vector3(0.12f, size.y + 0.2f, 0.12f), "SlowChamberPostMesh"), lightMetal, new Vector3(posts[i].x, 0f, posts[i].z), Quaternion.identity, Vector3.one);
            world.Register(zone, collider);
            return zone;
        }

        private static SecondaryEmitterObject CreateSecondaryEmitter(RadiationSimulationWorld world, Vector3 position)
        {
            GameObject root = NewRoot(world, "Графитовый стержень", position, Quaternion.identity);
            SecondaryEmitterObject emitter = root.AddComponent<SecondaryEmitterObject>();
            VisualModelFactory.BuildGraphiteModel(root.transform, graphite, orangeGlow);
            CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
            collider.radius = 0.6f;
            collider.height = 3f;
            collider.direction = 1;
            world.Register(emitter, collider);
            return emitter;
        }

        public static DosimeterSphere CreateDosimeter(RadiationSimulationWorld world, Transform parent, Vector3 localPosition, float radius)
        {
            GameObject root = new GameObject("Сфера-дозиметр");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            DosimeterSphere dosimeter = root.AddComponent<DosimeterSphere>();
            Material sphereMaterial = new Material(cyanGlow) { name = "Dosimeter gradient instance" };
            VisualModelFactory.BuildDosimeterModel(root.transform, radius, sphereMaterial, lightMetal);
            SphereCollider collider = root.AddComponent<SphereCollider>();
            collider.radius = radius;
            Renderer doseRenderer = root.transform.Find("Dose sphere").GetComponent<Renderer>();
            dosimeter.Configure(doseRenderer, 4f);
            world.Register(dosimeter, collider);
            return dosimeter;
        }

        private static DosimeterGridController CreateGrid(RadiationSimulationWorld world, Vector3 position, int countX, int countZ, float radius, float spacing)
        {
            GameObject root = new GameObject("Настраиваемая сетка дозиметров");
            root.transform.SetParent(world.SceneRoot, false);
            root.transform.localPosition = position;
            DosimeterGridController grid = root.AddComponent<DosimeterGridController>();
            grid.Configure(world, countX, countZ, radius, spacing);
            return grid;
        }

        private static GameObject NewRoot(RadiationSimulationWorld world, string name, Vector3 position, Quaternion rotation)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(world.SceneRoot, false);
            root.transform.position = position;
            root.transform.rotation = rotation;
            return root;
        }

        private static void CreateFloor(Transform parent)
        {
            GameObject floor = new GameObject("Лабораторный пол");
            floor.layer = 2;
            floor.transform.SetParent(parent, false);
            floor.transform.position = new Vector3(0f, -0.18f, 0f);
            MeshFilter filter = floor.AddComponent<MeshFilter>();
            filter.sharedMesh = ProceduralMeshFactory.CreateBox(new Vector3(24f, 0.3f, 15f), "LaboratoryFloorMesh");
            floor.AddComponent<MeshRenderer>().sharedMaterial = floorMaterial;
            BoxCollider collider = floor.AddComponent<BoxCollider>();
            collider.size = new Vector3(24f, 0.3f, 15f);
        }

        private static void CreateLabelBoard(Transform parent, Vector3 position, Vector3 size)
        {
            VisualModelFactory.AddPart(parent, "Measurement rail", ProceduralMeshFactory.CreateBox(size, "MeasurementRailMesh"), lightMetal, position, Quaternion.identity, Vector3.one);
        }

        private static void EnsureMaterials()
        {
            if (darkMetal != null)
                return;
            darkMetal = VisualModelFactory.CreateMaterial("Anthracite equipment", new Color(0.055f, 0.075f, 0.09f), 0.72f, 0.62f);
            lightMetal = VisualModelFactory.CreateMaterial("Brushed aluminium", new Color(0.43f, 0.52f, 0.56f), 0.65f, 0.72f);
            concrete = VisualModelFactory.CreateMaterial("Dense concrete", new Color(0.34f, 0.37f, 0.39f), 0.05f, 0.18f);
            mirror = VisualModelFactory.CreateMaterial("Radiation mirror", new Color(0.48f, 0.82f, 0.9f), 0.95f, 0.96f);
            cyanGlow = VisualModelFactory.CreateMaterial("Cyan sensor", new Color(0.02f, 0.82f, 1f), 0.18f, 0.72f);
            cyanGlow.EnableKeyword("_EMISSION"); cyanGlow.SetColor("_EmissionColor", new Color(0f, 0.5f, 0.75f));
            orangeGlow = VisualModelFactory.CreateMaterial("Orange active", new Color(1f, 0.23f, 0.035f), 0.3f, 0.65f);
            orangeGlow.EnableKeyword("_EMISSION"); orangeGlow.SetColor("_EmissionColor", new Color(0.65f, 0.08f, 0f));
            graphite = VisualModelFactory.CreateMaterial("Graphite", new Color(0.08f, 0.09f, 0.095f), 0.12f, 0.2f);
            gas = VisualModelFactory.CreateMaterial("Moderator gas", new Color(0.05f, 0.68f, 0.9f, 0.13f), 0f, 0.78f, true);
            floorMaterial = VisualModelFactory.CreateMaterial("Lab floor", new Color(0.075f, 0.095f, 0.105f), 0.38f, 0.44f);
        }
    }

    public sealed class DosimeterGridController : MonoBehaviour
    {
        private RadiationSimulationWorld world;
        public int CountX { get; private set; }
        public int CountZ { get; private set; }
        public float Radius { get; private set; }
        public float Spacing { get; private set; }

        public void Configure(RadiationSimulationWorld simulationWorld, int countX, int countZ, float radius, float spacing)
        {
            world = simulationWorld;
            Rebuild(countX, countZ, radius, spacing);
        }

        public void Rebuild(int countX, int countZ, float radius, float spacing)
        {
            CountX = Mathf.Clamp(countX, 1, 9);
            CountZ = Mathf.Clamp(countZ, 1, 9);
            Radius = Mathf.Clamp(radius, 0.15f, 0.7f);
            Spacing = Mathf.Clamp(spacing, 0.55f, 2.5f);

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                SimObject obj = transform.GetChild(i).GetComponent<SimObject>();
                if (obj != null)
                    world.Unregister(obj);
                transform.GetChild(i).gameObject.SetActive(false);
                Destroy(transform.GetChild(i).gameObject);
            }

            float width = (CountX - 1) * Spacing;
            float depth = (CountZ - 1) * Spacing;
            for (int x = 0; x < CountX; x++)
            for (int z = 0; z < CountZ; z++)
            {
                Vector3 position = new Vector3(x * Spacing - width * 0.5f, Radius + 0.38f, z * Spacing - depth * 0.5f);
                ScenarioFactory.CreateDosimeter(world, transform, position, Radius);
            }
        }
    }
}
