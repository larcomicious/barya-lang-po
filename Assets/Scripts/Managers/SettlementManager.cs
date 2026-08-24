using UnityEngine;
using TMPro;
using UnityEngine.UI;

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
    [SerializeField] private TMP_Text financialReflectionText;
    [SerializeField] private Button continueButton; 

    public void Initialize()
    {
        ClearReport();
        
        continueButton.onClick.AddListener(() => OnContinueRun());
    }
    public void StartSettlement(WeeklyReport report)
    {
        if (report == null)
        {
            Debug.LogError("Settlement received a null WeeklyReport.");
            return;
        }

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
        // financialReflectionText.text = GetFinancialReflection(report);

        Debug.Log("IN SETTLEMENT PHASE");
        // continue button
    }

    private void ClearReport()
    {
        weekReportTitleText.text = "";
        boundaryText.text = "";
        maintenanceText.text = "";
        eventsCostText.text = "";
        netIncomeText.text = "";
        startCapitalText.text = "";
        endCapitalText.text = "";

        jeep1Text.text = "";
        jeep2Text.text = "";
        jeep3Text.text = "";

        condition1Text.text = "";
        condition2Text.text = "";
        condition3Text.text = "";

        summaryText.text = "";
        // financialReflectionText.text = "";
    }

    private void DisplayFleet()
    {
        
    }

    private void DisplaySummary()
    {
        
    }

    private string GetFinancialReflection(WeeklyReport report)
    {
        if (report.NetIncome > 0)
            return "The operation remained profitable this week.";

        if (report.NetIncome == 0)
            return "The operation broke even this week.";

        return "The operation lost money this week.";
    }

    private void OnContinueRun()
    {
        gameManager.OnSettlementConfirmed();
    }
}
