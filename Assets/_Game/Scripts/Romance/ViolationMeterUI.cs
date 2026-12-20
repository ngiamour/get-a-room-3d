using System;
using UnityEngine;
using TMPro;

public class ViolationMeterUI : MonoBehaviour
{
    [SerializeField] private ViolationMeter meter;
    private TMP_Text meterText;

    private void Awake()
    {
        meterText = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (meter != null)
        {
            meter.Changed += Refresh;
            Refresh(meter.Value);
        }
    }

    private void OnDisable()
    {
        if (meter != null)
        {
            meter.Changed -= Refresh;
        }
    }

    private void Refresh(int value)
    {
        if (meterText == null)
        {
            return;
        }

        meterText.text = $"Violation: {value}%";
        meterText.color = value >= 70 ? Color.red : Color.white;
    }
}
