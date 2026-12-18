using System;
using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class CustomerSpawning : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private CustomerAgent customerPrefab;

    [SerializeField] private RestaurantMenu restaurantMenu;
    [SerializeField] private RestaurantTable[] tables;
    [SerializeField] private Transform entrancePoint;
    [SerializeField] private Transform exitPoint;

    [Header("Setttings")] [SerializeField] private float spawnInterval = 5f;
    [SerializeField, Min(1)] private int minGroupSize = 1;
    [SerializeField, Min(1)] private int maxGroupSize = 2;
    [SerializeField, Min(0.1f)] private float guestSpawnSpacing = 0.8f;

    [SerializeField] private OrderRegistry orderRegistry;

    private IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            yield return TrySpawnGroup();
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
                !table.TryReserve(groupSize))
                continue;

            for (int i = 0; i < groupSize; i++)
            {
                CustomerAgent customer = Instantiate(
                    customerPrefab,
                    spawnHit.position,
                    entrancePoint.rotation,
                    transform
                );

                customer.Order.SetContext(
                    orderRegistry,
                    table,
                    i+1
                    );
                
                customer.Initialize(
                    table,
                    table.GetSeat(i),
                    exitHit.position,
                    restaurantMenu
                );

                if (i < groupSize - 1)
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
