using System;
using System.Collections.Generic;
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
    [SerializeField] private BuildZone[] buildZones;

    private readonly List<Rect> uncoveredAreas = new List<Rect>();
    private readonly List<Rect> remainingAreas = new List<Rect>();

    [Header("Placement")]
    [SerializeField, Min(0f)] private float gridSize = 0.5f;
    [SerializeField] private float rotationStep = 90f;
    [SerializeField] private LayerMask blockerMask = ~0;
    [SerializeField] private Collider[] floorColliders;
    
    private bool wasNavigationValid;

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

        foreach (RecipeStation station in furniture.GetComponentsInChildren<RecipeStation>(true))
        {
            if (station.HasActiveBatch)
            {
                Status = "Clear cooking station before moving";
                return false;
            }
        }
        {
            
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
        
        wasNavigationValid =
            customerSpawning.ValidateLayout(out _);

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
            if (!IsWithinBuildZones(center, half, rotation))
            {
                reason = "Outside build area";
                return false;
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
        
        wasNavigationValid =
            customerSpawning.ValidateLayout(out _);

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
    
    private bool IsWithinBuildZones(
    Vector3 center,
    Vector3 half,
    Quaternion rotation)
{
    Vector3 right = rotation * Vector3.right;
    Vector3 forward = rotation * Vector3.forward;
    Vector3 up = rotation * Vector3.up;

    float extentX =
        Mathf.Abs(right.x) * half.x +
        Mathf.Abs(forward.x) * half.z +
        Mathf.Abs(up.x) * half.y;

    float extentZ =
        Mathf.Abs(right.z) * half.x +
        Mathf.Abs(forward.z) * half.z +
        Mathf.Abs(up.z) * half.y;

    uncoveredAreas.Clear();
    remainingAreas.Clear();

    uncoveredAreas.Add(Rect.MinMaxRect(
        center.x - extentX,
        center.z - extentZ,
        center.x + extentX,
        center.z + extentZ
    ));

    List<Rect> uncovered = uncoveredAreas;
    List<Rect> remaining = remainingAreas;

    foreach (BuildZone zone in buildZones)
    {
        if (zone == null || !zone.isActiveAndEnabled)
            continue;

        remaining.Clear();

        foreach (Rect area in uncovered)
            SubtractArea(area, zone.WorldRect, remaining);

        List<Rect> swap = uncovered;
        uncovered = remaining;
        remaining = swap;

        if (uncovered.Count == 0)
            return true;
    }

    return false;
}

private void SubtractArea(
    Rect area,
    Rect zone,
    List<Rect> remaining)
{
    float left = Mathf.Max(area.xMin, zone.xMin);
    float right = Mathf.Min(area.xMax, zone.xMax);
    float bottom = Mathf.Max(area.yMin, zone.yMin);
    float top = Mathf.Min(area.yMax, zone.yMax);

    if (left >= right || bottom >= top)
    {
        remaining.Add(area);
        return;
    }

    AddRemainingRect(
        area.xMin, area.yMin, left, area.yMax, remaining);

    AddRemainingRect(
        right, area.yMin, area.xMax, area.yMax, remaining);

    AddRemainingRect(
        left, area.yMin, right, bottom, remaining);

    AddRemainingRect(
        left, top, right, area.yMax, remaining);
}

private void AddRemainingRect(
    float xMin,
    float yMin,
    float xMax,
    float yMax,
    List<Rect> remaining)
{
    const float tolerance = 0.0001f;

    if (xMax - xMin > tolerance &&
        yMax - yMin > tolerance)
    {
        remaining.Add(Rect.MinMaxRect(
            xMin, yMin, xMax, yMax
        ));
    }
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

        if (!customerSpawning.ValidateLayout(out reason) &&
            wasNavigationValid)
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
}