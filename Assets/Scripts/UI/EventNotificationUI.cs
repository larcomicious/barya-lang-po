using UnityEngine;
using TMPro;

public class EventNotificationUI : MonoBehaviour
{
    [Header("Event Information")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private TMP_Text urgencyText;
    [SerializeField] private TMP_Text responseTimeText;
    [SerializeField] private TMP_Text handlingTimeText;

    private GameEvent gameEvent;

    public void Initialize(GameEvent newEvent)
    {
        gameEvent = newEvent;
        Refresh();
    }

    public void Refresh()
    {
        if (gameEvent == null)
            return;

        if (titleText != null)
            titleText.text = gameEvent.Title;

        if (targetText != null)
        {
            string targetName = "DISPATCH";

            if (gameEvent.TargetJeepney != null)
            {
                targetName =
                    gameEvent.TargetJeepney.AssignedDriver != null
                        ? gameEvent.TargetJeepney.AssignedDriver.Name
                        : gameEvent.TargetJeepney.Name;
            }

            targetText.text = targetName;
        }

        if (urgencyText != null)
        {
            urgencyText.text = gameEvent.Urgency switch
            {
                EventUrgency.Urgent => "URGENT",
                EventUrgency.TimeSensitive => "TIME-SENSITIVE",
                _ => "NORMAL"
            };
        }

        RefreshResponseTime();
        RefreshHandlingTime();
    }

    private void RefreshResponseTime()
    {
        if (responseTimeText == null)
            return;

        if (!gameEvent.HasResponseDeadline)
        {
            responseTimeText.text = "NO DEADLINE";
            return;
        }

        if (!gameEvent.ResponseWindowStarted)
        {
            responseTimeText.text = "WAITING";
            return;
        }

        responseTimeText.text =
            FormatDuration(gameEvent.RemainingResponseMinutes)
            + " REMAINING";
    }

    private void RefreshHandlingTime()
    {
        if (handlingTimeText == null)
            return;

        int minimum = int.MaxValue;
        int maximum = 0;

        if (gameEvent.Choices != null)
        {
            foreach (EventChoice choice in gameEvent.Choices)
            {
                if (choice == null || choice.HandlingTimeMinutes <= 0)
                    continue;

                minimum = Mathf.Min(minimum, choice.HandlingTimeMinutes);
                maximum = Mathf.Max(maximum, choice.HandlingTimeMinutes);
            }
        }

        if (maximum == 0)
        {
            handlingTimeText.text = "HANDLING: —";
        }
        else if (minimum == maximum)
        {
            handlingTimeText.text = $"HANDLING: {minimum} MIN";
        }
        else
        {
            handlingTimeText.text =
                $"HANDLING: {minimum}–{maximum} MIN";
        }
    }

    private string FormatDuration(float remainingMinutes)
    {
        int totalMinutes = Mathf.CeilToInt(
            Mathf.Max(0f, remainingMinutes)
        );

        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;

        if (hours > 0)
            return $"{hours}h {minutes:00}m";

        return $"{minutes}m";
    }
}