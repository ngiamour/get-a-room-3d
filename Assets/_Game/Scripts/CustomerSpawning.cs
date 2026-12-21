using System;
using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using Random = UnityEngine.Random;

public class CustomerSpawning : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private CustomerAgent customerPrefab;

    [SerializeField] private RestaurantMenu restaurantMenu;
    [SerializeField] private RestaurantTable[] tables;
    [SerializeField] private Transform entrancePoint;
    [SerializeField] private Transform exitPoint;

    [Header("Setttings")]
    [SerializeField, Min(0.5f)] private float minSpawnInterval = 5f;
    [SerializeField, Min(0.5f)] private float maxSpawnInterval = 5f;
    [SerializeField, Min(1)] private int minGroupSize = 1;
    [SerializeField, Min(1)] private int maxGroupSize = 2;
    [SerializeField, Min(0.1f)] private float guestSpawnSpacing = 0.8f;

    [SerializeField] private OrderRegistry orderRegistry;
    
    public bool AcceptingCustomers { get; private set; }
    public bool IsSpawningGroup { get; private set; }

    public bool HasPendingCustomers => IsSpawningGroup || GetComponentInChildren<CustomerAgent>(true) != null;

    public void SetAcceptingCustomers(bool accepting)
    {
        AcceptingCustomers = accepting;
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

        if (!NavMesh.SamplePosition(
                entrancePoint.position,
                out NavMeshHit spawnHit,
                0.3f,
                NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(
                exitPoint.position,
                out NavMeshHit exitHit,
                0.3f,
                NavMesh.AllAreas))
        {
            Debug.LogWarning(
                "Entrance or exit is outside NavMesh."
            );

            yield break;
        }
        
        foreach (RestaurantTable table in tables)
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
                    spawnHit.position,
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
                    exitHit.position,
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
}
