using UnityEngine;
using System;

public class CustomerOrder : MonoBehaviour
{
    public enum OrderState
    {
        None,
        ReadyToOrder,
        WaitingForFood,
        Eating,
        Completed,
        Cancelled,
        Deciding
    }

    [Header("Patience")]
    [SerializeField, Min(1f)] private float orderPatience = 30f;
    [SerializeField, Min(1f)] private float foodPatience = 60f;
    
    [Header("Deciding")]
    [SerializeField, Min(0f)] private float minDecisionTime = 3f;
    [SerializeField, Min(0f)] private float maxDecisionTime = 7f;
    
    [Header("Eating")]
    [SerializeField, Min(1f)] private float eatingDuration = 12f;
    
    [Header("Debug")]
    [SerializeField] private OrderState state;
    [SerializeField] private ItemDefinition orderedItem;
    [SerializeField] private int orderPrice;
    [SerializeField] private float remainingTime;

    private float orderTakingScore;
    private int serviceSatisfaction = 100;
    private int satisfactionPenalty;

    public int Satisfaction
    {
        get
        {
            float score = serviceSatisfaction;

            switch (state)
            {
                case OrderState.Deciding:
                    score = 100f;
                    break;

                case OrderState.ReadyToOrder:
                    score = 60f + 40f * GetPatienceRatio();
                    break;

                case OrderState.WaitingForFood:
                    score = 100f * (
                        orderTakingScore * 0.4f +
                        GetPatienceRatio() * 0.6f
                    );
                    break;

                case OrderState.Cancelled:
                    return 0;
            }

            return Mathf.Clamp(
                Mathf.RoundToInt(score) - satisfactionPenalty,
                0,
                100
            );
        }
    }
    public OrderState State => state;
    public ItemDefinition OrderedItem => orderedItem;
    public int OrderPrice => orderPrice;
    public float RemainingTime => remainingTime;

    public event Action<OrderState> StateChanged;

    public bool IsFinished => state == OrderState.Completed || state == OrderState.Cancelled;

    private OrderRegistry registry;
    public RestaurantTable Table { get; private set; }
    public int SeatNumber { get; private set; }
    
    public float StateDuration { get; private set; }
    public float RemainingFraction => StateDuration > 0f ? Mathf.Clamp01(remainingTime / StateDuration) : 0f;

    public bool CreateOrder(RestaurantMenu menu)
    {
        if (state != OrderState.None)
            return false;

        if (menu == null || !menu.TryGetRandomEntry(out var entry))
        {
            Debug.LogWarning("No valid menu entries", this);

            CancelOrder();
            return false;
        }

        orderedItem = entry.item;
        orderPrice = entry.price;

        orderTakingScore = 0f;
        serviceSatisfaction = 100;
        
        float decisionTime = UnityEngine.Random.Range(Mathf.Min(minDecisionTime, maxDecisionTime),
            Mathf.Max(minDecisionTime, maxDecisionTime));
        
        ChangeState(OrderState.Deciding,decisionTime);

        return true;
    }

    private void Update()
    {
        if (state == OrderState.Deciding)
        {
            remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
            if (remainingTime <= 0f)
            {
                ChangeState(OrderState.ReadyToOrder, orderPatience);
            }
            return;
        }
        
        if(state == OrderState.None || IsFinished)
            return;

        remainingTime = Mathf.Max(0f, remainingTime - Time.deltaTime);
        
        if(remainingTime > 0f)
            return;

        switch (state)
        {
            case OrderState.ReadyToOrder:
                case OrderState.WaitingForFood:
                CancelOrder();
                break;
            case OrderState.Eating:
                ChangeState(OrderState.Completed, 0f);
                break;
        }
    }

    public bool TryTakeOrder()
    {
        if (state != OrderState.ReadyToOrder)
            return false;

        if (registry == null)
        {
            Debug.LogWarning("OrderRegistry is missing", this);
            return false;
        }

        orderTakingScore = Mathf.Clamp01(remainingTime / Mathf.Max(0.01f, StateDuration));
        
        ChangeState(OrderState.WaitingForFood, foodPatience);

        return true;
    }

    public bool TryServe(ItemDefinition item)
    {
        if (state != OrderState.WaitingForFood)
            return false;
        if (item == null || item != orderedItem)
            return false;

        float foodScore = Mathf.Clamp01(remainingTime / Mathf.Max(0.01f, StateDuration));
        serviceSatisfaction = Mathf.RoundToInt(100f * (orderTakingScore * 0.4f + foodScore * 0.6f));
        
        ChangeState(OrderState.Eating, eatingDuration);

        return true;
    }

    public void CancelOrder()
    {
        if(IsFinished)
            return;

        ChangeState(OrderState.Cancelled, 0f);
    }

    private void ChangeState(OrderState newState, float duration)
    {
        bool wasFinished = IsFinished;
        state = newState;
        remainingTime = duration;
        StateDuration = duration;

        if (registry != null)
        {
            if(state == OrderState.WaitingForFood)
                registry.Register(this);
            else
                registry.UnRegister(this);
        }

        if (state == OrderState.Cancelled)
        {
            serviceSatisfaction = 0;
        }
        StateChanged?.Invoke(state);
        if (!wasFinished && IsFinished)
        {
            registry?.NotifyOrderFinished(this);
        }
    }

    private void OnDestroy()
    {
        if(registry != null)
            registry.UnRegister(this);
    }

    public void SetContext(OrderRegistry orderRegistry, RestaurantTable table, int seatNumber)
    {
        registry = orderRegistry;
        Table = table;
        SeatNumber = seatNumber;
    }
    
    private float GetPatienceRatio()
    {
        return Mathf.Clamp01(
            remainingTime / Mathf.Max(0.01f, StateDuration)
        );
    }

    public void ApplySatisfactionPenalty(int points)
    {
        if (IsFinished || points <= 0)
            return;

        satisfactionPenalty = Mathf.Clamp(
            satisfactionPenalty + points,
            0,
            100
        );
    }
}
