using Unity.Mathematics;
using UnityEngine;

public class RomancePair
{
    public CustomerAgent First { get; }
    public CustomerAgent Second { get; }
    
    public float Compatibility { get; }

    public float CalmRemaining { get; private set; }

    public RomanceIncident Incident { get; private set; }

    public bool HasRolledForIncident { get; private set; }

    public float NextIncidentCheckTime { get; private set; }

    private bool firstWasEating;
    private bool secondWasEating;

    public bool CanStartIncident =>
        IsEligible &&
        IsCompatible &&
        !AreBothEating &&
        Incident == null &&
        CalmRemaining <= 0f;

    public bool IsCompatible => Compatibility > 0f;

    public bool IsAnyoneEating =>
        IsEating(First) || IsEating(Second);

    public bool AreBothEating =>
        IsEating(First) && IsEating(Second);

    private static bool IsEating(CustomerAgent customer)
    {
        return customer != null &&
               customer.Order != null &&
               customer.Order.State ==
               CustomerOrder.OrderState.Eating;
    }

    public bool IsEligible =>
        First != null &&
        Second != null &&
        First.IsSeated &&
        Second.IsSeated &&
        First.CurrentTable != null &&
        First.CurrentTable == Second.CurrentTable;

    public RomancePair(CustomerAgent first, CustomerAgent second, float compatibility)
    {
        First = first;
        Second = second;
        
        Compatibility = Mathf.Clamp01(compatibility);
        CalmRemaining = 0f;

        firstWasEating = IsEating(First);
        secondWasEating = IsEating(Second);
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

    public void UpdateCoolDown(float deltaTime)
    {
        CalmRemaining = Mathf.Max(0f, CalmRemaining - deltaTime);
    }

    public bool UpdateEatingState()
    {
        bool firstEating = IsEating(First);
        bool secondEating = IsEating(Second);

        bool startedEating = (firstEating && !firstWasEating) || (secondEating && !secondWasEating);

        firstWasEating = firstEating;
        secondWasEating = secondWasEating;

        return startedEating;
    }

    public void ScheduleNextRoll(float nextTime)
    {
        HasRolledForIncident = true;
        NextIncidentCheckTime = nextTime;
    }

    public void EndIncident(float calmDelay)
    {
        if (Incident == null)
        {
            return;
        }

        Incident = null;
        
        CalmRemaining = Mathf.Max(0f, calmDelay);
    }
    
}
