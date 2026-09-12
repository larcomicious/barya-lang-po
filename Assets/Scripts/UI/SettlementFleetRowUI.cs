using UnityEngine;
using TMPro;

public class SettlementFleetRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text conditionText;
    [SerializeField] private TMP_Text fatigueText;
    [SerializeField] private TMP_Text trustText;

    public void Initialize(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        jeepneyNameText.text =
            jeepney.Name;

        if (jeepney.AssignedDriver != null)
        {
            driverNameText.text =
                jeepney.AssignedDriver.Name;

            fatigueText.text =
                $"FATIGUE {jeepney.AssignedDriver.Fatigue}";

            trustText.text =
                $"TRUST {jeepney.AssignedDriver.Trust}";
        }

        conditionText.text =
            $"CONDITION {Mathf.RoundToInt(jeepney.ConditionValue)}";
    }
}