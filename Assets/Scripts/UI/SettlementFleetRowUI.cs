using UnityEngine;
using TMPro;

public class SettlementFleetRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text conditionText;
    [SerializeField] private TMP_Text fatigueText;
    [SerializeField] private TMP_Text trustText;

    [SerializeField] private TMP_Text availabilityText;
    [SerializeField] private GameObject unavailableIndicator;

    public void Initialize(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        jeepneyNameText.text = jeepney.Name;

        bool available = jeepney.CanOperateToday;

        if (unavailableIndicator != null)
            unavailableIndicator.SetActive(!available);

        if (availabilityText != null)
        {
            availabilityText.text = available
                ? "AVAILABLE"
                : jeepney.UnavailableReason.ToUpperInvariant();
        }

        if (jeepney.AssignedDriver != null)
        {
            driverNameText.text = jeepney.AssignedDriver.Name;
            fatigueText.text = $"FATIGUE {jeepney.AssignedDriver.Fatigue}";
            trustText.text = $"TRUST {jeepney.AssignedDriver.Trust}";
        }
        else
        {
            driverNameText.text = "NO DRIVER";
            fatigueText.text = "FATIGUE —";
            trustText.text = "TRUST —";
        }

        conditionText.text = jeepney.IsPermanentlyLost
            ? "CONDITION —"
            : $"CONDITION {Mathf.RoundToInt(jeepney.ConditionValue)}";
    }
}