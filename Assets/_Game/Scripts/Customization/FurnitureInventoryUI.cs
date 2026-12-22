using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FurnitureInventoryUI : MonoBehaviour
{
    [SerializeField] private FurnitureInventory inventory;
    [SerializeField] private CustomizationController customization;
    [SerializeField] private Transform content;
    [SerializeField] private Button buttonPrefab;

    private readonly Dictionary<FurnitureDefinition, Button> buttons =
        new Dictionary<FurnitureDefinition, Button>();

    private void OnEnable()
    {
        inventory.Changed += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        inventory.Changed -= Refresh;
    }

    private void Refresh()
    {
        foreach (FurnitureDefinition definition in inventory.Definitions)
        {
            if (!buttons.TryGetValue(
                    definition, out Button button))
            {
                button = Instantiate(buttonPrefab, content);

                buttons.Add(definition, button);

                button.onClick.AddListener(() =>
                    customization.BeginPlaceFromInventory(definition));
            }

            int count = inventory.GetCount(definition);

            button.GetComponentInChildren<TMP_Text>().text =
                $"{definition.DisplayName} ({count})";

            button.interactable = count > 0;
        }
    }
}