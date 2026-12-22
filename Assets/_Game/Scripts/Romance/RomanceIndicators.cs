using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class RomanceIndicators : MonoBehaviour
{
    [SerializeField] private RomanceManager romanceManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TMP_Text indicatorPrefab;

    [SerializeField] private float heightOffset = 1.7f;
    [SerializeField] private bool showAllPairs = true;

    private readonly Dictionary<RomancePair, TMP_Text> indicators = new Dictionary<RomancePair, TMP_Text>();
    private readonly HashSet<RomancePair> visiblePairs = new HashSet<RomancePair>();
    private readonly List<RomancePair> expiredIndicators = new List<RomancePair>();

    private void LateUpdate()
    {
        if(romanceManager == null || playerCamera == null || indicatorPrefab == null)
            return;
        
        visiblePairs.Clear();

        foreach (RomancePair pair in romanceManager.ActivePairs)
        {
            if (!pair.IsEligible)
                continue;

            if(!showAllPairs && pair.Incident == null)
                continue;

            visiblePairs.Add(pair);

            if (!indicators.TryGetValue(pair, out TMP_Text indicator) || indicator == null)
            {
                indicator = Instantiate(indicatorPrefab, transform);
                indicators[pair] = indicator;
            }

            Vector3 midpoint = (pair.First.transform.position + pair.Second.transform.transform.position) * 0.5f;
            indicator.transform.position = midpoint + Vector3.up * heightOffset;
            indicator.transform.rotation = playerCamera.transform.rotation;

            if (pair.Incident != null)
            {
                RomanceIncident incident = pair.Incident;

                string behaviour = incident.Behaviour switch
                {
                    RomanceBehaviour.HoldingHands => "HOLDING HANDS",
                    RomanceBehaviour.Hugging => "HUGGING",
                    RomanceBehaviour.Kissing => "KISSING",
                    _ => "ROMANCE"
                };

                indicator.text = incident.GraceRemaining > 0f
                    ? $"{behaviour}\nGrace: {incident.GraceRemaining:0.0}s"
                    : $"{behaviour}\nVIOLATION";

                indicator.color = Color.red;
            }
            else if (!pair.IsCompatible)
            {
                indicator.text = "Neutral";
                indicator.color = Color.gray;
            }
            else if (pair.AreBothEating)
            {
                indicator.text = "Both eating\nRomance paused";
                indicator.color = Color.green;
            }
            else if (pair.CalmRemaining > 0f)
            {
                indicator.text =
                    $"Cooldown: {pair.CalmRemaining:0.0}s";

                indicator.color = Color.white;
            }
            else if (pair.IsAnyoneEating)
            {
                indicator.text = "Eating\nReduced romance chance";
                indicator.color = Color.green;
            }
            else
            {
                indicator.text = "Compatible";
                indicator.color = Color.white;
            }
        }
        expiredIndicators.Clear();

        foreach (var entry in indicators)
        {
            if(!visiblePairs.Contains(entry.Key))
                expiredIndicators.Add(entry.Key);
        }

        foreach (RomancePair pair in expiredIndicators)
        {
            if(indicators[pair] != null)
                Destroy(indicators[pair].gameObject);

            indicators.Remove(pair);
        }
    }

    private void OnDisable()
    {
        List<TMP_Text> snapshot =
            new List<TMP_Text>(indicators.Values);

        indicators.Clear();
        visiblePairs.Clear();
        expiredIndicators.Clear();

        foreach (TMP_Text indicator in snapshot)
        {
            if (indicator != null)
                Destroy(indicator.gameObject);
        }
    }
}
