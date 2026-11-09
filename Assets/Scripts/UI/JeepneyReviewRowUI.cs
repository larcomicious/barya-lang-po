using UnityEngine;
using TMPro;

public class JeepneyReviewRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text jeepneyNameText;
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text agreementText;
    [SerializeField] private TMP_Text maintenanceText;
    [SerializeField] private TMP_Text availabilityText;
    [SerializeField] private GameObject unavailableIndicator;

    public void Initialize(Jeepney jeepney, JeepneyPlan plan)
    {
        if (jeepney == null || plan == null)
            return;

        jeepneyNameText.text = jeepney.Name;

        driverNameText.text = jeepney.AssignedDriver == null
            ? "NO DRIVER"
            : jeepney.AssignedDriver.Name;

        bool available = jeepney.CanOperateToday;
        bool canReturn = jeepney.CanReturnToService;

        agreementText.text = canReturn
            ? GetAgreementDisplayName(plan.Agreement)
            : "NOT OPERATING";

        maintenanceText.text = plan.IsMaintenanceApplicable
            ? GetMaintenanceDisplayName(plan.MaintenanceTier)
            : "NOT APPLICABLE";

        if (unavailableIndicator != null)
            unavailableIndicator.SetActive(!canReturn);

        if (availabilityText != null)
        {
            availabilityText.text = canReturn
                ? "AVAILABLE"
                : jeepney.UnavailableReason.ToUpperInvariant();
        }
    }

    private string GetAgreementDisplayName(DriverAgreement agreement)
    {
        switch (agreement)
        {
            case DriverAgreement.ProtectJeep:
                return "PROTECT";

            case DriverAgreement.Balanced:
                return "BALANCED";

            case DriverAgreement.PushCollections:
                return "PUSH";

            default:
                return "UNKNOWN";
        }
    }

    private string GetMaintenanceDisplayName(MaintenanceTier tier)
    {
        switch (tier)
        {
            case MaintenanceTier.Minimal:
                return "MINIMAL";

            case MaintenanceTier.Basic:
                return "BASIC";

            case MaintenanceTier.Standard:
                return "STANDARD";

            case MaintenanceTier.Preventative:
                return "PREVENTATIVE";

            default:
                return "UNKNOWN";
        }
    }
}