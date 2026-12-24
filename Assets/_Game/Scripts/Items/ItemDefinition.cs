using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Get A Room/Items/Item Definition")]
public class ItemDefinition : ScriptableObject
{
    [Header("General")]
    [SerializeField] private string displayName;

    [Header("Visuals")]
    [SerializeField] private Sprite icon;
    [SerializeField] private CarryableItem worldPrefab;
    
    [Header("Physics")]
    [SerializeField, Min(0.1f)]
    private float throwSpeedMultiplier = 1f;

    [SerializeField, Min(0f)]
    private float throwSpinMultiplier = 1f;

    public string DisplayName => displayName;
    public Sprite Icon => icon;
    public CarryableItem WorldPrefab => worldPrefab;
    
    public float ThrowSpeedMultiplier =>
        throwSpeedMultiplier;

    public float ThrowSpinMultiplier =>
        throwSpinMultiplier;
}
