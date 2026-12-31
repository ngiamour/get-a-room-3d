using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class RomanceIndicatorsToolkit : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RomanceManager romanceManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PanelRenderer indicatorPrefab;

    [Header("Icons")]
    [SerializeField] private Sprite holdingHandsIcon;
    [SerializeField] private Sprite huggingIcon;
    [SerializeField] private Sprite kissingIcon;

    [Header("Position and Scaling")]
    [SerializeField] private float heightOffset = 1.5f;
    [SerializeField] private float nearScaleDistance = 2.7f;
    [SerializeField] private float maxViewDistance = 14f;

    [Header("Violation Animation")]
    [SerializeField] private float pulseAmount = 0.035f;
    [SerializeField] private float pulseSpeed = 5f;

    private readonly Dictionary<RomancePair, Marker> markers = new();
    private readonly HashSet<RomancePair> activePairs = new();
    private readonly List<RomancePair> expiredPairs = new();

    private void LateUpdate()
    {
        if (romanceManager == null ||
            !romanceManager.isActiveAndEnabled ||
            playerCamera == null ||
            indicatorPrefab == null)
        {
            ClearMarkers();
            return;
        }

        activePairs.Clear();

        foreach (RomancePair pair in romanceManager.ActivePairs)
        {
            if (!pair.IsEligible || pair.Incident == null)
                continue;

            activePairs.Add(pair);

            if (!markers.TryGetValue(pair, out Marker marker))
            {
                PanelRenderer panel =
                    Instantiate(indicatorPrefab, transform);

                marker = new Marker(panel);
                markers.Add(pair, marker);
            }

            UpdateMarker(pair, marker);
        }

        expiredPairs.Clear();

        foreach (var entry in markers)
        {
            if (!activePairs.Contains(entry.Key))
                expiredPairs.Add(entry.Key);
        }

        foreach (RomancePair pair in expiredPairs)
        {
            markers[pair].Dispose();
            markers.Remove(pair);
        }
    }

    private void UpdateMarker(RomancePair pair, Marker marker)
    {
        RomanceIncident incident = pair.Incident;

        Vector3 midpoint =
            (pair.First.transform.position +
             pair.Second.transform.position) * 0.5f;

        Vector3 position =
            midpoint + Vector3.up * heightOffset;

        Vector3 cameraOffset =
            position - playerCamera.transform.position;

        float distance = cameraOffset.magnitude;

        float depth = Vector3.Dot(
            cameraOffset,
            playerCamera.transform.forward
        );

        bool visible =
            distance <= maxViewDistance &&
            depth > playerCamera.nearClipPlane;

        marker.SetVisible(visible);

        if (!visible)
            return;

        bool violating = incident.GraceRemaining <= 0f;

        float distanceScale = Mathf.Min(
            1f,
            depth / Mathf.Max(0.1f, nearScaleDistance)
        );

        float pulse = violating
            ? 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount
            : 1f;

        marker.Panel.transform.SetPositionAndRotation(
            position,
            playerCamera.transform.rotation
        );

        marker.Panel.transform.localScale =
            marker.BaseScale * distanceScale * pulse;

        Sprite icon = incident.Behaviour switch
        {
            RomanceBehaviour.HoldingHands => holdingHandsIcon,
            RomanceBehaviour.Hugging => huggingIcon,
            RomanceBehaviour.Kissing => kissingIcon,
            _ => null
        };

        string action = incident.Behaviour switch
        {
            RomanceBehaviour.HoldingHands => "HOLDING HANDS",
            RomanceBehaviour.Hugging => "HUGGING",
            RomanceBehaviour.Kissing => "KISSING",
            _ => "ROMANCE"
        };

        float graceFraction = incident.GraceDuration > 0f
            ? Mathf.Clamp01(
                incident.GraceRemaining / incident.GraceDuration)
            : 0f;

        marker.UpdateVisual(
            icon,
            action,
            graceFraction,
            violating
        );
    }

    private void ClearMarkers()
    {
        foreach (Marker marker in markers.Values)
            marker.Dispose();

        markers.Clear();
        activePairs.Clear();
        expiredPairs.Clear();
    }

    private void OnDisable()
    {
        ClearMarkers();
    }

    private sealed class Marker
    {
        public PanelRenderer Panel { get; }
        public Vector3 BaseScale { get; }

        private VisualElement rootMarker;
        private VisualElement icon;
        private Label actionLabel;
        private VisualElement graceTrack;
        private VisualElement graceFill;

        public Marker(PanelRenderer panel)
        {
            Panel = panel;
            BaseScale = panel.transform.localScale;

            Panel.RegisterUIReloadCallback(OnUIReload);
        }

        private void OnUIReload(
            PanelRenderer panel,
            VisualElement root,
            int version)
        {
            root.pickingMode = PickingMode.Ignore;

            rootMarker = root.Q<VisualElement>("marker");
            icon = root.Q<VisualElement>("icon");
            actionLabel = root.Q<Label>("action-label");
            graceTrack = root.Q<VisualElement>("grace-track");
            graceFill = root.Q<VisualElement>("grace-fill");

            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            if (rootMarker == null)
                return;

            rootMarker.style.visibility = visible
                ? Visibility.Visible
                : Visibility.Hidden;
        }

        public void UpdateVisual(
            Sprite sprite,
            string action,
            float graceFraction,
            bool violating)
        {
            if (rootMarker == null ||
                icon == null ||
                actionLabel == null ||
                graceTrack == null ||
                graceFill == null)
                return;

            actionLabel.text = action;

            icon.style.backgroundImage = sprite != null
                ? new StyleBackground(sprite)
                : new StyleBackground(StyleKeyword.None);

            icon.style.display = sprite != null
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            rootMarker.EnableInClassList(
                "is-violation",
                violating
            );

            graceTrack.style.visibility = violating
                ? Visibility.Hidden
                : Visibility.Visible;

            graceFill.style.width =
                Length.Percent(graceFraction * 100f);
        }

        public void Dispose()
        {
            if (Panel == null)
                return;

            Panel.UnregisterUIReloadCallback(OnUIReload);

            Panel.gameObject.SetActive(false);

            UnityEngine.Object.Destroy(Panel.gameObject);
        }
    }
}