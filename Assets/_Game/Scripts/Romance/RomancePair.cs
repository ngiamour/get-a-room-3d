using Unity.Mathematics;
using UnityEngine;

public class RomancePair
{
    public CustomerAgent First { get; }
    public CustomerAgent Second { get; }
    
    public float Compatibility { get; }
    public float Tension { get; private set; }
    
    public float CalmRemaining { get; private set; }
    public RomanceIncident Incident { get; private set; }

    public bool CanStartIncident =>
        IsEligible &&
        IsCompatible &&
        !IsAnyoneEating &&
        Incident == null &&
        CalmRemaining <= 0f;

    public bool IsCompatible => Compatibility > 0f;
    
    public bool IsAnyoneEating =>
        (First != null &&
         First.Order != null &&
         First.Order.State == CustomerOrder.OrderState.Eating)
        ||
        (Second != null &&
         Second.Order != null &&
         Second.Order.State == CustomerOrder.OrderState.Eating);

    public bool IsEligible =>
        First != null &&
        Second != null &&
        First.IsSeated &&
        Second.IsSeated &&
        First.CurrentTable != null &&
        First.CurrentTable == Second.CurrentTable;

    public RomancePair(CustomerAgent first, CustomerAgent second, float compatibility, float calmDelay)
    {
        First = first;
        Second = second;
        
        Compatibility = Mathf.Clamp01(compatibility);
        Tension = 0f;

        CalmRemaining = Mathf.Max(0f, calmDelay);
    }
    

    public void UpdateTension(float deltaTime, float minGrowth, float maxGrowth)
    {
        if (!IsEligible || !IsCompatible || IsAnyoneEating || Incident != null)
        {
            return;
        }

        if (CalmRemaining > 0f)
        {
            CalmRemaining = Mathf.Max(0f, CalmRemaining - deltaTime);
            return;
        }

        float growth = Mathf.Lerp(minGrowth, maxGrowth, Compatibility);

        Tension = Mathf.Clamp(Tension + growth * deltaTime, 0f, 100f);
    }

    public void ReduceTension(float amount)
    {
        Tension = Mathf.Clamp(Tension - Mathf.Max(0f, amount), 0f, 100f);
    }

    public bool TryStartIncident(RomanceIncidentRule rule)
    {
        if (rule == null || !CanStartIncident)
        {
            return false;
        }

        Incident = new RomanceIncident(rule);
        return true;
    }

    public void EndIncident(float calmDelay)
    {
        if (Incident == null)
        {
            return;
        }

        Incident = null;
        Tension = 0f;
        
        CalmRemaining = Mathf.Max(0f, calmDelay);
    }
    
}
