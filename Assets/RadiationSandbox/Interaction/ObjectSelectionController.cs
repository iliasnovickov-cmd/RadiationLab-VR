using RadiationSandbox.Simulation;
using UnityEngine;

namespace RadiationSandbox.Interaction
{
    public sealed class ObjectSelectionController : MonoBehaviour
    {
        private Camera sceneCamera;
        private SimObject selected;
        private SelectionOutline selectedOutline;
        private Plane dragPlane;
        private Vector3 dragOffset;
        private bool dragging;

        public SimObject Selected => selected;

        private void Awake()
        {
            sceneCamera = Camera.main;
        }

        private void Update()
        {
            if (sceneCamera == null)
                sceneCamera = Camera.main;
            if (sceneCamera == null)
                return;

            if (Input.GetMouseButtonDown(0) && !PointerOverPanel())
                BeginSelection();
            if (dragging && Input.GetMouseButton(0))
                ContinueDrag();
            if (Input.GetMouseButtonUp(0))
                dragging = false;
            if (Input.GetKeyDown(KeyCode.Escape))
                Select(null);
        }

        public void Select(SimObject target)
        {
            if (selectedOutline != null)
                selectedOutline.SetVisible(false);
            selected = target;
            selectedOutline = null;
            if (selected != null)
            {
                selectedOutline = selected.GetComponent<SelectionOutline>();
                if (selectedOutline == null)
                    selectedOutline = selected.gameObject.AddComponent<SelectionOutline>();
                selectedOutline.SetVisible(true);
            }
        }

        private void BeginSelection()
        {
            Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Collide))
            {
                Select(null);
                return;
            }

            SimObject target = hit.collider.GetComponentInParent<SimObject>();
            Select(target);
            if (target == null || !target.Draggable)
                return;

            dragPlane = new Plane(Vector3.up, target.transform.position);
            if (dragPlane.Raycast(ray, out float enter))
            {
                dragOffset = target.transform.position - ray.GetPoint(enter);
                dragging = true;
            }
        }

        private void ContinueDrag()
        {
            Ray ray = sceneCamera.ScreenPointToRay(Input.mousePosition);
            if (dragPlane.Raycast(ray, out float enter) && selected != null)
            {
                Vector3 target = ray.GetPoint(enter) + dragOffset;
                selected.transform.position = new Vector3(target.x, selected.transform.position.y, target.z);
            }
        }

        private static bool PointerOverPanel()
        {
            return Input.mousePosition.x < 390f;
        }
    }
}
