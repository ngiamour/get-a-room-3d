using System;
using UnityEngine;
using UnityEngine.AI;
using System.Collections;
public class CustomerSpawning : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CustomerAgent customerPrefab;
    [SerializeField] private RestaurantTable[] tables;
    [SerializeField] private Transform entrancePoint;
    [SerializeField] private Transform exitPoint;

    [Header("Setttings")]
    [SerializeField] private float spawnInterval = 5f;

    private IEnumerator Start()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            TrySpawnPair();
        }
    }

    private void TrySpawnPair()
    {
        Vector3[] spawnPositions = new Vector3[2];
        Vector3[] exitPositions = new Vector3[2];

        for (int i = 0; i < 2; i++)
        {
            float offset = i == 0 ? -0.45f : 0.45f;

            Vector3 spawn = entrancePoint.position + entrancePoint.right * offset;
            Vector3 exit = exitPoint.position + exitPoint.right * offset;

            if (!NavMesh.SamplePosition(spawn, out NavMeshHit spawnHit, 0.3f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(exit, out NavMeshHit exitHit, 0.3f, NavMesh.AllAreas))
            {
                Debug.LogWarning("Entrance or exit is outside NavMesh");
                return;
            }

            spawnPositions[i] = spawnHit.position;
            exitPositions[i] = exitHit.position;
        }

        foreach (RestaurantTable table in tables)
        {
            if(table == null || !table.TryReserve())
                continue;

            for (int i = 0; i < 2; i++)
            {
                CustomerAgent customer =
                    Instantiate(customerPrefab, spawnPositions[i], entrancePoint.rotation, transform);
                customer.Initialize(table, table.GetSeat(i),exitPositions[i]);
            }
            return;
        }
    }
}
