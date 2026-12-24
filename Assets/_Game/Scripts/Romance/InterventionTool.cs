using UnityEngine;

[RequireComponent(typeof(CarryableItem))]
public class InterventionTool : MonoBehaviour
{
    [Header("Tool Settings")] [SerializeField, Min(0.1f)]
    private float useDistance = 4.5f;
    
    [Header("Presentation")]
    [SerializeField]
    private ToolUseMotionProfile useMotion;

    public ToolUseMotionProfile UseMotion => useMotion;

    [SerializeField, Range(0, 100)] private int incorrectInterventionPenalty = 20;
    [SerializeField, Min(0f)] private float cooldown = 2.5f;

    private float nextUseTime;
    public float UseDistance => useDistance;
    public int IncorrectInterventionPenalty => incorrectInterventionPenalty;

    public float CooldownRemaining => Mathf.Max(0f, nextUseTime - Time.time);

    public bool TryUse()
    {
        if (Time.time < nextUseTime)
        {
            return false;
        }

        nextUseTime = Time.time + cooldown;
        return true;
    }
}
