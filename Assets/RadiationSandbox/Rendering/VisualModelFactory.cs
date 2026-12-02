using UnityEngine;
using UnityEngine.Rendering;

namespace RadiationSandbox.Rendering
{
    public static class VisualModelFactory
    {
        public static Material CreateMaterial(string name, Color color, float metallic = 0f, float smoothness = 0.35f, bool transparent = false)
        {
            Material template = Resources.Load<Material>("RuntimeMaterials/StandardTemplate");
            Material material = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
            material.name = name;
            material.color = color;
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            if (transparent)
            {
                material.SetFloat("_Mode", 3f);
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
            }
            return material;
        }

        public static GameObject AddPart(Transform parent, string name, Mesh mesh, Material material, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.transform.localScale = localScale;
            MeshFilter filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return part;
        }

        public static void BuildBarrierModel(Transform root, Vector3 size, Material body, Material trim)
        {
            AddPart(root, "Shield panel", ProceduralMeshFactory.CreateBox(size, "ShieldPanelMesh"), body, Vector3.zero, Quaternion.identity, Vector3.one);
            float rail = 0.11f;
            AddPart(root, "Top rail", ProceduralMeshFactory.CreateBox(new Vector3(size.x + 0.22f, rail, size.z + 0.16f)), trim, new Vector3(0f, size.y * 0.5f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Bottom rail", ProceduralMeshFactory.CreateBox(new Vector3(size.x + 0.22f, rail, size.z + 0.16f)), trim, new Vector3(0f, -size.y * 0.5f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Left rail", ProceduralMeshFactory.CreateBox(new Vector3(rail, size.y, size.z + 0.16f)), trim, new Vector3(-size.x * 0.5f, 0f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Right rail", ProceduralMeshFactory.CreateBox(new Vector3(rail, size.y, size.z + 0.16f)), trim, new Vector3(size.x * 0.5f, 0f, 0f), Quaternion.identity, Vector3.one);
        }

        public static void BuildMirrorModel(Transform root, Vector3 size, Material mirror, Material frame)
        {
            AddPart(root, "Reflective plate", ProceduralMeshFactory.CreateBox(size, "MirrorPlateMesh"), mirror, Vector3.zero, Quaternion.identity, Vector3.one);
            float rail = 0.1f;
            AddPart(root, "Frame top", ProceduralMeshFactory.CreateBox(new Vector3(size.x + 0.2f, rail, size.z + 0.12f)), frame, new Vector3(0f, size.y * 0.5f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Frame bottom", ProceduralMeshFactory.CreateBox(new Vector3(size.x + 0.2f, rail, size.z + 0.12f)), frame, new Vector3(0f, -size.y * 0.5f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Frame left", ProceduralMeshFactory.CreateBox(new Vector3(rail, size.y, size.z + 0.12f)), frame, new Vector3(-size.x * 0.5f, 0f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Frame right", ProceduralMeshFactory.CreateBox(new Vector3(rail, size.y, size.z + 0.12f)), frame, new Vector3(size.x * 0.5f, 0f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Pedestal", ProceduralMeshFactory.CreateCylinder(0.18f, 1.1f, 14, "MirrorPedestalMesh"), frame, new Vector3(0f, -size.y * 0.5f - 0.55f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Foot", ProceduralMeshFactory.CreateBox(new Vector3(1.2f, 0.14f, 0.7f), "MirrorFootMesh"), frame, new Vector3(0f, -size.y * 0.5f - 1.1f, 0f), Quaternion.identity, Vector3.one);
        }

        public static void BuildMagnetModel(Transform root, Material body, Material poles, bool active)
        {
            Material stateMaterial = active ? body : CreateMaterial("Inactive magnet", new Color(0.25f, 0.28f, 0.31f), 0.5f, 0.5f);
            Mesh arc = ProceduralMeshFactory.CreateTorusArc(0.72f, 0.22f, 210f, 28, 10, "HorseshoeArcMesh");
            AddPart(root, "Horseshoe coil", arc, stateMaterial, new Vector3(0f, 0.2f, 0f), Quaternion.Euler(0f, 90f, 90f), Vector3.one);
            AddPart(root, "North pole", ProceduralMeshFactory.CreateBox(new Vector3(0.42f, 0.7f, 0.55f), "NorthPoleMesh"), poles, new Vector3(-0.55f, -0.45f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "South pole", ProceduralMeshFactory.CreateBox(new Vector3(0.42f, 0.7f, 0.55f), "SouthPoleMesh"), poles, new Vector3(0.55f, -0.45f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Magnet base", ProceduralMeshFactory.CreateBox(new Vector3(1.8f, 0.16f, 1.05f), "MagnetBaseMesh"), stateMaterial, new Vector3(0f, -0.92f, 0f), Quaternion.identity, Vector3.one);
        }

        public static void BuildEmitterModel(Transform root, Material body, Material glow)
        {
            AddPart(root, "Emitter base", ProceduralMeshFactory.CreateCylinder(0.72f, 0.3f, 24, "EmitterBaseMesh"), body, new Vector3(0f, -0.55f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Emitter chamber", ProceduralMeshFactory.CreateCylinder(0.48f, 1.25f, 24, "EmitterChamberMesh"), body, new Vector3(0f, 0.15f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Emitter core", ProceduralMeshFactory.CreateSphere(0.28f, 16, 10, "EmitterCoreMesh"), glow, new Vector3(0f, 0.3f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Nozzle", ProceduralMeshFactory.CreateCylinder(0.23f, 0.7f, 16, "EmitterNozzleMesh"), body, new Vector3(0.72f, 0.3f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one);
            AddPart(root, "Safety ring", ProceduralMeshFactory.CreateTorusArc(0.6f, 0.06f, 360f, 32, 8, "EmitterRingMesh"), glow, new Vector3(0f, 0.25f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
        }

        public static void BuildDosimeterModel(Transform root, float radius, Material material, Material band)
        {
            AddPart(root, "Dose sphere", ProceduralMeshFactory.CreateSphere(radius, 18, 12, "DosimeterSphereMesh"), material, Vector3.zero, Quaternion.identity, Vector3.one);
            AddPart(root, "Sensor band", ProceduralMeshFactory.CreateTorusArc(radius * 1.02f, radius * 0.055f, 360f, 28, 6, "DosimeterBandMesh"), band, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            AddPart(root, "Sensor foot", ProceduralMeshFactory.CreateCylinder(radius * 0.23f, radius * 0.8f, 12, "DosimeterFootMesh"), band, new Vector3(0f, -radius * 1.35f, 0f), Quaternion.identity, Vector3.one);
        }

        public static void BuildGraphiteModel(Transform root, Material graphite, Material casing)
        {
            AddPart(root, "Graphite rod", ProceduralMeshFactory.CreateCylinder(0.48f, 2.8f, 24, "GraphiteRodMesh"), graphite, Vector3.zero, Quaternion.identity, Vector3.one);
            AddPart(root, "Top collar", ProceduralMeshFactory.CreateCylinder(0.62f, 0.18f, 24, "GraphiteCollarTopMesh"), casing, new Vector3(0f, 1.25f, 0f), Quaternion.identity, Vector3.one);
            AddPart(root, "Bottom collar", ProceduralMeshFactory.CreateCylinder(0.62f, 0.18f, 24, "GraphiteCollarBottomMesh"), casing, new Vector3(0f, -1.25f, 0f), Quaternion.identity, Vector3.one);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.62f;
                AddPart(root, "Support " + i, ProceduralMeshFactory.CreateBox(new Vector3(0.14f, 2.3f, 0.14f), "GraphiteSupportMesh"), casing, p, Quaternion.Euler(0f, -i * 120f, 0f), Vector3.one);
            }
        }
    }
}
