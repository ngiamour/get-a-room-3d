using System.Text;
using UnityEngine;
using TMPro;

public class InventoryDebugUI : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;

    private TMP_Text display;

    private void Awake()
    {
        display = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.Changed += Refresh;

        Refresh();
    }

    private void Start()
    {
        Refresh();
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (inventory == null || display == null)
            return;

        StringBuilder text = new StringBuilder();

        for (int i = 0; i < inventory.Capacity; i++)
        {
            CarryableItem item = inventory.GetItem(i);

            bool selected =
                inventory.SelectedIndex == i;

            if (selected)
                text.Append("<color=#FFD46A><b>");

            text.Append(i + 1);
            text.Append(": ");

            text.Append(
                item != null ? item.ItemName : "Empty"
            );

            if (selected)
                text.Append("</b></color>");

            text.Append("    ");
        }

        display.text = text.ToString();
    }
}