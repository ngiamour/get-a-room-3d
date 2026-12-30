using System.Collections.Generic;
using UnityEngine;

public class RomanceManager : MonoBehaviour
{
    [Header("Compatibility")]
    [SerializeField, Range(0f, 1f)]
    private float compatiblePairChance = 0.65f;

    [Header("Detection")]
    [SerializeField, Min(0.1f)]
    private float scanInterval = 0.5f;

    [Header("Incident Settings")]
    [SerializeField, Range(0f, 1f)]
    private float initialIncidentChance = 0.35f;

    [SerializeField, Range(0f, 1f)]
    private float incidentChance = 0.28f;

    [SerializeField, Min(0.1f)]
    private float minIncidentCheckInterval = 4f;

    [SerializeField, Min(0.1f)]
    private float maxIncidentCheckInterval = 7f;

    [SerializeField, Range(0f, 1f)]
    private float oneEatingMultiplier = 0.35f;

    [SerializeField] private RomanceIncidentRule[] incidentRules;

    private float nextScanTime;

    private readonly Dictionary<(CustomerAgent, CustomerAgent), RomancePair> pairs =
        new Dictionary<(CustomerAgent, CustomerAgent), RomancePair>();

    private readonly HashSet<(CustomerAgent, CustomerAgent)> currentPairs =
        new HashSet<(CustomerAgent, CustomerAgent)>();

    private readonly List<(CustomerAgent, CustomerAgent)> expiredPairs =
        new List<(CustomerAgent, CustomerAgent)>();

    public IReadOnlyCollection<RomancePair> ActivePairs =>
        pairs.Values;

    [Header("Incident Recovery")]

    [SerializeField, Min(0f)] private float minCooldown = 6f;

    [SerializeField, Min(0f)] private float maxCooldown = 12f;

    [Header("Food Interruption")] [SerializeField, Min(0f)]
    private float minFoodCooldown;

    [SerializeField, Min(0f)] private float maxFoodCooldown = 8f;

    [Header("Violations")]
    [SerializeField]
    private ViolationMeter violationMeter;

    private readonly HashSet<CustomerAgent> busyCustomers =
        new HashSet<CustomerAgent>();
    
    private readonly HashSet<CustomerAgent> smilingCustomers =
        new HashSet<CustomerAgent>();

    private void Update()
    {
        if (Time.time >= nextScanTime)
        {
            RefreshPairs();

            nextScanTime = Time.time + scanInterval;
        }
        busyCustomers.Clear();

        foreach (RomancePair pair in pairs.Values)
        {
            if (!pair.IsEligible)
                continue;

            pair.UpdateCoolDown(Time.deltaTime);
            bool startedEating = pair.UpdateEatingState();

            if (pair.Incident == null)
                continue;

            if (startedEating || pair.AreBothEating)
            {
                pair.EndIncident(SampleRange(minFoodCooldown, maxFoodCooldown));
                continue;
            }

            int penalty = pair.Incident.Tick(Time.deltaTime);
            if (penalty > 0 && violationMeter != null)
                violationMeter.AddViolation(penalty);

            busyCustomers.Add(pair.First);
            busyCustomers.Add(pair.Second);
        }

        foreach (RomancePair pair in pairs.Values)
        {
            if (!pair.CanStartIncident ||
                busyCustomers.Contains(pair.First) ||
                busyCustomers.Contains(pair.Second))
                continue;

            if(Time.time < pair.NextIncidentCheckTime)
                continue;

            float chance = pair.HasRolledForIncident
                ? incidentChance
                : initialIncidentChance;
            
            pair.ScheduleNextRoll(
                Time.time + SampleRange(
                    minIncidentCheckInterval,
                    maxIncidentCheckInterval
                )
            );
            chance *= Mathf.Lerp(
                0.5f,
                1f,
                pair.Compatibility
            );

            if (pair.IsAnyoneEating)
                chance *= oneEatingMultiplier;

            if (Random.value >= Mathf.Clamp01(chance))
                continue;

            RomanceIncidentRule rule = ChooseRule();

            if (pair.TryStartIncident(rule))
            {
                busyCustomers.Add(pair.First);
                busyCustomers.Add(pair.Second);
            }
        }
        UpdateRomanceExpressions();
    }
    
    private void UpdateRomanceExpressions()
    {
        foreach (CustomerAgent customer in smilingCustomers)
        {
            if (customer != null && !busyCustomers.Contains(customer))
            {
                customer.GetComponent<CustomerFacialExpressionDriver>()
                    ?.SetExpression(
                        CustomerFacialExpressionDriver.Expression.Neutral
                    );
            }
        }

        foreach (CustomerAgent customer in busyCustomers)
        {
            if (customer != null && !smilingCustomers.Contains(customer))
            {
                customer.GetComponent<CustomerFacialExpressionDriver>()
                    ?.SetExpression(
                        CustomerFacialExpressionDriver.Expression.Smile01
                    );
            }
        }

        smilingCustomers.Clear();
        smilingCustomers.UnionWith(busyCustomers);
    }

    private void OnDisable()
    {
        foreach (CustomerAgent customer in smilingCustomers)
        {
            if (customer != null)
            {
                customer.GetComponent<CustomerFacialExpressionDriver>()
                    ?.SetExpression(
                        CustomerFacialExpressionDriver.Expression.Neutral
                    );
            }
        }

        smilingCustomers.Clear();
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

        foreach (RestaurantTable table in RestaurantTable.ActiveTables)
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
                compatibility));
    }
    
    public bool TryInterrupt(CustomerAgent customer)
    {
        if (customer == null || !customer.IsSeated)
            return false;

        foreach (RomancePair pair in pairs.Values)
        {
            if (!pair.IsEligible ||
                pair.Incident == null)
                continue;

            if (pair.First != customer &&
                pair.Second != customer)
                continue;

            pair.EndIncident(
                SampleRange(minCooldown, maxCooldown)
            );

            pair.First.GetComponent<CustomerFacialExpressionDriver>()
                ?.PlayReaction(
                    CustomerFacialExpressionDriver.Expression.Surprised,
                    1.5f
                );

            pair.Second.GetComponent<CustomerFacialExpressionDriver>()
                ?.PlayReaction(
                    CustomerFacialExpressionDriver.Expression.Surprised,
                    1.5f
                );

            return true;
        }

        return false;
    }
}