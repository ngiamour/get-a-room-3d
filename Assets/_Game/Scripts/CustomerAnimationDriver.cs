using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CustomerAgent))]
[RequireComponent(typeof(NavMeshAgent))]
[DefaultExecutionOrder(100)]
public class CustomerAnimationDriver : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visual;
    [SerializeField] private Animator animator;

    [Header("Animation Settings")]
    [SerializeField] private float referenceWalkSpeed = 1.2f;
    [SerializeField] private float referenceSeatHeight = 0.5f;
    [SerializeField] private float standingVerticalOffset = 0f;

    private CustomerAgent customer;
    private NavMeshAgent agent;

    private Vector3 standingPosition;

    private static readonly int MoveSpeed =
        Animator.StringToHash("MoveSpeed");

    private static readonly int LocomotionRate =
        Animator.StringToHash("LocomotionRate");

    private static readonly int IsSeated =
        Animator.StringToHash("IsSeated");

    private void Awake()
    {
        customer = GetComponent<CustomerAgent>();
        agent = GetComponent<NavMeshAgent>();
        
        if (visual == null || animator == null)
        {
            Debug.LogError("Customer visual is not configured.", this);
            enabled = false;
            return;
        }

        standingPosition = visual.localPosition;

        animator.applyRootMotion = false;
    }

    private void Update()
    {
        bool seated = customer.IsSeated;

        float speed = 0f;

        if (!seated && agent.enabled && agent.isOnNavMesh)
        {
            Vector3 velocity = agent.velocity;
            velocity.y = 0f;
            speed = velocity.magnitude;
        }

        float playbackRate = Mathf.Clamp(
            speed / Mathf.Max(0.01f, referenceWalkSpeed),
            0.5f,
            2.5f
        );

        animator.SetBool(IsSeated, seated);

        animator.SetFloat(
            MoveSpeed, speed, 0.1f, Time.deltaTime
        );

        animator.SetFloat(
            LocomotionRate, playbackRate, 0.1f, Time.deltaTime
        );

visual.localPosition = standingPosition
    + Vector3.up * (seated
        ? -referenceSeatHeight
        : standingVerticalOffset);
    }
    public void ConfigureVisual(
        Transform newVisual,
        Animator newAnimator,
        float walkSpeed,
        float seatHeight,
        float standingOffset)
    {
        visual = newVisual;
        animator = newAnimator;

        referenceWalkSpeed = walkSpeed;
        referenceSeatHeight = seatHeight;
        standingVerticalOffset = standingOffset;

        standingPosition = visual.localPosition;
        animator.applyRootMotion = false;
    }
}