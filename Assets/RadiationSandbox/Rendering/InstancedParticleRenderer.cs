using RadiationSandbox.Core;
using RadiationSandbox.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadiationSandbox.Rendering
{
    [RequireComponent(typeof(RadiationSimulationWorld))]
    public sealed class InstancedParticleRenderer : MonoBehaviour
    {
        private const int BatchSize = 1023;
        private static readonly int[] OctahedronPattern = { 0, 2, 4, 0, 4, 3, 0, 3, 5, 0, 5, 2, 1, 4, 2, 1, 3, 4, 1, 5, 3, 1, 2, 5 };
        private readonly Matrix4x4[] primaryMatrices = new Matrix4x4[BatchSize];
        private readonly Matrix4x4[] secondaryMatrices = new Matrix4x4[BatchSize];
        private RadiationSimulationWorld world;
        private Material primaryMaterial;
        private Material secondaryMaterial;
        private Mesh particleMesh;
        private Camera renderCamera;
        private CommandBuffer commandBuffer;
        private Mesh primaryFallbackMesh;
        private Mesh secondaryFallbackMesh;
        private Material primaryFallbackMaterial;
        private Material secondaryFallbackMaterial;
        private Vector3[] primaryVertices;
        private Vector3[] secondaryVertices;
        private int[] primaryIndices;
        private int[] secondaryIndices;

        private void Awake()
        {
            world = GetComponent<RadiationSimulationWorld>();
            particleMesh = ProceduralMeshFactory.ParticleSphere;
            Material template = Resources.Load<Material>("RuntimeMaterials/StandardTemplate");
            primaryMaterial = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
            primaryMaterial.name = "Instanced cyan radiation";
            primaryMaterial.enableInstancing = true;
            primaryMaterial.SetColor("_Color", new Color(0.08f, 0.92f, 1f, 1f));
            primaryMaterial.SetFloat("_Metallic", 0.05f);
            primaryMaterial.SetFloat("_Glossiness", 0.75f);
            primaryMaterial.EnableKeyword("_EMISSION");
            primaryMaterial.SetColor("_EmissionColor", new Color(0.04f, 1.2f, 1.5f));
            secondaryMaterial = new Material(primaryMaterial) { name = "Instanced secondary radiation", enableInstancing = true };
            secondaryMaterial.SetColor("_Color", new Color(1f, 0.25f, 0.03f, 1f));
            secondaryMaterial.SetColor("_EmissionColor", new Color(1.4f, 0.12f, 0.01f));
            renderCamera = Camera.main;
            commandBuffer = new CommandBuffer { name = "Radiation particles — GPU instancing" };
            if (renderCamera != null)
                renderCamera.AddCommandBuffer(CameraEvent.AfterForwardOpaque, commandBuffer);
            CreateBatchedFallback();
        }

        private void LateUpdate()
        {
            if (world == null || world.Kernel == null)
                return;

            if (renderCamera == null)
            {
                renderCamera = Camera.main;
                if (renderCamera != null)
                    renderCamera.AddCommandBuffer(CameraEvent.AfterForwardOpaque, commandBuffer);
            }
            commandBuffer.Clear();

            ParticleState[] buffer = world.Kernel.Buffer;
            int count = world.Kernel.ActiveCount;
            int primaryCount = 0;
            int secondaryCount = 0;
            int primaryVisualCount = 0;
            int secondaryVisualCount = 0;

            for (int i = 0; i < count; i++)
            {
                ParticleState particle = buffer[i];
                float scale = particle.Generation == 0 ? 1.1f : 1.45f;
                Matrix4x4 matrix = Matrix4x4.TRS(particle.Position, Quaternion.identity, Vector3.one * scale);
                if (particle.Generation == 0)
                {
                    if (i % 3 == 0 && InsideVisualStage(particle.Position))
                        WriteOctahedron(primaryVertices, primaryIndices, primaryVisualCount++, particle.Position, 0.085f);
                    primaryMatrices[primaryCount++] = matrix;
                    if (primaryCount == BatchSize)
                    {
                        DrawBatch(primaryMaterial, primaryMatrices, primaryCount);
                        primaryCount = 0;
                    }
                }
                else
                {
                    if (i % 2 == 0 && InsideVisualStage(particle.Position))
                        WriteOctahedron(secondaryVertices, secondaryIndices, secondaryVisualCount++, particle.Position, 0.11f);
                    secondaryMatrices[secondaryCount++] = matrix;
                    if (secondaryCount == BatchSize)
                    {
                        DrawBatch(secondaryMaterial, secondaryMatrices, secondaryCount);
                        secondaryCount = 0;
                    }
                }
            }

            if (primaryCount > 0) DrawBatch(primaryMaterial, primaryMatrices, primaryCount);
            if (secondaryCount > 0) DrawBatch(secondaryMaterial, secondaryMatrices, secondaryCount);
            ApplyFallbackMesh(primaryFallbackMesh, primaryVertices, primaryIndices, primaryVisualCount);
            ApplyFallbackMesh(secondaryFallbackMesh, secondaryVertices, secondaryIndices, secondaryVisualCount);
        }

        private void DrawBatch(Material material, Matrix4x4[] matrices, int count)
        {
            commandBuffer.DrawMeshInstanced(particleMesh, 0, material, 0, matrices, count, null);
        }

        private void OnDestroy()
        {
            if (renderCamera != null && commandBuffer != null)
                renderCamera.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque, commandBuffer);
            commandBuffer?.Release();
        }

        private void CreateBatchedFallback()
        {
            int capacity = world.Kernel.Buffer.Length;
            primaryVertices = new Vector3[capacity * 6];
            secondaryVertices = new Vector3[capacity * 6];
            primaryIndices = new int[capacity * 24];
            secondaryIndices = new int[capacity * 24];
            Material unlitTemplate = Resources.Load<Material>("RuntimeMaterials/UnlitTemplate");
            primaryFallbackMaterial = unlitTemplate != null ? new Material(unlitTemplate) : new Material(Shader.Find("Unlit/Color"));
            primaryFallbackMaterial.name = "Visible primary particle batch";
            primaryFallbackMaterial.SetColor("_Color", new Color(0.08f, 0.92f, 1f, 1f));
            secondaryFallbackMaterial = new Material(primaryFallbackMaterial) { name = "Visible secondary particle batch" };
            secondaryFallbackMaterial.SetColor("_Color", new Color(1f, 0.18f, 0.025f, 1f));
            primaryFallbackMesh = CreateFallbackObject("Primary particle mesh batch", primaryFallbackMaterial);
            secondaryFallbackMesh = CreateFallbackObject("Secondary particle mesh batch", secondaryFallbackMaterial);
        }

        private Mesh CreateFallbackObject(string objectName, Material material)
        {
            GameObject child = new GameObject(objectName);
            child.transform.SetParent(transform, false);
            Mesh mesh = new Mesh { name = objectName, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return mesh;
        }

        private static void WriteOctahedron(Vector3[] vertices, int[] indices, int particleIndex, Vector3 center, float radius)
        {
            int v = particleIndex * 6;
            vertices[v] = center + Vector3.up * radius;
            vertices[v + 1] = center + Vector3.down * radius;
            vertices[v + 2] = center + Vector3.left * radius;
            vertices[v + 3] = center + Vector3.right * radius;
            vertices[v + 4] = center + Vector3.forward * radius;
            vertices[v + 5] = center + Vector3.back * radius;
            int t = particleIndex * 24;
            for (int i = 0; i < 24; i++) indices[t + i] = v + OctahedronPattern[i];
        }

        private static void ApplyFallbackMesh(Mesh mesh, Vector3[] vertices, int[] indices, int particleCount)
        {
            int vertexCount = particleCount * 6;
            int indexCount = particleCount * 24;
            mesh.Clear(false);
            if (particleCount == 0)
                return;
            mesh.SetVertices(vertices, 0, vertexCount);
            mesh.SetIndices(indices, 0, indexCount, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 220f);
        }

        private static bool InsideVisualStage(Vector3 position)
        {
            return position.x > -12f && position.x < 12f && position.z > -8f && position.z < 8f && position.y > -1f && position.y < 9f;
        }
    }
}
