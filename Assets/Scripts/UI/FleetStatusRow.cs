using UnityEngine;
using TMPro;

public class FleetStatusRow : MonoBehaviour
{
    [SerializeField] private TMP_Text jeepNameText;
    [SerializeField] private TMP_Text driverNameText;
    [SerializeField] private TMP_Text conditionText;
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
        driverNameText.text = jeep.AssignedDriver.Name;
        conditionText.text = jeep.Condition.ToString();
        budgetText.text = $"₱{jeep.OperatingBudget:0}";
    }

    public void RefreshEarnings()
    {
        earningsText.text = $"Earnings: ₱{jeep.CurrentEarnings:0}";
    }
}
