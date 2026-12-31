using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(CustomerOrder))]
[DefaultExecutionOrder(100)]
public class CustomerStatusBubble : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Canvas bubbleCanvas;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text fallbackLabel;

    [Header("Status Icons")]
    [SerializeField] private Sprite readyToOrderIcon;
    [SerializeField] private Sprite consumingIcon;

    [Header("Display Settings")]
    [SerializeField, Min(0f)]
    private float headOffset = 0.4f;

    [SerializeField, Min(0f)]
    private float maxViewDistance = 10f;

    private CustomerOrder order;
    private Transform head;
    private Camera playerCamera;

    private bool shouldShow;

    private void Awake()
    {
        order = GetComponent<CustomerOrder>();

        if (bubbleCanvas != null)
            bubbleCanvas.enabled = false;
    }

    private void OnEnable()
    {
        if (visualRoot == null ||
            bubbleCanvas == null ||
            iconImage == null ||
            fallbackLabel == null)
        {
            Debug.LogWarning(
                "Missing customer bubble references.",
                this
            );

            enabled = false;
            return;
        }

        order.StateChanged += Refresh;
        Refresh(order.State);
    }

    private void Start()
    {
        FindHead();
        playerCamera = Camera.main;
    }

    private void OnDisable()
    {
        if (order != null)
            order.StateChanged -= Refresh;

        if (bubbleCanvas != null)
            bubbleCanvas.enabled = false;
    }

    private void FindHead()
    {
        foreach (Animator animator in
                 visualRoot.GetComponentsInChildren<Animator>())
        {
            if (animator.avatar == null ||
                !animator.avatar.isValid ||
                !animator.avatar.isHuman)
                continue;

            head = animator.GetBoneTransform(HumanBodyBones.Head);

            if (head != null)
                return;
        }

        Debug.LogWarning(
            "Customer bubble could not find a humanoid head.",
            this
        );
    }

    private void Refresh(CustomerOrder.OrderState state)
    {
        switch (state)
        {
            case CustomerOrder.OrderState.ReadyToOrder:

                Show(readyToOrderIcon, "Order");
                break;

            case CustomerOrder.OrderState.WaitingForFood:

                ItemDefinition item = order.OrderedItem;

                if (item != null)
                    Show(item.Icon, item.DisplayName);
                else
                    Show(null, "Order");

                break;

            case CustomerOrder.OrderState.Eating:

                Show(consumingIcon, "Eating");
                break;

            default:

                Hide();
                break;
        }
    }

    private void Show(Sprite sprite, string text)
    {
        shouldShow = true;

        iconImage.sprite = sprite;
        iconImage.enabled = sprite != null;

        fallbackLabel.text = text;
        fallbackLabel.enabled = sprite == null;
    }

    private void Hide()
    {
        shouldShow = false;
        bubbleCanvas.enabled = false;
    }

    private void LateUpdate()
    {
        if (!shouldShow)
            return;

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera == null || head == null)
        {
            bubbleCanvas.enabled = false;
            return;
        }

        Vector3 position =
            head.position + Vector3.up * headOffset;

        float distanceSquared =
            (playerCamera.transform.position - position)
            .sqrMagnitude;

        bool visible = distanceSquared <=
                       maxViewDistance * maxViewDistance;

        bubbleCanvas.enabled = visible;

        if (!visible)
            return;

        bubbleCanvas.transform.SetPositionAndRotation(
            position,
            playerCamera.transform.rotation
        );
    }
}