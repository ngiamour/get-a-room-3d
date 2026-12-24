using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class ItemPlacementPreview : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private Camera playerCamera;

    [Header("Materials")]
    [SerializeField] private Material validMaterial;
    [SerializeField] private Material blockedMaterial;

    [Header("Settings")]
    [SerializeField] private bool showPreview = true;

    private CarryableItem cachedItem;

    private struct PreviewPart
    {
        public MeshFilter Filter;
        public MeshRenderer Renderer;
    }

    private readonly List<PreviewPart> parts =
        new List<PreviewPart>();

    private void LateUpdate()
    {
        if (!showPreview ||
            interactor == null ||
            !interactor.isActiveAndEnabled ||
            playerCamera == null ||
            !playerCamera.isActiveAndEnabled ||
            Cursor.lockState != CursorLockMode.Locked)
            return;

        PlayerInteractor.AimState state =
            interactor.CurrentAimState;

        if (state != PlayerInteractor.AimState.PlacementValid &&
            state != PlayerInteractor.AimState.PlacementBlocked)
            return;

        CarryableItem item =
            interactor.PlacementCandidateItem;

        if (item == null || item != interactor.HeldItem)
            return;

        Material material =
            state == PlayerInteractor.AimState.PlacementValid
                ? validMaterial
                : blockedMaterial;

        if (material == null)
            return;

        if (cachedItem != item)
            CacheMeshes(item);

        DrawPreview(item, material);
    }

    private void CacheMeshes(CarryableItem item)
    {
        cachedItem = item;
        parts.Clear();

        MeshFilter[] filters =
            item.GetComponentsInChildren<MeshFilter>(true);

        foreach (MeshFilter filter in filters)
        {
            if (filter.TryGetComponent(
                out MeshRenderer renderer))
            {
                parts.Add(new PreviewPart
                {
                    Filter = filter,
                    Renderer = renderer
                });
            }
        }
    }

    private void DrawPreview(
        CarryableItem item,
        Material material)
    {
        Matrix4x4 targetRoot = Matrix4x4.TRS(
            interactor.PlacementPosition,
            interactor.PlacementRotation,
            item.transform.lossyScale
        );

        Matrix4x4 rootOffset =
            targetRoot *
            item.transform.worldToLocalMatrix;

        RenderParams renderParams =
            new RenderParams(material)
            {
                camera = playerCamera,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off
            };

        foreach (PreviewPart part in parts)
        {
            if (part.Filter == null ||
                part.Renderer == null ||
                !part.Renderer.enabled ||
                !part.Renderer.gameObject.activeInHierarchy)
                continue;

            Mesh mesh = part.Filter.sharedMesh;

            if (mesh == null)
                continue;

            Matrix4x4 worldMatrix =
                rootOffset *
                part.Filter.transform.localToWorldMatrix;

            renderParams.worldBounds =
                TransformBounds(mesh.bounds, worldMatrix);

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

    private Bounds TransformBounds(
        Bounds localBounds,
        Matrix4x4 matrix)
    {
        Vector3 center =
            matrix.MultiplyPoint3x4(localBounds.center);

        Vector3 e = localBounds.extents;

        Vector3 x = matrix.MultiplyVector(
            new Vector3(e.x, 0f, 0f)
        );

        Vector3 y = matrix.MultiplyVector(
            new Vector3(0f, e.y, 0f)
        );

        Vector3 z = matrix.MultiplyVector(
            new Vector3(0f, 0f, e.z)
        );

        Vector3 extents = new Vector3(
            Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
            Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
            Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)
        );

        return new Bounds(center, extents * 2f);
    }

    public void SetPreviewEnabled(bool value)
    {
        showPreview = value;
    }

    private void OnDisable()
    {
        cachedItem = null;
        parts.Clear();
    }
}