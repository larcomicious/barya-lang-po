using UnityEngine;
using TMPro;
using System;

public class FleetStatusRow : MonoBehaviour
{
    [SerializeField] private TMP_Text jeepNameText;
    [SerializeField] private TMP_Text conditionText;
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text driverAgreementText;
    [SerializeField] private TMP_Text budgetText;
    [SerializeField] private TMP_Text earningsText;

    private Jeepney jeep;

    public void Initialize(Jeepney assignedJeep)
    {
        jeep = assignedJeep;
        Refresh();
        RefreshEarnings();
    }
    
    public void Refresh()
    {
        jeepNameText.text = jeep.Name;
        conditionText.text = jeep.Condition.ToString();
        driverNameText.text = jeep.AssignedDriver.Name;
        driverAgreementText.text = AssignDriverAgreement(jeep.AssignedDriver.Agreement);
        budgetText.text = $"₱{jeep.OperatingBudget:0}";
    }

    public void RefreshEarnings()
    {
        earningsText.text = $"Earnings: ₱{jeep.GetCurrentEarnings():0}";
    }

    private string AssignDriverAgreement(DriverAgreement agreement)
    {
        switch (agreement)
        {
            case DriverAgreement.PushCollections:
                return "Push Collections";
            case DriverAgreement.Balanced:
                return "Balanced";
            case DriverAgreement.ProtectJeep:
                return "Protect The Jeep";
            default:
                return "Balanced";
        }
    }
}
