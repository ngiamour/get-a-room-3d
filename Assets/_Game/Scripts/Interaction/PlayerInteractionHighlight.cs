using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class PlayerInteractionHighlight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Material outlineMaterial;

    [Header("Settings")]
    [SerializeField] private bool showHighlight = true;

    [SerializeField, Range(1.005f, 1.1f)]
    private float outlineScale = 1.035f;

    private Component cachedTarget;

    private struct HighlightPart
    {
        public MeshFilter Filter;
        public MeshRenderer Renderer;
    }

    private readonly List<HighlightPart> parts =
        new List<HighlightPart>();

    private void LateUpdate()
    {
        if (!showHighlight ||
            interactor == null ||
            !interactor.isActiveAndEnabled ||
            playerCamera == null ||
            !playerCamera.isActiveAndEnabled ||
            outlineMaterial == null ||
            Cursor.lockState != CursorLockMode.Locked)
            return;

        if (interactor.CurrentAimState !=
            PlayerInteractor.AimState.Interactable)
            return;

        Component target = interactor.FocusedTarget;

        if (target == null)
            return;

        if (cachedTarget != target)
            CacheTarget(target);

        DrawHighlight();
    }

    private void CacheTarget(Component target)
    {
        cachedTarget = target;
        parts.Clear();

        MeshFilter[] filters =
            target.GetComponentsInChildren<MeshFilter>(true);

        foreach (MeshFilter filter in filters)
        {
            if (!filter.TryGetComponent(
                out MeshRenderer renderer))
                continue;

            Component owner =
                filter.GetComponentInParent<IInteractible>()
                as Component;

            if (owner != target)
                continue;

            parts.Add(new HighlightPart
            {
                Filter = filter,
                Renderer = renderer
            });
        }
    }

    private void DrawHighlight()
    {
        RenderParams renderParams =
            new RenderParams(outlineMaterial)
            {
                camera = playerCamera,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off
            };

        foreach (HighlightPart part in parts)
        {
            if (part.Filter == null ||
                part.Renderer == null ||
                !part.Renderer.enabled ||
                !part.Renderer.gameObject.activeInHierarchy)
                continue;

            Mesh mesh = part.Filter.sharedMesh;

            if (mesh == null)
                continue;

            Vector3 center = mesh.bounds.center;

            Matrix4x4 scaleAroundCenter =
                Matrix4x4.Translate(center) *
                Matrix4x4.Scale(
                    Vector3.one * outlineScale
                ) *
                Matrix4x4.Translate(-center);

            Matrix4x4 worldMatrix =
                part.Filter.transform.localToWorldMatrix *
                scaleAroundCenter;

            Bounds bounds = part.Renderer.bounds;
            bounds.extents *= outlineScale;

            renderParams.worldBounds = bounds;

            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                Graphics.RenderMesh(
                    renderParams,
                    mesh,
                    i,
                    worldMatrix
                );
            }
        }
    }

    public void SetHighlightEnabled(bool value)
    {
        showHighlight = value;
    }

    private void OnDisable()
    {
        cachedTarget = null;
        parts.Clear();
    }
}