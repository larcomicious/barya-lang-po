using UnityEngine;
using TMPro;

public class SettlementManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TMP_Text weekReportTitleText;  
    [SerializeField] private TMP_Text boundaryText;  
    [SerializeField] private TMP_Text maintenanceText;  
    [SerializeField] private TMP_Text eventsCostText;  
    [SerializeField] private TMP_Text netIncomeText;  
    [SerializeField] private TMP_Text startCapitalText;  
    [SerializeField] private TMP_Text endCapitalText;  
    [SerializeField] private TMP_Text jeep1Text;  
    [SerializeField] private TMP_Text jeep2Text;  
    [SerializeField] private TMP_Text jeep3Text;  
    [SerializeField] private TMP_Text condition1Text;  
    [SerializeField] private TMP_Text condition2Text;  
    [SerializeField] private TMP_Text condition3Text;  
    [SerializeField] private TMP_Text summaryText;

    public void Initialize()
    {
        summaryText.text = "";
    }
    public void StartSettlement(WeeklyReport report)
    {
        weekReportTitleText.text = $"WEEK {report.WeekNumber} REPORT";
        boundaryText.text = $"₱{report.BoundaryIncome:0}";
        maintenanceText.text = $"₱{report.MaintenanceExpenses:0}";
        eventsCostText.text = $"₱{report.EventExpenses:0}";
        netIncomeText.text = $"₱{report.NetIncome:0}";
        startCapitalText.text = $"₱{report.StartingCapital:0}";
        endCapitalText.text = $"₱{report.EndingCapital:0}";

        jeep1Text.text = report.FleetSnapshot[0].Name;
        jeep2Text.text = report.FleetSnapshot[1].Name;
        jeep3Text.text = report.FleetSnapshot[2].Name;
        condition1Text.text = report.FleetSnapshot[0].Condition.ToString();
        condition2Text.text = report.FleetSnapshot[1].Condition.ToString();
        condition3Text.text = report.FleetSnapshot[2].Condition.ToString();

        summaryText.text = "";
        foreach(string line in report.Summary)
        {
            summaryText.text += $"• {line}\n";
        }
    }
}
