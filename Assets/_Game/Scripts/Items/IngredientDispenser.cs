using UnityEngine;

public class IngredientDispenser : MonoBehaviour, IInteractible
{
    [SerializeField] private ItemDefinition item;

    public string GetPrompt(PlayerInteractor player)
    {
        if (item == null)
            return "";
        if (player.HeldItem != null)
            return "Your hands are full";

        return "Take " + item.DisplayName;
    }

    public void Interact(PlayerInteractor player)
    {
        if (player.HeldItem != null)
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
