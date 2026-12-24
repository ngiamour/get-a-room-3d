using UnityEngine;

[DefaultExecutionOrder(-90)]
public class FirstPersonViewEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FirstPersonController controller;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform holdPoint;

    [Header("Camera Motion")]
    [SerializeField, Range(0f, 1f)]
    private float cameraMotionIntensity = 1f;

    [SerializeField] private float bobHeight = 0.025f;
    [SerializeField] private float bobWidth = 0.014f;
    [SerializeField] private float walkBobFrequency = 1.8f;
    [SerializeField] private float sprintBobFrequency = 2.6f;
    [SerializeField] private float strafeTilt = 1.5f;
    [SerializeField] private float sprintFovIncrease = 4f;

    [Header("Held Items")]
    [SerializeField, Range(0f, 1f)]
    private float heldItemMotionIntensity = 1f;

    [SerializeField] private float swayPosition = 0.018f;
    [SerializeField] private float swayRotation = 2.5f;
    [SerializeField] private float heldItemBobHeight = 0.012f;

    [Header("Smoothing")]
    [SerializeField, Min(0.1f)]
    private float smoothing = 12f;

    private Vector3 baseCameraPosition;
    private Quaternion baseCameraRotation;
    private float baseFov;

    private Vector3 baseHoldPosition;
    private Quaternion baseHoldRotation;

    private float bobPhase;
    private bool initialized;

    private void Awake()
    {
        if (controller == null ||
            playerCamera == null ||
            holdPoint == null)
        {
            Debug.LogError(
                "Missing view effects references.",
                this
            );

            enabled = false;
            return;
        }

        baseCameraPosition =
            playerCamera.transform.localPosition;

        baseCameraRotation =
            playerCamera.transform.localRotation;

        baseFov = playerCamera.fieldOfView;

        baseHoldPosition = holdPoint.localPosition;
        baseHoldRotation = holdPoint.localRotation;

        initialized = true;
    }

    private void Update()
    {
        if (!initialized)
            return;

        if (!controller.isActiveAndEnabled ||
            Cursor.lockState != CursorLockMode.Locked)
        {
            ResetView();
            return;
        }

        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        float blend = 1f - Mathf.Exp(-smoothing * dt);

        Vector3 localVelocity =
            controller.transform.InverseTransformDirection(
                controller.PlanarVelocity
            );

        float speed = controller.PlanarVelocity.magnitude;

        float movementAmount = controller.IsGrounded
            ? Mathf.Clamp01(speed / controller.WalkSpeed)
            : 0f;

        float sprintAmount = Mathf.InverseLerp(
            controller.WalkSpeed,
            controller.SprintSpeed,
            speed
        );

        float strafeAmount = Mathf.Clamp(
            localVelocity.x / controller.WalkSpeed,
            -1f,
            1f
        );

        float frequency = Mathf.Lerp(
            walkBobFrequency,
            sprintBobFrequency,
            sprintAmount
        );

        if (movementAmount > 0.01f)
        {
            bobPhase += dt * frequency *
                        Mathf.PI * 2f * movementAmount;

            bobPhase %= Mathf.PI * 4f;
        }


        UpdateCamera(
            movementAmount,
            sprintAmount,
            strafeAmount,
            blend
        );

        UpdateHeldItem(
            movementAmount,
            sprintAmount,
            strafeAmount,
            blend,
            dt
        );
    }

    private void UpdateCamera(
        float movementAmount,
        float sprintAmount,
        float strafeAmount,
        float blend)
    {
        Vector3 bobOffset = new Vector3(
            Mathf.Sin(bobPhase * 0.5f) * bobWidth,
            Mathf.Sin(bobPhase) * bobHeight,
            0f
        );

        bobOffset *= movementAmount *
                     cameraMotionIntensity;

        playerCamera.transform.localPosition =
            Vector3.Lerp(
                playerCamera.transform.localPosition,
                baseCameraPosition + bobOffset,
                blend
            );

        float tilt = -strafeAmount *
                     strafeTilt *
                     cameraMotionIntensity;

        Quaternion targetRotation =
            baseCameraRotation *
            Quaternion.Euler(0f, 0f, tilt);

        playerCamera.transform.localRotation =
            Quaternion.Slerp(
                playerCamera.transform.localRotation,
                targetRotation,
                blend
            );

        float targetFov = baseFov +
                          sprintFovIncrease *
                          sprintAmount *
                          cameraMotionIntensity;

        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView,
            targetFov,
            blend
        );
    }

    private void UpdateHeldItem(
        float movementAmount,
        float sprintAmount,
        float strafeAmount,
        float blend,
        float dt)
    {
        Vector2 lookRate =
            controller.LookDeltaDegrees / dt;

        Vector2 sway = Vector2.ClampMagnitude(
            lookRate / 240f,
            1f
        );

        Vector3 positionOffset = new Vector3(
            -sway.x * swayPosition,
            -sway.y * swayPosition +
            Mathf.Sin(bobPhase) *
            heldItemBobHeight * movementAmount,
            -sprintAmount * 0.02f
        );

        positionOffset *= heldItemMotionIntensity;

        Quaternion rotationOffset = Quaternion.Euler(
            sway.y * swayRotation *
            heldItemMotionIntensity,

            -sway.x * swayRotation *
            heldItemMotionIntensity,

            -strafeAmount * swayRotation *
            heldItemMotionIntensity
        );

        holdPoint.localPosition = Vector3.Lerp(
            holdPoint.localPosition,
            baseHoldPosition + positionOffset,
            blend
        );

        holdPoint.localRotation = Quaternion.Slerp(
            holdPoint.localRotation,
            baseHoldRotation * rotationOffset,
            blend
        );
    }

    public void SetCameraMotionIntensity(float intensity)
    {
        cameraMotionIntensity = Mathf.Clamp01(intensity);
    }

    public void SetHeldItemMotionIntensity(float intensity)
    {
        heldItemMotionIntensity = Mathf.Clamp01(intensity);
    }

    private void OnDisable()
    {
        ResetView();
    }

    private void ResetView()
    {
        if (!initialized)
            return;

        bobPhase = 0f;

        if (playerCamera != null)
        {
            playerCamera.transform.localPosition =
                baseCameraPosition;

            playerCamera.transform.localRotation =
                baseCameraRotation;

            playerCamera.fieldOfView = baseFov;
        }

        if (holdPoint != null)
        {
            holdPoint.localPosition = baseHoldPosition;
            holdPoint.localRotation = baseHoldRotation;
        }
    }
}