using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(CustomerOrder))]
public class CustomerAgent : MonoBehaviour
{
    public enum CustomerState
    {
        WalkingToSeat,
        Seated,
        Leaving
    }

    [Header("References")]
    [SerializeField] private Transform body;

    [Header("Settings")]
    [SerializeField] private float navigationTimeout = 35f;
    

    [Header("Runtime Debug")]
    [SerializeField] private CustomerState state;

    private CustomerOrder order;
    private RestaurantMenu restaurantMenu;
    public CustomerOrder Order => order;

    public bool IsSeated => initialized && state == CustomerState.Seated;
    public RestaurantTable CurrentTable => table;
    public RestaurantTable.Seat CurrentSeat => seat;
    
    private NavMeshAgent agent;
    private RestaurantTable table;
    RestaurantTable.Seat seat;

    private Vector3 approachPosition;
    private Vector3 exitPosition;

    private Vector3 standingScale;
    private Vector3 standingPosistion;

    private float stateTimer;
    private bool initialized;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        order = GetComponent<CustomerOrder>();

        agent.avoidancePriority = UnityEngine.Random.Range(35, 65);
        
        standingScale = body.localScale;
        standingPosistion = body.localPosition;
    }

    public void Initialize(RestaurantTable assignedTable, RestaurantTable.Seat assignedSeat, Vector3 exit, RestaurantMenu menu)
    {
        table = assignedTable;
        restaurantMenu = menu;
        seat = assignedSeat;
        exitPosition = exit;
        initialized = true;

        if (table == null || !table.TryAssignGuest(seat, this))
        {
            AbortVisit("Could not assign reserved seat");
            return;
        }

            if (!agent.isOnNavMesh ||
                !NavMesh.SamplePosition(seat.approachPoint.position, out NavMeshHit hit, 0.35f, agent.areaMask))
        {
            AbortVisit("No valid seat approach");
            return;
        }

        approachPosition = hit.position;

        BeginWalking(approachPosition, CustomerState.WalkingToSeat);
    }

    private void Update()
    {
        if(!initialized)
            return;

        stateTimer += Time.deltaTime;

        switch (state)
        {
            case CustomerState.WalkingToSeat:
                UpdateWalking();
                break;
            
            case CustomerState.Seated:
                if (order.IsFinished)
                    StandUpAndLeave();
                break;
            
            case CustomerState.Leaving:
                UpdateWalking();
                break;
        }
    }

    private void BeginWalking(Vector3 destination, CustomerState newState)
    {
        state = newState;
        stateTimer = 0f;

        if (!agent.isOnNavMesh || !agent.SetDestination(destination))
        {
            AbortVisit("Could not request path"); ;
        }
    }

    private void UpdateWalking()
    {
        if (stateTimer > navigationTimeout)
        {
            AbortVisit("Navigation timed out");
            return;
        }

        if (!agent.isOnNavMesh)
        {
            AbortVisit("Customer is outside NavMesh");
            return;
        }
        
        if (agent.pathPending)
            return;

        if (agent.pathStatus != NavMeshPathStatus.PathComplete)
        {
            AbortVisit("Invalid navigation path");
            return;
        }
        
        if (agent.remainingDistance > agent.stoppingDistance + 0.05f)
            return;

        if (state == CustomerState.WalkingToSeat)
            SitDown();
        else
            CompleteVisit();
    }

    private void SitDown()
    {
        agent.ResetPath();
        agent.enabled = false;
        
        transform.SetPositionAndRotation(seat.seatPose.position, seat.seatPose.rotation);

        body.localPosition = new Vector3(0, 0.6f, 0);
        body.localScale = new Vector3(0.55f, 0.6f, 0.55f);

        state = CustomerState.Seated;
        stateTimer = 0f;

        order.CreateOrder(restaurantMenu);
    }

    private void StandUpAndLeave()
    {
        body.localScale = standingScale;
        body.localPosition = standingPosistion;

        transform.position = approachPosition;

        agent.enabled = true;
        
        BeginWalking(exitPosition,CustomerState.Leaving);
        ReleaseSeat();
    }

    private void ReleaseSeat()
    {
        if (table != null && seat != null)
        {
            table.ReleaseSeat(seat, this);
        }

        table = null;
        seat = null;
    }

    private void AbortVisit(string reason)
    {
        Debug.LogWarning($"{gameObject.name}: {reason}");

        CompleteVisit();
    }

    private void CompleteVisit()
    {
        initialized = false;
        ReleaseSeat();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        ReleaseSeat();
    }
}
