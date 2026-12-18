using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerCamera;

    [Header("Movemenent")]
    [SerializeReference] private float walkSpeed = 3.2f;
    [SerializeField] private float sprintSpeed = 5.2f;
    [SerializeField] private float gravity = -20f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float maxLookAngle = 85f;

    private CharacterController _controller;
    private float _verticalVelocity;
    private float _cameraPitch;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();

        if (playerCamera == null)
        {
            Debug.LogError("Player camera not found");
            enabled = false;
        }
    }

    void Start()
    {
        SetCursorLocked(true);
    }

    // Update is called once per frame
    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        
        if(keyboard == null || mouse ==null)
        {
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SetCursorLocked(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);
            
            return;
        }

        HandleLook(mouse);
        HandleMovement(keyboard);
    }

    private void HandleLook(Mouse mouse)
    {
        Vector2 mouseDelta = mouse.delta.ReadValue();

        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;
        
        transform.Rotate(Vector3.up * mouseX);

        _cameraPitch -= mouseY;

        _cameraPitch = Mathf.Clamp(
            _cameraPitch,
            -maxLookAngle,
            maxLookAngle
            );
        
        playerCamera.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
    }

    private void HandleMovement(Keyboard keyboard)
    {
        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard.aKey.isPressed) horizontal -= 1f;
        if (keyboard.dKey.isPressed) horizontal += 1f;
        if (keyboard.sKey.isPressed) vertical -= 1f;
        if (keyboard.wKey.isPressed) vertical += 1f;

        Vector3 movement = transform.right * horizontal + transform.forward * vertical;

        movement = Vector3.ClampMagnitude(movement, 1f);

        bool isSprinting = keyboard.leftShiftKey.isPressed;

        float speed = isSprinting ? sprintSpeed : walkSpeed;

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }

        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = movement * speed;
        velocity.y = _verticalVelocity;

        _controller.Move(velocity * Time.deltaTime);
    }

    private void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void OnDisable()
    {
        SetCursorLocked(false);
    }
}
