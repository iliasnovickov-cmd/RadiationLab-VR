using System.Collections.Generic;
using UnityEngine;

namespace RadiationSandbox.Rendering
{
    public static class ProceduralMeshFactory
    {
        private static Mesh particleSphere;
        public static Mesh ParticleSphere => particleSphere != null ? particleSphere : particleSphere = CreateSphere(0.12f, 10, 7, "ParticleSphere");

        public static Mesh CreateBox(Vector3 size, string name = "CustomBox")
        {
            Vector3 h = size * 0.5f;
            var vertices = new List<Vector3>(24);
            var normals = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var triangles = new List<int>(36);

            AddQuad(vertices, normals, uvs, triangles, new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z), Vector3.forward);
            AddQuad(vertices, normals, uvs, triangles, new Vector3(h.x, -h.y, -h.z), new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), Vector3.back);
            AddQuad(vertices, normals, uvs, triangles, new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, h.y, -h.z), Vector3.left);
            AddQuad(vertices, normals, uvs, triangles, new Vector3(h.x, -h.y, h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z), Vector3.right);
            AddQuad(vertices, normals, uvs, triangles, new Vector3(-h.x, h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z), Vector3.up);
            AddQuad(vertices, normals, uvs, triangles, new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, -h.y, h.z), new Vector3(-h.x, -h.y, h.z), Vector3.down);

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateCylinder(float radius, float height, int segments = 20, string name = "CustomCylinder")
        {
            segments = Mathf.Max(6, segments);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float half = height * 0.5f;

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float a = t * Mathf.PI * 2f;
                Vector3 n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(n * radius + Vector3.down * half);
                vertices.Add(n * radius + Vector3.up * half);
                normals.Add(n); normals.Add(n);
                uvs.Add(new Vector2(t, 0f)); uvs.Add(new Vector2(t, 1f));
            }
            for (int i = 0; i < segments; i++)
            {
                int b = i * 2;
                triangles.Add(b); triangles.Add(b + 1); triangles.Add(b + 3);
                triangles.Add(b); triangles.Add(b + 3); triangles.Add(b + 2);
            }

            int bottomCenter = vertices.Count;
            vertices.Add(Vector3.down * half); normals.Add(Vector3.down); uvs.Add(new Vector2(0.5f, 0.5f));
            int topCenter = vertices.Count;
            vertices.Add(Vector3.up * half); normals.Add(Vector3.up); uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int bi = vertices.Count;
                float a0 = (float)i / segments * Mathf.PI * 2f;
                float a1 = (float)next / segments * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, -half, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, -half, Mathf.Sin(a1) * radius);
                vertices.Add(p0); vertices.Add(p1); vertices.Add(new Vector3(p0.x, half, p0.z)); vertices.Add(new Vector3(p1.x, half, p1.z));
                normals.Add(Vector3.down); normals.Add(Vector3.down); normals.Add(Vector3.up); normals.Add(Vector3.up);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.zero); uvs.Add(Vector2.right);
                triangles.Add(bottomCenter); triangles.Add(bi + 1); triangles.Add(bi);
                triangles.Add(topCenter); triangles.Add(bi + 2); triangles.Add(bi + 3);
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateSphere(float radius, int longitude = 16, int latitude = 10, string name = "CustomSphere")
        {
            longitude = Mathf.Max(6, longitude);
            latitude = Mathf.Max(4, latitude);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int y = 0; y <= latitude; y++)
            {
                float v = (float)y / latitude;
                float polar = v * Mathf.PI;
                for (int x = 0; x <= longitude; x++)
                {
                    float u = (float)x / longitude;
                    float azimuth = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Sin(polar) * Mathf.Cos(azimuth), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(azimuth));
                    vertices.Add(n * radius); normals.Add(n); uvs.Add(new Vector2(u, 1f - v));
                }
            }
            for (int y = 0; y < latitude; y++)
            for (int x = 0; x < longitude; x++)
            {
                int i = y * (longitude + 1) + x;
                triangles.Add(i); triangles.Add(i + longitude + 1); triangles.Add(i + 1);
                triangles.Add(i + 1); triangles.Add(i + longitude + 1); triangles.Add(i + longitude + 2);
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateTorusArc(float majorRadius, float tubeRadius, float arcDegrees, int arcSegments = 24, int tubeSegments = 8, string name = "CustomTorusArc")
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a <= arcSegments; a++)
            {
                float u = (float)a / arcSegments;
                float angle = (-arcDegrees * 0.5f + u * arcDegrees) * Mathf.Deg2Rad;
                Vector3 radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 center = radial * majorRadius;
                for (int t = 0; t <= tubeSegments; t++)
                {
                    float v = (float)t / tubeSegments;
                    float tubeAngle = v * Mathf.PI * 2f;
                    Vector3 normal = radial * Mathf.Cos(tubeAngle) + Vector3.forward * Mathf.Sin(tubeAngle);
                    vertices.Add(center + normal * tubeRadius); normals.Add(normal); uvs.Add(new Vector2(u, v));
                }
            }
            int row = tubeSegments + 1;
            for (int a = 0; a < arcSegments; a++)
            for (int t = 0; t < tubeSegments; t++)
            {
                int i = a * row + t;
                triangles.Add(i); triangles.Add(i + row); triangles.Add(i + 1);
                triangles.Add(i + 1); triangles.Add(i + row); triangles.Add(i + row + 1);
            }
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int start = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
            tri.Add(start); tri.Add(start + 1); tri.Add(start + 2);
            tri.Add(start); tri.Add(start + 2); tri.Add(start + 3);
        }
    }
}
