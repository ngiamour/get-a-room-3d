using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using Random = UnityEngine.Random;

public class CustomerSpawning : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private CustomerAgent customerPrefab;

    [SerializeField] private RestaurantMenu restaurantMenu;
    [SerializeField] private Transform entrancePoint;
    [SerializeField] private Transform exitPoint;

    [Header("Setttings")]
    [SerializeField, Min(0.5f)] private float minSpawnInterval = 5f;
    [SerializeField, Min(0.5f)] private float maxSpawnInterval = 5f;
    [SerializeField, Min(1)] private int minGroupSize = 1;
    [SerializeField, Min(1)] private int maxGroupSize = 2;
    [SerializeField, Min(0.1f)] private float guestSpawnSpacing = 0.8f;

    [SerializeField] private OrderRegistry orderRegistry;
    
    public RestaurantMenu Menu => restaurantMenu;
    public bool AcceptingCustomers { get; private set; }
    public bool IsSpawningGroup { get; private set; }

    public bool HasPendingCustomers => IsSpawningGroup || GetComponentInChildren<CustomerAgent>(true) != null;

    public void SetAcceptingCustomers(bool accepting)
    {
        AcceptingCustomers = accepting;
    }

    private List<RestaurantTable> GetActiveTables()
    {
        List<RestaurantTable> tables = new List<RestaurantTable>();

        foreach (RestaurantTable table in RestaurantTable.ActiveTables)
        {
            if(table == null || !table.isActiveAndEnabled || table.gameObject.scene != gameObject.scene)
                continue;
            
            tables.Add(table);
        }

        return tables;
    }

    private IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitUntil(() => AcceptingCustomers);
            float spawnDelay = Random.Range(Mathf.Min(minSpawnInterval, maxSpawnInterval),
                Mathf.Max(minSpawnInterval, maxSpawnInterval));
            while (AcceptingCustomers && spawnDelay > 0f)
            {
                yield return null;
                spawnDelay -= Time.deltaTime;
            }
            
            if(!AcceptingCustomers)
                continue;

            IsSpawningGroup = true;
            yield return TrySpawnGroup();
            IsSpawningGroup = false;
        }
    }

    private IEnumerator TrySpawnGroup()
    {
        int minimum = Mathf.Max(1, minGroupSize);
        int maximum = Mathf.Max(minimum, maxGroupSize);

        int groupSize = UnityEngine.Random.Range(
            minimum,
            maximum + 1
        );

        if (!TryGetNavigationEndpoints(out Vector3 spawnPosition, out Vector3 exitPosition, out _, out string reason))
        {
            Debug.LogWarning(reason);
            yield break;
        }
        
        foreach (RestaurantTable table in GetActiveTables())
        {
            if (table == null ||
                !table.TryReserve(
                    groupSize,
                    out RestaurantTable.Seat[] reservedSeats))
                continue;

            for (int i = 0; i < reservedSeats.Length; i++)
            {
                RestaurantTable.Seat assignedSeat =
                    reservedSeats[i];

                CustomerAgent customer = Instantiate(
                    customerPrefab,
                    spawnPosition,
                    entrancePoint.rotation,
                    transform
                );

                customer.Order.SetContext(
                    orderRegistry,
                    table,
                    table.GetSeatNumber(assignedSeat)
                );

                customer.Initialize(
                    table,
                    assignedSeat,
                    exitPosition,
                    restaurantMenu
                );

                if (i < reservedSeats.Length - 1)
                {
                    yield return new WaitForSeconds(
                        guestSpawnSpacing
                    );
                }
            }

            yield break;
        }

    }

    private bool TryGetNavigationEndpoints(
        out Vector3 spawnPosition,
        out Vector3 exitPosition,
        out NavMeshQueryFilter filter,
        out string reason)
    {
        spawnPosition = Vector3.zero;
        exitPosition = Vector3.zero;
        filter = default;
        reason = "";

        if (entrancePoint == null ||
            exitPoint == null ||
            customerPrefab == null)
        {
            reason = "Missing customer spawning references";
            return false;
        }

        NavMeshAgent prefabAgent =
            customerPrefab.GetComponent<NavMeshAgent>();

        if (prefabAgent == null)
        {
            reason = "Customer NavMeshAgent missing";
            return false;
        }

        filter = new NavMeshQueryFilter
        {
            agentTypeID = prefabAgent.agentTypeID,
            areaMask = prefabAgent.areaMask
        };

        if (!NavMesh.SamplePosition(
                entrancePoint.position,
                out NavMeshHit spawnHit,
                0.3f,
                filter))
        {
            reason = "Entrance is inaccessible";
            return false;
        }

        if (!NavMesh.SamplePosition(
                exitPoint.position,
                out NavMeshHit exitHit,
                0.3f,
                filter))
        {
            reason = "Exit is inaccessible";
            return false;
        }

        spawnPosition = spawnHit.position;
        exitPosition = exitHit.position;

        return true;
    }

    private bool HasCompletePath(Vector3 from, Vector3 to, NavMeshQueryFilter filter)
    {
        NavMeshPath path = new NavMeshPath();

        return NavMesh.CalculatePath(from, to, filter, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    public bool ValidateLayout(out string reason)
    {
        if (!TryGetNavigationEndpoints(out Vector3 entrance, out Vector3 exit, out NavMeshQueryFilter filter,
                out reason))
            return false;

        if (!HasCompletePath(entrance, exit, filter))
        {
            reason = "No path between entrance and exit";
            return false;
        }

        List<RestaurantTable> tables = GetActiveTables();

        if (tables.Count == 0)
        {
            reason = "No tables available";
            return false;
        }

        bool canSeatMinGroup = false;
        int minGroupSize = Mathf.Max(1, this.minGroupSize);
        foreach (RestaurantTable table in tables)
        {
            if (table.Capacity == 0)
            {
                reason = $"{table.name} has no seats";
                return false;
            }

            if (table.HasReservations)
            {
                reason = $"{table.name} still has reserved seats";
                return false;
            }

            for (int i = 0; i < table.Capacity; i++)
            {
                RestaurantTable.Seat seat = table.GetSeat(i);

                if (seat == null || seat.seatPose == null || seat.approachPoint == null)
                {
                    reason = $"{table.name}: invalid seat {i + 1}";
                    return false;
                }

                if (!NavMesh.SamplePosition(seat.approachPoint.position, out NavMeshHit hit, 0.35f, filter))
                {
                    reason = $"{table.name}: seat {i + 1} is inaccessible";
                    return false;
                }

                if (!HasCompletePath(entrance, hit.position, filter) || !HasCompletePath(hit.position, exit, filter))
                {
                    reason = $"{table.name}: blocked path to seat {i + 1}";
                    return false;
                }
            }

            if (table.AvailableSeats >= minGroupSize)
                canSeatMinGroup = true;
        }

        if (!canSeatMinGroup)
        {
            reason = $"No table can seat a group of {minGroupSize}";
            return false;
        }

        reason = "";
        return true;
    }
}
