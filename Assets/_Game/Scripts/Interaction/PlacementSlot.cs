using UnityEngine;

public class PlacementSlot : MonoBehaviour, IInteractible
{
    [SerializeField] private Transform placementPoint;

    public string GetPrompt(PlayerInteractor player)
    {
        if (player.HeldItem == null || placementPoint == null || placementPoint.childCount > 0)
            return "";

        return $"Place {player.HeldItem.ItemName}";
    }

    public void Interact(PlayerInteractor player)
    {
        player.TryPlace(placementPoint);
    }
    
}
