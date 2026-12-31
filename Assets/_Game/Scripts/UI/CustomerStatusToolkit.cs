using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(PanelRenderer))]
[DefaultExecutionOrder(100)]
public class CustomerStatusToolkit : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform visualRoot;

    [Header("Icons")]
    [SerializeField] private Sprite readyToOrderIcon;
    [SerializeField] private Sprite consumingIcon;

    [Header("Settings")]
    [SerializeField] private float headOffset = 0.8f;
    [SerializeField] private float maxViewDistance = 10f;

    private PanelRenderer panelRenderer;
    private CustomerOrder order;
    private Transform head;
    private Camera playerCamera;

    private VisualElement bubble;
    private VisualElement icon;
    private Label fallback;
    private VisualElement patienceTrack;
    private VisualElement patienceFill;

    private bool showStatus;
    private bool showPatience;
    private bool registered;

    [SerializeField, Min(0.1f)]
    private float nearScaleDistance = 2.7f;

    private Vector3 baseLocalScale;
    private void Awake()
    {
        baseLocalScale = transform.localScale;
        panelRenderer = GetComponent<PanelRenderer>();
        order = GetComponentInParent<CustomerOrder>();
    }

    private void OnEnable()
    {
        if (order == null || visualRoot == null)
        {
            Debug.LogWarning(
                "Missing UI Toolkit customer references.",
                this
            );

            enabled = false;
            return;
        }

        order.StateChanged += Refresh;

        panelRenderer.RegisterUIReloadCallback(OnUIReload);
        registered = true;

        Refresh(order.State);
    }

    private void OnDisable()
    {
        if (registered)
        {
            order.StateChanged -= Refresh;
            panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            registered = false;
        }

        if (bubble != null)
            bubble.style.display = DisplayStyle.None;
    }

    private void Start()
    {
        playerCamera = Camera.main;

        foreach (Animator animator in
                 visualRoot.GetComponentsInChildren<Animator>())
        {
            if (animator.avatar == null ||
                !animator.avatar.isValid ||
                !animator.avatar.isHuman)
                continue;

            head = animator.GetBoneTransform(HumanBodyBones.Head);

            if (head != null)
                break;
        }

        if (head == null)
            Debug.LogWarning("Customer head not found.", this);
    }

    private void OnUIReload(
        PanelRenderer renderer,
        VisualElement root,
        int version)
    {
        root.pickingMode = PickingMode.Ignore;

        bubble = root.Q<VisualElement>("bubble");
        icon = root.Q<VisualElement>("icon");
        fallback = root.Q<Label>("fallback");
        patienceTrack = root.Q<VisualElement>("patience-track");
        patienceFill = root.Q<VisualElement>("patience-fill");

        if (bubble == null || icon == null ||
            fallback == null || patienceTrack == null ||
            patienceFill == null)
        {
            Debug.LogWarning(
                "Missing UXML elements.",
                this
            );

            if (bubble != null)
                bubble.style.display = DisplayStyle.None;

            bubble = null;
            return;
        }

        Refresh(order.State);
    }

    private void Refresh(CustomerOrder.OrderState state)
    {
        if (bubble == null)
            return;

        showStatus = true;
        showPatience = false;

        switch (state)
        {
            case CustomerOrder.OrderState.ReadyToOrder:

                SetContent(readyToOrderIcon, "Order");
                showPatience = true;

                break;

            case CustomerOrder.OrderState.WaitingForFood:

                ItemDefinition item = order.OrderedItem;

                if (item != null)
                    SetContent(item.Icon, item.DisplayName);
                else
                    SetContent(null, "Order");

                showPatience = true;

                break;

            case CustomerOrder.OrderState.Eating:

                SetContent(consumingIcon, "Eating");

                break;

            default:

                showStatus = false;

                break;
        }

        patienceTrack.style.display =
            showPatience
                ? DisplayStyle.Flex
                : DisplayStyle.None;

        if (!showStatus)
            bubble.style.display = DisplayStyle.None;
    }

    private void SetContent(Sprite sprite, string text)
    {
        bool hasSprite = sprite != null;

        icon.style.display =
            hasSprite ? DisplayStyle.Flex : DisplayStyle.None;

        fallback.style.display =
            hasSprite ? DisplayStyle.None : DisplayStyle.Flex;

        if (hasSprite)
            icon.style.backgroundImage = new StyleBackground(sprite);

        fallback.text = text;
    }

    private void LateUpdate()
    {
        if (bubble == null)
            return;

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (!showStatus || head == null || playerCamera == null)
        {
            bubble.style.display = DisplayStyle.None;
            return;
        }

        Vector3 position =
            head.position + Vector3.up * headOffset;

        Vector3 cameraToBubble =
            position - playerCamera.transform.position;

        float depth = Vector3.Dot(
            cameraToBubble,
            playerCamera.transform.forward
        );

        bool visible =
            depth > playerCamera.nearClipPlane &&
            cameraToBubble.sqrMagnitude <=
            maxViewDistance * maxViewDistance;

        bubble.style.display =
            visible ? DisplayStyle.Flex : DisplayStyle.None;

        if (!visible)
            return;

        transform.SetPositionAndRotation(
            position,
            playerCamera.transform.rotation
        );

        float scaleMultiplier = Mathf.Min(
            1f,
            depth / Mathf.Max(0.1f, nearScaleDistance)
        );

        transform.localScale =
            baseLocalScale * scaleMultiplier;

        if (!showPatience)
            return;
        
        float patience = Mathf.Clamp01(order.RemainingFraction);

        patienceFill.style.width =
            Length.Percent(patience * 100f);

        patienceFill.style.backgroundColor =
            patience > 0.5f
                ? new Color(0.35f, 0.7f, 0.4f)
                : patience > 0.25f
                    ? new Color(0.95f, 0.7f, 0.2f)
                    : new Color(0.85f, 0.2f, 0.2f);
    }
}