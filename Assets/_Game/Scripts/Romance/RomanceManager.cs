using System.Collections.Generic;
using UnityEngine;

public class RomanceManager : MonoBehaviour
{
    [Header("Compatibility")]
    [SerializeField, Range(0f, 1f)]
    private float compatiblePairChance = 0.65f;

    [Header("Tension")]
    [SerializeField, Min(0f)]
    private float minGrowthPerSecond = 1.5f;

    [SerializeField, Min(0f)]
    private float maxGrowthPerSecond = 4.5f;

    [Header("Detection")]
    [SerializeField, Min(0.1f)]
    private float scanInterval = 0.5f;

    private float nextScanTime;

    private readonly Dictionary<(CustomerAgent, CustomerAgent), RomancePair> pairs =
        new Dictionary<(CustomerAgent, CustomerAgent), RomancePair>();

    private readonly HashSet<(CustomerAgent, CustomerAgent)> currentPairs =
        new HashSet<(CustomerAgent, CustomerAgent)>();

    private readonly List<(CustomerAgent, CustomerAgent)> expiredPairs =
        new List<(CustomerAgent, CustomerAgent)>();

    public IReadOnlyCollection<RomancePair> ActivePairs =>
        pairs.Values;

    [Header("Calm Period")]
    [SerializeField, Min(0f)]
    private float minCalmTime = 5f;

    [SerializeField, Min(0f)]
    private float maxCalmTime = 12f;

    [Header("Incident Settings")]

    [SerializeField, Min(0.1f)]
    private float incidentCheckInterval = 5f;

    [SerializeField, Range(0f, 1f)]
    private float baseIncidentChance = 0.04f;

    [SerializeField, Range(0f, 1f)]
    private float maxIncidentChance = 0.22f;

    private float nextIncidentCheckTime;
    
    [SerializeField] private RomanceIncidentRule[] incidentRules;

    [Header("Incident Recovery")]

    [SerializeField, Min(0f)] private float minCooldown = 6f;

    [SerializeField, Min(0f)] private float maxCooldown = 12f;

    [Header("Violations")]
    [SerializeField]
    private ViolationMeter violationMeter;

    private readonly HashSet<CustomerAgent> busyCustomers =
        new HashSet<CustomerAgent>();

    private void Update()
    {
        if (Time.time >= nextScanTime)
        {
            RefreshPairs();

            nextScanTime = Time.time + scanInterval;
        }

        float minGrowth = Mathf.Min(
            minGrowthPerSecond,
            maxGrowthPerSecond
        );

        float maxGrowth = Mathf.Max(
            minGrowthPerSecond,
            maxGrowthPerSecond
        );

        busyCustomers.Clear();

        foreach (RomancePair pair in pairs.Values)
        {
            if (!pair.IsEligible)
                continue;

            if (pair.IsAnyoneEating)
            {
                if (pair.Incident != null)
                {
                    pair.EndIncident(SampleRange(minCooldown, maxCooldown));
                }
                continue;
            }

            if (pair.Incident != null)
            {
                int penalty = pair.Incident.Tick(
                    Time.deltaTime
                );

                if (penalty > 0 && violationMeter != null)
                {
                    violationMeter.AddViolation(penalty);
                }

                busyCustomers.Add(pair.First);
                busyCustomers.Add(pair.Second);

                continue;
            }

            pair.UpdateTension(
                Time.deltaTime,
                minGrowth,
                maxGrowth
            );
        }

        if (Time.time < nextIncidentCheckTime)
            return;

        nextIncidentCheckTime =
            Time.time + incidentCheckInterval;

        foreach (RomancePair pair in pairs.Values)
        {
            if (!pair.CanStartIncident ||
                busyCustomers.Contains(pair.First) ||
                busyCustomers.Contains(pair.Second))
                continue;

            float chance = Mathf.Lerp(
                baseIncidentChance,
                maxIncidentChance,
                pair.Tension / 100f
            );

            chance *= Mathf.Lerp(
                0.5f,
                1f,
                pair.Compatibility
            );

            if (Random.value >= chance)
                continue;

            RomanceIncidentRule rule = ChooseRule();

            if (pair.TryStartIncident(rule))
            {
                busyCustomers.Add(pair.First);
                busyCustomers.Add(pair.Second);
            }
        }
    }
    
    private float SampleRange(float minimum, float maximum)
    {
        return Random.Range(
            Mathf.Min(minimum, maximum),
            Mathf.Max(minimum, maximum)
        );
    }

    private RomanceIncidentRule ChooseRule()
    {
        if (incidentRules == null)
            return null;

        float totalWeight = 0f;

        foreach (RomanceIncidentRule rule in incidentRules)
        {
            if (rule != null)
            {
                totalWeight += Mathf.Max(0f, rule.selectionWeight);
            }
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.Range(0f, totalWeight);
        RomanceIncidentRule lastValidRule = null;

        foreach (RomanceIncidentRule rule in incidentRules)
        {
            if(rule == null || rule.selectionWeight <= 0f)
                continue;
            lastValidRule = rule;
            if (roll < rule.selectionWeight)
                return rule;

            roll -= rule.selectionWeight;
        }

        return lastValidRule;
    }

    private void RefreshPairs()
    {
        currentPairs.Clear();

        RestaurantTable[] tables =
            FindObjectsByType<RestaurantTable>();

        foreach (RestaurantTable table in tables)
        {
            if (table.gameObject.scene != gameObject.scene)
                continue;

            for (int i = 0; i < table.Capacity; i++)
            {
                CustomerAgent first =
                    table.GetSeat(i)?.Guest;

                if (first == null || !first.IsSeated)
                    continue;

                for (int j = i + 1; j < table.Capacity; j++)
                {
                    CustomerAgent second =
                        table.GetSeat(j)?.Guest;

                    if (second == null ||
                        !second.IsSeated ||
                        first == second)
                        continue;

                    RegisterPair(first, second);
                }
            }
        }

        expiredPairs.Clear();

        foreach (var entry in pairs)
        {
            if (!currentPairs.Contains(entry.Key))
                expiredPairs.Add(entry.Key);
        }

        foreach (var key in expiredPairs)
        {
            pairs.Remove(key);
        }
    }

    private void RegisterPair(
        CustomerAgent first,
        CustomerAgent second)
    {
        var key = (first, second);
        if (pairs.ContainsKey((second, first)))
        {
            key = (second, first);
        }

        currentPairs.Add(key);

        if (pairs.ContainsKey(key))
            return;

        bool compatible =
            compatiblePairChance >= 1f ||
            (compatiblePairChance > 0f &&
             Random.value < compatiblePairChance);

        float compatibility = compatible
            ? Random.Range(0.15f, 1f)
            : 0f;

        pairs.Add(
            key,
            new RomancePair(
                first,
                second,
                compatibility,
                SampleRange(minCalmTime, maxCalmTime)));
    }
    
    public bool TryInterrupt(CustomerAgent customer)
    {
        if (customer == null || !customer.IsSeated)
            return false;

        foreach (RomancePair pair in pairs.Values)
        {
            if (!pair.IsEligible ||
                pair.IsAnyoneEating ||
                pair.Incident == null)
                continue;

            if (pair.First != customer &&
                pair.Second != customer)
                continue;

            pair.EndIncident(
                SampleRange(minCooldown, maxCooldown)
            );

            return true;
        }

        return false;
    }
}