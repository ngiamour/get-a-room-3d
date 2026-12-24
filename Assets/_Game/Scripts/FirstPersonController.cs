using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private Transform playerCamera;

    [Header("Input")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference lookAction;
    [SerializeField] private InputActionReference sprintAction;

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 3.2f;
    [SerializeField, Min(0.1f)] private float sprintSpeed = 5.2f;
    [SerializeField, Min(0.1f)] private float acceleration = 26f;
    [SerializeField, Min(0.1f)] private float deceleration = 32f;
    [SerializeField] private float gravity = -20f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float maxLookAngle = 85f;

    private CharacterController _controller;
    private float _verticalVelocity;
    private float _cameraPitch;
    private Vector3 _movementVelocity;

    public Vector3 PlanarVelocity { get; private set; }
    public Vector2 LookDeltaDegrees { get; private set; }

    public bool IsGrounded =>
        _controller != null && _controller.isGrounded;

    public float MovementSpeedMultiplier { get; private set; } = 1f;

    public float WalkSpeed =>
        walkSpeed * MovementSpeedMultiplier;

    public float SprintSpeed =>
        Mathf.Max(walkSpeed, sprintSpeed) * MovementSpeedMultiplier;

    public void SetMovementSpeedMultiplier(float multiplier)
    {
        MovementSpeedMultiplier = Mathf.Max(0.1f, multiplier);
    }

    public void SetMouseSensitivity(float sensitivity)
    {
        mouseSensitivity = Mathf.Max(0.01f, sensitivity);
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();

        if (playerCamera == null ||
            moveAction?.action == null ||
            lookAction?.action == null ||
            sprintAction?.action == null)
        {
            Debug.LogError(
                "Missing player movement references.",
                this
            );

            enabled = false;
        }
    }
    
    private void OnEnable()
    {
        moveAction?.action?.Enable();
        lookAction?.action?.Enable();
        sprintAction?.action?.Enable();
    }

    void Start()
    {
        SetCursorLocked(true);
    }

    // Update is called once per frame
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard?.escapeKey.wasPressedThisFrame == true)
        {
            SetCursorLocked(false);
            ResetMovement();
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            ResetMovement();

            if (mouse?.leftButton.wasPressedThisFrame == true)
                SetCursorLocked(true);

            return;
        }

        if (Time.deltaTime <= 0f)
        {
            ResetMovement();
            return;
        }

        HandleLook(lookAction.action.ReadValue<Vector2>());

        HandleMovement(
            moveAction.action.ReadValue<Vector2>(),
            sprintAction.action.IsPressed()
        );
    }

    private void HandleLook(Vector2 mouseDelta)
    {
        LookDeltaDegrees = mouseDelta * mouseSensitivity;

        transform.Rotate(
            Vector3.up * LookDeltaDegrees.x
        );

        _cameraPitch -= LookDeltaDegrees.y;

        _cameraPitch = Mathf.Clamp(
            _cameraPitch,
            -maxLookAngle,
            maxLookAngle
        );

        playerCamera.localRotation =
            Quaternion.Euler(_cameraPitch, 0f, 0f);
    }

    private void HandleMovement(
        Vector2 input,
        bool isSprinting)
    {
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 direction =
            transform.right * input.x +
            transform.forward * input.y;

        float targetSpeed =
            isSprinting ? SprintSpeed : WalkSpeed;

        Vector3 targetVelocity = direction * targetSpeed;

        bool isBraking =
            targetVelocity.sqrMagnitude <
            _movementVelocity.sqrMagnitude ||
            Vector3.Dot(targetVelocity, _movementVelocity) < 0f;

        float changeRate =
            isBraking ? deceleration : acceleration;

        _movementVelocity = Vector3.MoveTowards(
            _movementVelocity,
            targetVelocity,
            changeRate * Time.deltaTime
        );

        if (_controller.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;

        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = _movementVelocity;
        velocity.y = _verticalVelocity;

        Vector3 previousPosition = transform.position;

        _controller.Move(velocity * Time.deltaTime);

        Vector3 displacement =
            transform.position - previousPosition;

        displacement.y = 0f;

        PlanarVelocity = displacement / Time.deltaTime;
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void OnDisable()
    {
        moveAction?.action?.Disable();
        lookAction?.action?.Disable();
        sprintAction?.action?.Disable();

        ResetMovement();
        SetCursorLocked(false);
    }

    private void ResetMovement()
    {
        _movementVelocity = Vector3.zero;
        _verticalVelocity = 0f;
        PlanarVelocity = Vector3.zero;
        LookDeltaDegrees = Vector2.zero;
    }
}
