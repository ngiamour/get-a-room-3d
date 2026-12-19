using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class OpenableDoor : MonoBehaviour, IInteractible
{
    [Header("Door Settings")]
    [SerializeField] private float openAngle = 105f;
    [SerializeField] private float rotSpeed = 180f;

    private Rigidbody doorRigidbody;
    private Quaternion closedRot;

    private bool isOpen;
    private float currentAngle;

    private void Awake()
    {
        doorRigidbody = GetComponent<Rigidbody>();
        doorRigidbody.isKinematic = true;
        doorRigidbody.useGravity = false;
        closedRot = transform.localRotation;
    }

    private void FixedUpdate()
    {
        float targetAngle = isOpen ? openAngle : 0f;

        if (Mathf.Approximately(currentAngle, targetAngle))
            return;

        currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, rotSpeed * Time.fixedTime);

        Quaternion localRot = closedRot * Quaternion.Euler(0f, currentAngle, 0f);

        Quaternion worldRot = transform.parent != null ? transform.parent.rotation * localRot : localRot;
        
        doorRigidbody.MoveRotation(worldRot);
    }

    public string GetPrompt(PlayerInteractor player)
    {
        return isOpen ? "Close door" : "Open door";
    }

    public void Interact(PlayerInteractor player)
    {
        isOpen = !isOpen;
    }
}
