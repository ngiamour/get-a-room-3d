using System.Collections.Generic;
using UnityEngine;

public class FurnitureObject : MonoBehaviour
{
    [SerializeField] private string displayName;

    [SerializeField] private Color selectionColor =
        new Color(1f, 0.75f, 0.2f);

    [Header("Placement Footprint")]
    [SerializeField] private Vector3 placementCenter =
        new Vector3(0f, 0.6f, 0f);
    
    [SerializeField] private Vector3 placementSize = new Vector3(3f, 1.2f, 2f);

    [SerializeField] private FurnitureDefinition definition;
    public FurnitureDefinition Definition => definition;
    public Vector3 PlacementCenter =>
        transform.TransformPoint(placementCenter);

    public Vector3 PlacementHalfExtents => Vector3.Scale(placementSize * 0.5f, new Vector3(
        Mathf.Abs(transform.lossyScale.x),
        Mathf.Abs(transform.lossyScale.y),
        Mathf.Abs(transform.lossyScale.z)
    ));

    public string DisplayName =>
        definition != null
            ? definition.DisplayName
            : gameObject.name;

    private readonly Dictionary<Renderer, MaterialPropertyBlock>
        originalBlocks =
            new Dictionary<Renderer, MaterialPropertyBlock>();

    public void SetSelected(bool selected)
    {
        if (selected)
        {
            SetHighlight(selectionColor);
            return;
        }
        foreach (var entry in originalBlocks)
        {
            if (entry.Key != null)
                entry.Key.SetPropertyBlock(entry.Value);
        }

        originalBlocks.Clear();
    }
    
    public void SetHighlight(Color color)
    {
        foreach (MeshRenderer renderer
                 in GetComponentsInChildren<MeshRenderer>())
        {
            if (!originalBlocks.ContainsKey(renderer))
            {
                MaterialPropertyBlock original =
                    new MaterialPropertyBlock();

                renderer.GetPropertyBlock(original);
                originalBlocks.Add(renderer, original);
            }

            MaterialPropertyBlock highlight =
                new MaterialPropertyBlock();

            renderer.GetPropertyBlock(highlight);

            highlight.SetColor("_BaseColor", color);
            highlight.SetColor("_Color", color);

            renderer.SetPropertyBlock(highlight);
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.DrawWireCube(placementCenter, placementSize);

        Gizmos.matrix = Matrix4x4.identity;
    }

    private void OnDisable()
    {
        SetSelected(false);
    }
}