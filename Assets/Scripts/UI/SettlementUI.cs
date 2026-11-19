using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public class SettlementUI : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private TMP_Text weekText;
    [SerializeField] private TMP_Text subtitleText;

    [Header("Financial Summary")]
    [SerializeField] private TMP_Text startingCapitalText;
    [SerializeField] private TMP_Text boundaryIncomeText;
    [SerializeField] private TMP_Text maintenanceText;
    [SerializeField] private TMP_Text eventExpensesText;
    [SerializeField] private TMP_Text eventIncomeText; // Optional; assign a TMP label in the Inspector to display event gains.
    [SerializeField] private TMP_Text cooperativeExpensesText;
    [SerializeField] private TMP_Text netIncomeText;
    [SerializeField] private TMP_Text endingCapitalText;

    [Header("Fleet")]
    [SerializeField] private Transform fleetContainer;
    [SerializeField] private SettlementFleetRowUI fleetRowPrefab;

    [Header("Summary")]
    [SerializeField] private TMP_Text summaryText;

    [Header("Actions")]
    [SerializeField] private Button continueButton;
    [SerializeField] private TMP_Text campaignStatusText;
    private SettlementState settlementState;
    private GameSessionData session;

    private readonly List<SettlementFleetRowUI> fleetRows = new();

    public void Initialize(SettlementState state, GameSessionData gameSession, WeeklyReport report)
    {
        settlementState = state;
        session = gameSession;

        continueButton.onClick.RemoveAllListeners();

        continueButton.onClick.AddListener(OnContinueClicked);

        BuildFleetRows();
        DisplayReport(report);
    }

    private void DisplayReport(WeeklyReport report)
    {
        if (report == null)
            return;

        weekText.text = $"WEEK {report.WeekNumber} SETTLEMENT";

        subtitleText.text = "WEEKLY OPERATION REPORT";

        startingCapitalText.text = $"₱{report.StartingCapital:N0}";

        boundaryIncomeText.text = $"+₱{report.BoundaryIncome:N0}";

        maintenanceText.text = $"-₱{report.MaintenanceExpenses:N0}";

        eventExpensesText.text = $"-₱{report.EventExpenses:N0}";

        if (eventIncomeText != null)
            eventIncomeText.text = $"+₱{report.EventIncome:N0}";

        cooperativeExpensesText.text = $"-₱{report.CooperativeExpenses:N0}";

        netIncomeText.text = $"{(report.NetIncome >= 0 ? "+" : "")}" + $"₱{report.NetIncome:N0}";

        endingCapitalText.text = $"₱{report.EndingCapital:N0}";

        summaryText.text = BuildSummary(report);

        if (!settlementState.CanContinueCampaign())
        {
            campaignStatusText.text = "OPERATION TERMINAL";
        }
        else if (
            session.CampaignStatus == CampaignStatus.Degraded)
        {
            campaignStatusText.text = "DEGRADED OPERATION";
        }
        else
        {
            campaignStatusText.text = "OPERATIONAL";
        }
    }

    
    private string BuildSummary(WeeklyReport report)
    {
        if (report.Assessment == null)
        {
            // Fallback for reports created before assessments existed.
            if (session.CampaignStatus == CampaignStatus.Degraded)
            {
                return
                    "The operation is continuing in a degraded state. " +
                    "Resources are limited and future planning may become " +
                    "increasingly difficult.";
            }

            if (report.NetIncome > 0)
            {
                return
                    "The fleet ended the week with a positive " +
                    "operating result.";
            }

            if (report.NetIncome == 0)
            {
                return "The fleet broke even this week.";
            }

            return
                "The fleet ended the week at a loss. " +
                "Review your maintenance, driver agreements, " +
                "and responses to operational events.";
        }

        WeeklyAssessment assessment = report.Assessment;

        string result = assessment.Headline + "\n\n" + assessment.Overview;

        if (assessment.Findings == null || assessment.Findings.Count == 0)
            return result;

        // Prioritize serious concerns over positive findings.
        var orderedFindings = assessment.Findings
            .OrderBy(f => f.Severity)
            .Take(4)
            .ToList();

        result += "\n\n";

        foreach (WeeklyAssessmentFinding finding in orderedFindings)
        {
            result +=
                "[" + finding.Category + "] " +
                finding.Title + "\n" +
                finding.Description + "\n\n";
        }

        return result.Trim();
    }


    private void BuildFleetRows()
    {
        foreach (Transform child in fleetContainer)
        {
            Destroy(child.gameObject);
        }

        fleetRows.Clear();

        foreach (Jeepney jeepney in session.Fleet)
        {
            SettlementFleetRowUI row = Instantiate(fleetRowPrefab, fleetContainer);

            row.Initialize(jeepney);
            fleetRows.Add(row);
        }
    }

    private void OnContinueClicked()
    {
        settlementState.ContinueToNextWeek();
    }

    public void Cleanup()
    {
        continueButton.onClick.RemoveAllListeners();

        foreach (Transform child in fleetContainer)
        {
            Destroy(child.gameObject);
        }

        fleetRows.Clear();

        settlementState = null;
        session = null;
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}