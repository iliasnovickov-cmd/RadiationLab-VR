using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadiationSandbox.Interaction
{
    public sealed class SelectionOutline : MonoBehaviour
    {
        private readonly List<Renderer> outlineRenderers = new List<Renderer>();
        private Material outlineMaterial;
        private bool built;

        public void SetVisible(bool visible)
        {
            if (!built)
                Build();
            for (int i = 0; i < outlineRenderers.Count; i++)
                if (outlineRenderers[i] != null)
                    outlineRenderers[i].enabled = visible;
        }

        private void Build()
        {
            built = true;
            Material template = Resources.Load<Material>("RuntimeMaterials/OutlineTemplate");
            outlineMaterial = template != null ? new Material(template) : new Material(Shader.Find("RadiationSandbox/Outline"));
            outlineMaterial.name = "Selection outline";
            outlineMaterial.SetColor("_OutlineColor", new Color(1f, 0.82f, 0.05f, 1f));
            outlineMaterial.SetFloat("_OutlineWidth", 0.035f);

            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter source in filters)
            {
                if (source.gameObject.name.StartsWith("Outline "))
                    continue;
                GameObject copy = new GameObject("Outline " + source.gameObject.name);
                copy.transform.SetParent(source.transform, false);
                MeshFilter filter = copy.AddComponent<MeshFilter>();
                filter.sharedMesh = source.sharedMesh;
                MeshRenderer renderer = copy.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = outlineMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                outlineRenderers.Add(renderer);
            }
        }
    }
}
