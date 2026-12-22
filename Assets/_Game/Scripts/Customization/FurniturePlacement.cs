using System;
using UnityEngine;
using Unity.AI.Navigation;

public class FurniturePlacement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RestaurantDayController day;
    [SerializeField] private CustomerSpawning customerSpawning;
    [SerializeField] private NavMeshSurface navMeshSurface;
    [SerializeField] private FurnitureInventory furnitureInventory;

    private FurnitureDefinition reservedDefinition;
    public FurnitureObject MovingFurniture => movingFurniture;
    public bool IsPlacingFromInventory => reservedDefinition != null;

    [Header("Build Area")]
    [SerializeField] private Transform buildAreaCenter;
    [SerializeField] private Vector2 buildAreaSize =
        new Vector2(20f, 20f);

    [Header("Placement")]
    [SerializeField, Min(0f)] private float gridSize = 0.5f;
    [SerializeField] private float rotationStep = 90f;
    [SerializeField] private LayerMask blockerMask = ~0;
    [SerializeField] private Collider[] floorColliders;

    private FurnitureObject movingFurniture;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    public bool IsMoving => movingFurniture != null;

    public string Status { get; private set; }

    public bool BeginMove(FurnitureObject furniture)
    {
        if (furniture == null || IsMoving)
            return false;

        RestaurantTable table =
            furniture.GetComponent<RestaurantTable>();

        if (table != null && table.HasReservations)
        {
            Status = "Furniture is occupied";
            return false;
        }

        Physics.SyncTransforms();

        Vector3 center =
            furniture.PlacementCenter + Vector3.up * 0.5f;

        Vector3 halfExtents =
            furniture.PlacementHalfExtents + Vector3.up * 0.5f;

        Collider[] nearby = Physics.OverlapBox(
            center,
            halfExtents,
            furniture.transform.rotation,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        if (furniture.GetComponentInChildren<CarryableItem>(true)
            != null)
        {
            Status = "Clear furniture before moving";
            return false;
        }

        foreach (Collider hit in nearby)
        {
            if (hit.GetComponentInParent<CarryableItem>() != null)
            {
                Status = "Clear furniture before moving";
                return false;
            }
        }

        movingFurniture = furniture;

        originalPosition = furniture.transform.position;
        originalRotation = furniture.transform.rotation;

        Status = "Move furniture";

        return true;
    }

    public void UpdatePreview(Ray ray)
    {
        if (!IsMoving)
            return;

        Plane plane = new Plane(
            Vector3.up,
            buildAreaCenter.position
        );

        if (!plane.Raycast(ray, out float distance))
            return;

        Vector3 position = ray.GetPoint(distance);

        if (gridSize > 0f)
        {
            Vector3 origin = buildAreaCenter.position;

            position.x = origin.x + Mathf.Round(
                (position.x - origin.x) / gridSize
            ) * gridSize;

            position.z = origin.z + Mathf.Round(
                (position.z - origin.z) / gridSize
            ) * gridSize;
        }

        position.y = originalPosition.y;

        movingFurniture.transform.position = position;

        Physics.SyncTransforms();

        bool valid = ValidatePlacement(out string reason);

        movingFurniture.SetHighlight(
            valid ? Color.green : Color.red
        );

        Status = valid
            ? "Click to place | R to rotate"
            : reason;
    }

    public void Rotate()
    {
        if (!IsMoving)
            return;

        movingFurniture.transform.Rotate(
            Vector3.up,
            rotationStep,
            Space.World
        );
    }

    private bool ValidatePlacement(out string reason)
    {
        Vector3 center = movingFurniture.PlacementCenter;
        Vector3 half = movingFurniture.PlacementHalfExtents;
        Quaternion rotation = movingFurniture.transform.rotation;

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = center + rotation *
                    new Vector3(half.x * x, 0f, half.z * z);

                Vector3 offset = corner - buildAreaCenter.position;

                if (Mathf.Abs(offset.x) > buildAreaSize.x * 0.5f ||
                    Mathf.Abs(offset.z) > buildAreaSize.y * 0.5f)
                {
                    reason = "Outside build area";
                    return false;
                }
            }
        }

        Collider[] overlaps = Physics.OverlapBox(
            center,
            half,
            rotation,
            blockerMask,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider hit in overlaps)
        {
            if (hit.transform == movingFurniture.transform ||
                hit.transform.IsChildOf(movingFurniture.transform))
                continue;

            if (Array.IndexOf(floorColliders, hit) >= 0)
                continue;

            reason = "Placement obstructed";
            return false;
        }

        reason = "";
        return true;
    }

    public bool BeginPlaceFromInventory(FurnitureDefinition definition)
    {
        if (IsMoving)
            return false;

        if (definition == null || definition.Prefab == null)
        {
            Status = "Invalid furniture definition";
            return false;
        }

        if (!furnitureInventory.TryTake(definition))
        {
            Status = "No furniture available";
            return false;
        }

        reservedDefinition = definition;
        Vector3 pos = buildAreaCenter.position + Vector3.up * definition.FloorOffset;

        movingFurniture = Instantiate(definition.Prefab,
            pos,
            Quaternion.identity);

        originalPosition = pos;
        originalRotation = Quaternion.identity;

        Status = "Place furniture";

        return true;
    }

    public bool TryStoreMovingFurniture()
    {
        if (!IsMoving)
            return false;

        if (IsPlacingFromInventory)
        {
            Status = "Right-click to cancel placement";
            return false;
        }

        FurnitureDefinition definition = movingFurniture.Definition;

        if (definition == null || definition.Prefab == null)
        {
            Status = "Furniture definition missing";
            return false;
        }

        FurnitureObject furniture = movingFurniture;
        movingFurniture = null;
        
        furniture.SetSelected(false);
        furniture.gameObject.SetActive(false);
        
        Destroy(furniture.gameObject);
        
        furnitureInventory.Add(definition);
        
        Physics.SyncTransforms();
        navMeshSurface.BuildNavMesh();
        
        day.RequestLayoutValidation();

        Status = "Furniture returned to inventory";

        return true;
    }

    public bool TryCommit()
    {
        if (!IsMoving)
            return false;

        Physics.SyncTransforms();

        if (!ValidatePlacement(out string reason))
        {
            Status = reason;
            return false;
        }

        navMeshSurface.BuildNavMesh();

        if (!customerSpawning.ValidateLayout(out reason))
        {
            CancelMove();

            Physics.SyncTransforms();
            navMeshSurface.BuildNavMesh();

            day.RequestLayoutValidation();

            Status = "Placement rejected: " + reason;
            return false;
        }

        movingFurniture.SetSelected(true);
        movingFurniture = null;

        reservedDefinition = null;

        day.RequestLayoutValidation();

        Status = "Furniture placed";

        return true;
    }

    public void CancelMove()
    {
        if (!IsMoving)
            return;

        if (IsPlacingFromInventory)
        {
            FurnitureDefinition definition = reservedDefinition;
            movingFurniture.SetSelected(false);
            movingFurniture.gameObject.SetActive(false);
            
            Destroy(movingFurniture.gameObject);

            movingFurniture = null;
            reservedDefinition = null;
            
            furnitureInventory.Add(definition);
        }
        else
        {
            RestoreOriginalPosition();
            
            movingFurniture.SetSelected(true);
            movingFurniture = null;
        }
        
        Physics.SyncTransforms();
        day.RequestLayoutValidation();
        Status = "Move cancelled";
    }

    private void RestoreOriginalPosition()
    {
        movingFurniture.transform.SetPositionAndRotation(
            originalPosition,
            originalRotation
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (buildAreaCenter == null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireCube(
            buildAreaCenter.position,
            new Vector3(
                buildAreaSize.x,
                0.05f,
                buildAreaSize.y
            )
        );
    }
}