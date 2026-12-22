using System;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class CarryableItem : MonoBehaviour, IInteractible
{
    [SerializeField] private string itemName = "Box";
    [SerializeField] private ItemDefinition definition;
    public ItemDefinition Definition => definition;

    private BoxCollider itemCollider;
    private Rigidbody itemRigidbody;

    public string ItemName =>
        definition != null
            ? definition.DisplayName
            : itemName;

    private void Awake()
    {
        itemCollider = GetComponent<BoxCollider>();
        itemRigidbody = GetComponent<Rigidbody>();
    }

    public string GetPrompt(PlayerInteractor player)
    {
        if (!player.HasFreeInventorySlot)
            return "Inventory full";
        
        return $"Pick up {ItemName}";
    }

    public void Interact(PlayerInteractor player)
    {
        player.TryPickUp(this);
    }

    public void PickUp(Transform holdPoint)
    {
        if (!itemRigidbody.isKinematic)
        {
            itemRigidbody.linearVelocity = Vector3.zero;
            itemRigidbody.angularVelocity = Vector3.zero;
        }

        itemRigidbody.isKinematic = true;
        itemRigidbody.useGravity = false;
        
        itemCollider.enabled = false;
        
        transform.SetParent(holdPoint, true);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Place(Transform placementPoint)
    {
        itemRigidbody.isKinematic = true;
        itemRigidbody.useGravity = false;
        
        transform.SetParent(placementPoint, true);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        itemCollider.enabled = true;
    }
    
    public void Release(
        Vector3 position,
        Quaternion rotation,
        Vector3 velocity)
    {
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(position, rotation);

        itemCollider.enabled = true;

        itemRigidbody.isKinematic = false;
        itemRigidbody.useGravity = true;

        itemRigidbody.linearVelocity = velocity;
        itemRigidbody.angularVelocity = Vector3.zero;
    }

    private Vector3 GetHalfExtents()
    {
        Vector3 scale = transform.lossyScale;

        scale = new Vector3(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z)
        );

        return Vector3.Scale(
            itemCollider.size * 0.5f,
            scale
        );
    }

    private Vector3 GetCenterOffset(Quaternion rotation)
    {
        return rotation * Vector3.Scale(
            itemCollider.center,
            transform.lossyScale
        );
    }

    public bool HasReleaseSpace(
        Vector3 position,
        Quaternion rotation)
    {
        Vector3 center =
            position + GetCenterOffset(rotation);

        return !Physics.CheckBox(
            center,
            GetHalfExtents(),
            rotation,
            ~0,
            QueryTriggerInteraction.Ignore
        );
    }

    public Vector3 GetPlacementPosition(
        RaycastHit hit,
        Quaternion rotation)
    {
        Vector3 half = GetHalfExtents();
        Vector3 normal = hit.normal;

        float supportDistance =
            Mathf.Abs(Vector3.Dot(
                normal, rotation * Vector3.right)) * half.x +
            Mathf.Abs(Vector3.Dot(
                normal, rotation * Vector3.up)) * half.y +
            Mathf.Abs(Vector3.Dot(
                normal, rotation * Vector3.forward)) * half.z;

        return hit.point +
               normal * (supportDistance + 0.02f) -
               GetCenterOffset(rotation);
    }
    

    // Update is called once per frame
    void Update()
    {
        
    }
}
