using UnityEngine;

[CreateAssetMenu(menuName = "Restaurant/Furniture Definition")]
public class FurnitureDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private FurnitureObject prefab;
    [SerializeField] private float floorOffset;

    public string Id => id;
    public string DisplayName => displayName;
    public FurnitureObject Prefab => prefab;
    public float FloorOffset => floorOffset;
}
