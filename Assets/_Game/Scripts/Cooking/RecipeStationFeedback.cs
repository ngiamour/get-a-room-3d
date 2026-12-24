using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(RecipeStation))]
[DefaultExecutionOrder(100)]
public class RecipeStationFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private RecipeStationIndicator indicatorPrefab;

    [SerializeField]
    private Renderer stationBody;

    [SerializeField]
    private Transform customAnchor;

    [Header("Settings")]
    [SerializeField] private float heightOffset = 0.30f;
    [SerializeField, Min(1f)] private float maxDistance = 12f;

    [Header("Colors")]
    [SerializeField] private Color loadingColor =
        new Color32(255, 209, 102, 255);

    [SerializeField] private Color preparingColor =
        new Color32(85, 166, 255, 255);

    [SerializeField] private Color readyColor =
        new Color32(102, 224, 163, 255);

    [SerializeField] private Color warningColor =
        new Color32(240, 160, 96, 255);

    [SerializeField] private Color burntColor =
        new Color32(255, 85, 85, 255);

    [Header("Prototype Labels")]
    [SerializeField] private string loadingLabel = "Ingredients";
    [SerializeField] private string preparingLabel = "Preparing";
    [SerializeField] private string holdLabel = "Hold to prepare";
    [SerializeField] private string readyLabel = "Ready";
    [SerializeField] private string burntLabel = "Burnt";

    private RecipeStation station;
    private RecipeStationIndicator indicator;
    private Camera playerCamera;

    private void Awake()
    {
        station = GetComponent<RecipeStation>();

        if (stationBody == null)
            stationBody = GetComponent<Renderer>();
    }

    private void LateUpdate()
    {
        if (indicatorPrefab == null ||
            !station.isActiveAndEnabled ||
            !station.HasActiveBatch ||
            !RestaurantDayController.AllowsKitchenOperation(station))
        {
            HideIndicator();
            return;
        }

        if (playerCamera == null ||
            !playerCamera.isActiveAndEnabled)
        {
            playerCamera = Camera.main;
        }

        if (playerCamera == null)
        {
            HideIndicator();
            return;
        }

        Vector3 position = GetIndicatorPosition();

        float distanceSquared =
            (playerCamera.transform.position - position)
            .sqrMagnitude;

        if (distanceSquared > maxDistance * maxDistance)
        {
            HideIndicator();
            return;
        }

        if (indicator == null)
        {
            indicator = Instantiate(indicatorPrefab);

            if (indicator.gameObject.scene != gameObject.scene)
            {
                SceneManager.MoveGameObjectToScene(
                    indicator.gameObject,
                    gameObject.scene
                );
            }
        }

        indicator.transform.SetPositionAndRotation(
            position,
            playerCamera.transform.rotation
        );

        UpdateDisplay();
    }

    private Vector3 GetIndicatorPosition()
    {
        if (customAnchor != null)
            return customAnchor.position;

        if (stationBody != null)
        {
            Bounds bounds = stationBody.bounds;

            return bounds.center +
                   Vector3.up *
                   (bounds.extents.y + heightOffset);
        }

        return transform.position +
               Vector3.up * (0.5f + heightOffset);
    }

    private void UpdateDisplay()
    {
        switch (station.CurrentState)
        {
            case RecipeStation.BatchState.Loading:

                indicator.Show(
                    $"{loadingLabel} " +
                    $"{station.LoadedIngredientCount}/" +
                    $"{station.RequiredIngredientCount}",
                    station.LoadingProgress,
                    loadingColor
                );

                break;

            case RecipeStation.BatchState.Preparing:

                indicator.Show(
                    station.IsActivelyPreparing
                        ? preparingLabel
                        : holdLabel,
                    station.PreparationProgress,
                    preparingColor
                );

                break;

            case RecipeStation.BatchState.Ready:

                if (station.HasOvercookCountdown)
                {
                    float remaining =
                        station.CollectionTimeFraction;

                    indicator.Show(
                        $"{readyLabel} - " +
                        $"{Mathf.CeilToInt(station.CollectionSecondsRemaining)}s",
                        remaining,
                        remaining <= 0.35f
                            ? warningColor
                            : readyColor
                    );
                }
                else
                {
                    indicator.Show(
                        readyLabel,
                        1f,
                        readyColor
                    );
                }

                break;

            case RecipeStation.BatchState.Burnt:

                indicator.Show(
                    burntLabel,
                    1f,
                    burntColor
                );

                break;
        }
    }

    private void HideIndicator()
    {
        if (indicator != null)
            indicator.Hide();
    }

    private void OnDisable()
    {
        HideIndicator();
    }

    private void OnDestroy()
    {
        if (indicator != null)
            Destroy(indicator.gameObject);
    }
}