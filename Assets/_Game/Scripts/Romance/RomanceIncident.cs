using UnityEngine;

public enum RomanceBehaviour
{
    HoldingHands,
    Hugging,
    Kissing
}
[System.Serializable]
public class RomanceIncidentRule
{
    public RomanceBehaviour behaviour;

    [Min(0f)]
    public float selectionWeight = 1f;

    [Min(0f)]
    public float gracePeriod = 10f;

    [Min(1)]
    public int violationPoints = 1;

    [Min(0.1f)]
    public float penaltyInterval = 7f;
}

public class RomanceIncident
{
    public RomanceBehaviour Behaviour { get; }
    public float GraceRemaining { get; private set; }
    public float GraceDuration { get; }

    private readonly int violationPoints;
    private readonly float penaltyInterval;

    private float timeUntilPenalty;

    public RomanceIncident(RomanceIncidentRule rule)
    {
        Behaviour = rule.behaviour;
        GraceDuration = rule.gracePeriod;
        GraceRemaining = GraceDuration;

        violationPoints = rule.violationPoints;
        penaltyInterval = Mathf.Max(0.1f, rule.penaltyInterval);
        timeUntilPenalty = GraceRemaining;
    }

    public int Tick(float deltaTime)
    {
        if (deltaTime <= 0f)
            return 0;
        
        GraceRemaining = Mathf.Max(0f, GraceRemaining - deltaTime);

        timeUntilPenalty -= deltaTime;
        int totalPenalty = 0;

        while (timeUntilPenalty <= 0f)
        {
            totalPenalty += violationPoints;
            timeUntilPenalty += penaltyInterval;
        }

        return totalPenalty;
    }
}
