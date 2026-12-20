using System;
using UnityEngine;

public class ViolationMeter : MonoBehaviour
{
    public int Value { get; private set; }

    public bool IsMaximum => Value >= 100;

    public event Action<int> Changed;
    public event Action LimitReached;

    public void AddViolation(int amount)
    {
        if (amount <= 0 || IsMaximum)
            return;

        int previousValue = Value;

        Value = Mathf.Clamp(
            Value + amount,
            0,
            100
        );

        if (Value != previousValue)
            Changed?.Invoke(Value);

        if (IsMaximum && previousValue < 100)
        {
            LimitReached?.Invoke();

            Debug.LogWarning(
                "Restaurant violation limit reached!"
            );
        }
    }

    public void ResetMeter()
    {
        Value = 0;
        Changed?.Invoke(Value);
    }
}