using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Get A Room/Items/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [Header("General")]
    [SerializeField] private string displayName;

    [Header("Visuals")]
    [SerializeField] private Sprite icon;
    [SerializeField] private CarryableItem worldPrefab;

    public string DisplayName => displayName;
    public Sprite Icon => icon;
    public CarryableItem WorldPrefab => worldPrefab;
}
