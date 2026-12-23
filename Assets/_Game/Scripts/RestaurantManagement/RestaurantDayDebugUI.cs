using UnityEngine;
using TMPro;

public class RestaurantDayDebugUI : MonoBehaviour
{
    [SerializeField] private RestaurantDayController day;
    [SerializeField] private RestaurantEconomy economy;

    private TMP_Text display;

    private void Awake()
    {
        display = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        if (day == null || economy == null || display == null)
            return;

        string header = $"Day {day.DayNumber}\n";

        switch (day.Phase)
        {
            case RestaurantDayController.DayPhase.Resetting:
                display.text = header + "Preparing stock...";
                break;

            case RestaurantDayController.DayPhase.Planning:

                display.text = header +
                               "CLOSED - Planning\n" +
                               (day.CanOpenRestaurant
                                   ? "Ready for preparation"
                                   : day.OpeningBlockReason);

                break;

            case RestaurantDayController.DayPhase.Preparation:

                display.text = header +
                               $"PREPARATION - {Mathf.CeilToInt(day.PreparationRemaining)}s\n" +
                               "Restaurant opens automatically";

                break;

            case RestaurantDayController.DayPhase.Open:

                int seconds = Mathf.CeilToInt(
                    day.RemainingSeconds
                );

                display.text = header +
                    $"OPEN - {seconds / 60:00}:{seconds % 60:00}";
                break;

            case RestaurantDayController.DayPhase.Closing:
                display.text = header +
                    "CLOSING - Waiting for customers";
                break;

            case RestaurantDayController.DayPhase.Summary:

                string result = day.FailedDay
                    ? "FAILED - Violation limit"
                    : "DAY COMPLETED";

                string satisfaction = economy.ResolvedOrders > 0
                    ? $"{economy.AverageSatisfaction}%"
                    : "--";

                display.text =
                    header +
                    $"{result}\n" +
                    $"Revenue: {economy.TotalRevenue}\n" +
                    $"Expenses: {economy.TotalExpenses}\n" +
                    $"Profit: {economy.NetProfit}\n" +
                    $"Tips: {economy.TotalTips}\n" +
                    $"Served: {economy.CompletedOrders}\n" +
                    $"Lost: {economy.CancelledOrders}\n" +
                    $"Satisfaction: {satisfaction}\n" +
                    $"Violations: {day.Violations}%\n" +
                    $"Balance: {economy.Balance}";

                break;
        }
    }
}