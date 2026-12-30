using UnityEngine;

public class CustomerFacialExpressionDriver : MonoBehaviour
{
    public enum Expression
    {
        Neutral,
        Smile01,
        Smile02,
        Angry01,
        Angry02,
        Sad01,
        Sad02,
        Surprised,
        Talk
    }

    [Header("References")]
    [SerializeField]
    private RuntimeAnimatorController facialController;

    [Header("Blink Settings")]
    [SerializeField] private float minBlinkInterval = 3f;
    [SerializeField] private float maxBlinkInterval = 7f;

    private Animator faceAnimator;

    private Expression currentExpression;
    private Expression baseExpression;

    private float nextBlinkTime;
    private float reactionEndTime;
    private bool reacting;

    private static readonly int Blink =
        Animator.StringToHash("Blink");

    private static readonly int BaseState =
        Animator.StringToHash("Base Layer.Character 01 Base");

    private static readonly int[] ExpressionParameters =
    {
        0,
        Animator.StringToHash("Smile 01"),
        Animator.StringToHash("Smile 02"),
        Animator.StringToHash("Angry 01"),
        Animator.StringToHash("Angry 02"),
        Animator.StringToHash("Sad 01"),
        Animator.StringToHash("Sad 02"),
        Animator.StringToHash("Surprised 01"),
        Animator.StringToHash("Talk")
    };

    private void Start()
    {
        foreach (Animator candidate in
                 GetComponentsInChildren<Animator>(true))
        {
            if (candidate.runtimeAnimatorController == null)
                continue;

            bool hasSmile = false;
            bool hasBlink = false;

            foreach (AnimatorControllerParameter parameter
                     in candidate.parameters)
            {
                if (parameter.name == "Smile 01" &&
                    parameter.type == AnimatorControllerParameterType.Bool)
                    hasSmile = true;

                if (parameter.name == "Blink" &&
                    parameter.type == AnimatorControllerParameterType.Trigger)
                    hasBlink = true;
            }

            if (hasSmile && hasBlink)
            {
                faceAnimator = candidate;
                break;
            }
        }

        if (faceAnimator == null)
        {
            Debug.LogWarning("Facial Animator not found.", this);
            enabled = false;
            return;
        }

        Debug.Log("Facial Animator found: " + faceAnimator.name, this);

        ApplyExpression(baseExpression);
    }

    private void Update()
    {
        if (faceAnimator == null || !faceAnimator.isActiveAndEnabled)
            return;
        
        if (reacting && Time.time >= reactionEndTime)
        {
            reacting = false;
            ApplyExpression(baseExpression);
        }

        if (Time.time >= nextBlinkTime)
        {
            ScheduleBlink();

            if (currentExpression == Expression.Neutral &&
                faceAnimator.GetCurrentAnimatorStateInfo(0)
                    .fullPathHash == BaseState &&
                !faceAnimator.IsInTransition(0))
            {
                faceAnimator.SetTrigger(Blink);
            }
        }
    }

    public void SetExpression(Expression expression)
    {
        baseExpression = expression;

        if (!reacting && currentExpression != expression)
            ApplyExpression(expression);
    }

    public void PlayReaction(Expression expression, float duration)
    {
        reacting = true;
        reactionEndTime = Time.time + Mathf.Max(0.1f, duration);

        ApplyExpression(expression);
    }

    private void ApplyExpression(Expression expression)
    {
        if (faceAnimator == null)
            return;

        faceAnimator.ResetTrigger(Blink);

        for (int i = 1; i < ExpressionParameters.Length; i++)
        {
            faceAnimator.SetBool(
                ExpressionParameters[i],
                i == (int)expression
            );
        }

        currentExpression = expression;

        ScheduleBlink();
    }

    private void ScheduleBlink()
    {
        nextBlinkTime = Time.time + Random.Range(
            minBlinkInterval,
            maxBlinkInterval
        );
    }

    [ContextMenu("Test Smile")]
    private void TestSmile()
    {
        if (Application.isPlaying)
            PlayReaction(Expression.Smile01, 3f);
    }

    [ContextMenu("Test Surprise")]
    private void TestSurprise()
    {
        if (Application.isPlaying)
            PlayReaction(Expression.Surprised, 2f);
    }

    [ContextMenu("Test Anger")]
    private void TestAnger()
    {
        if (Application.isPlaying)
            PlayReaction(Expression.Angry01, 3f);
    }
    
    private CustomerOrder order;

    private void OnEnable()
    {
        order = GetComponent<CustomerOrder>();

        if (order != null)
            order.StateChanged += HandleOrderStateChanged;
    }

    private void OnDisable()
    {
        if (order != null)
            order.StateChanged -= HandleOrderStateChanged;
    }

    private void HandleOrderStateChanged(CustomerOrder.OrderState state)
    {
        if (state == CustomerOrder.OrderState.Eating)
            PlayReaction(Expression.Smile01, 2f);
    }
}