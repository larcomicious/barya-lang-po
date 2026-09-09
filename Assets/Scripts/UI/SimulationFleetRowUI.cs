using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SimulationFleetRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text agreementText;
    [SerializeField] private TMP_Text conditionText;
    [SerializeField] private TMP_Text fatigueText;
    [SerializeField] private TMP_Text earningsText;
    [SerializeField] private TMP_Text routeStatusText;

    [SerializeField] private Slider routeProgressBar;

    public void Initialize(Jeepney jeepney)
    {
        Refresh(jeepney);
        SetProgress(0f);
    }

    public void Refresh(Jeepney jeepney)
    {
        if (jeepney == null)
            return;

        jeepneyNameText.text = jeepney.Name;

        if (jeepney.AssignedDriver != null)
        {
            driverNameText.text =
                jeepney.AssignedDriver.Name;

            agreementText.text =
                GetAgreementName(
                    jeepney.AssignedDriver.Agreement
                );

            fatigueText.text =
                $"FATIGUE {jeepney.AssignedDriver.Fatigue}";
        }

        conditionText.text =
            $"CONDITION {Mathf.RoundToInt(jeepney.ConditionValue)}";

        earningsText.text =
            $"₱{jeepney.CurrentEarnings:N0}";

        routeStatusText.text =
            "EN ROUTE";
    }

    public void SetProgress(float progress)
    {
        if (routeProgressBar == null)
            return;

        routeProgressBar.value =
            Mathf.Clamp01(progress);
    }

    private string GetAgreementName(
        DriverAgreement agreement)
    {
        switch (agreement)
        {
            case DriverAgreement.PushCollections:
                return "PUSH";

            case DriverAgreement.Balanced:
                return "BALANCED";

            case DriverAgreement.ProtectJeep:
                return "PROTECT";

            default:
                return "UNKNOWN";
        }
    }
}