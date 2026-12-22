using UnityEngine;

public class IngredientDispenser : MonoBehaviour, IInteractible
{
    [SerializeField] private ItemDefinition item;

    public string GetPrompt(PlayerInteractor player)
    {
        if (item == null)
            return "";
        if (!player.HasFreeInventorySlot)
            return "Inventory full";

        return "Take " + item.DisplayName;
    }

    public void Interact(PlayerInteractor player)
    {
        if (!player.HasFreeInventorySlot)
            return;
        if(item == null || item.WorldPrefab == null)
            return;

        CarryableItem spawnedItem = Instantiate(
            item.WorldPrefab,
            transform.position,
            Quaternion.identity);

        if (!player.TryPickUp(spawnedItem))
        {
            Destroy(spawnedItem.gameObject);
        }
    }
}
