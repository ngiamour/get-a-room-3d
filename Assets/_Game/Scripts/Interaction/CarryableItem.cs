using System;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(BoxCollider))]
public class CarryableItem : MonoBehaviour, IInteractible
{
    [SerializeField] private string itemName = "Box";
    [SerializeField] private ItemDefinition definition;
    public ItemDefinition Definition => definition;

    private BoxCollider itemCollider;

    public string ItemName =>
        definition != null
            ? definition.DisplayName
            : itemName;

    private void Awake()
    {
        itemCollider = GetComponent<BoxCollider>();
    }

    public string GetPrompt(PlayerInteractor player)
    {
        if (player.HeldItem != null)
            return "";
        return $"Pick up {ItemName}";
    }

    public void Interact(PlayerInteractor player)
    {
        player.TryPickUp(this);
    }

    public void PickUp(Transform holdPoint)
    {
        itemCollider.enabled = false;
        
        transform.SetParent(holdPoint, true);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Place(Transform placementPoint)
    {
        transform.SetParent(placementPoint, true);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        itemCollider.enabled = true;
    }
    

    // Update is called once per frame
    void Update()
    {
        
    }
}
