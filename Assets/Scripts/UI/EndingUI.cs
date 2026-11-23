using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;

public class EndingUI : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private TMP_Text outcomeTitleText;
    [SerializeField] private TMP_Text weekReachedText;
    [SerializeField] private TMP_Text endingDescriptionText;

    [Header("Campaign Stats")]
    [SerializeField] private TMP_Text finalCapitalText;
    [SerializeField] private TMP_Text finalFleetText;
    [SerializeField] private TMP_Text modernizationReadinessText;
    [SerializeField] private TMP_Text failureWeekText;

    [Header("Campaign Recap")]
    [SerializeField] private TMP_Text campaignRecapText;

    [Header("Actions")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button endButton;

    private EndingState endingState;
    private GameSessionData session;

    public void Initialize(EndingState state, GameSessionData gameSession)
    {
        endingState = state;
        session = gameSession;

        DisplayEnding();
        SetupActions();
    }
    private void SetupActions()
    {
        continueButton.onClick.RemoveAllListeners();
        endButton.onClick.RemoveAllListeners();

        bool canContinue = endingState.CanContinueAfterFailure();

        continueButton.gameObject.SetActive(canContinue);

        if (canContinue)
        {
            continueButton.onClick.AddListener(OnContinueClicked);
        }

        endButton.onClick.AddListener(OnEndClicked);
    }

    private void DisplayEnding()
    {
        CampaignOutcome outcome = session.CampaignOutcome;

        outcomeTitleText.text = GetOutcomeTitle(outcome);

        weekReachedText.text = $"WEEK {session.CurrentWeek} / {CampaignManager.MaximumWeeks}";

        endingDescriptionText.text = GetOutcomeDescription(outcome);

        finalCapitalText.text = $"₱{session.Capital:N0}";

        finalFleetText.text = $"{GetOperationalFleetCount()} / " + $"{session.Fleet.Count}";

        modernizationReadinessText.text = $"{session.ModernizationReadiness}%";

        if (session.FailureWeek > 0)
        {
            failureWeekText.text =
                $"CAMPAIGN FAILURE: WEEK {session.FailureWeek}";
        }
        else
        {
            failureWeekText.text = "";
        }

        if (campaignRecapText != null)
        {
            campaignRecapText.text = BuildCampaignRecap();
        }
    }

    private void OnContinueClicked()
    {
        endingState.ContinueAfterFailure();
    }

    private void OnEndClicked()
    {
        endingState.EndCampaign();
    }

    private string GetOutcomeTitle(CampaignOutcome outcome)
    {
        switch (outcome)
        {
            case CampaignOutcome.Confiscated:
                return "CONFISCATED";

            case CampaignOutcome.BuriedInDebt:
                return "BURIED IN DEBT";

            case CampaignOutcome.LeftBehind:
                return "LEFT BEHIND";

            case CampaignOutcome.RunToTheGround:
                return "RUN TO THE GROUND";

            case CampaignOutcome.Bankruptcy:
                return "BANKRUPTCY";

            case CampaignOutcome.StillStanding:
                return "STILL STANDING";

            default:
                return "CAMPAIGN ENDED";
        }
    }

    private string GetOutcomeDescription(CampaignOutcome outcome)
    {
        switch (outcome)
        {
            case CampaignOutcome.Confiscated:
                return
                    "Your franchise is no longer able to " +
                    "operate under the conditions imposed by " +
                    "the modernization transition. The road " +
                    "you built your livelihood on no longer " +
                    "has a place for you.";

            case CampaignOutcome.BuriedInDebt:
                return
                    "You joined the cooperative and followed " +
                    "the path toward modernization, but the " +
                    "collective financial burden became " +
                    "unsustainable.";

            case CampaignOutcome.LeftBehind:
                return
                    "Your fleet is insufficient now. Without " +
                    "your units, the operation can no longer " +
                    "generate enough income to remain viable.";

            case CampaignOutcome.RunToTheGround:
                return
                    "One by one, the engines gave out. The signs " +
                    "were there for weeks, but there was never " +
                    "enough left after the costs of keeping the " +
                    "operation alive to fix them properly.";

            case CampaignOutcome.Bankruptcy:
                return
                    "You could no longer keep the operation " +
                    "running. There was not enough capital to " +
                    "form another viable plan for the remaining fleet.";

            case CampaignOutcome.StillStanding:
                return
                    "You made it. Week after week, payment after " +
                    "payment, problem after problem. You are still " +
                    "standing, even though the larger pressures " +
                    "surrounding your livelihood remain.";

            default:
                return
                    "The campaign has ended.";
        }
    }


    private string BuildCampaignRecap()
    {
        System.Text.StringBuilder recap =
            new System.Text.StringBuilder();

        recap.AppendLine("CAMPAIGN RECORD");
        recap.AppendLine();

        string pathway =
            session.ConsolidationStatus ==
            ConsolidationStatus.CooperativeMember
                ? "COOPERATIVE PATHWAY"
                : "INDEPENDENT PATHWAY";

        recap.AppendLine(pathway);
        recap.AppendLine();

        recap.AppendLine("FINAL OPERATING POSITION");
        recap.AppendLine(
            $"Regulatory Pressure: {session.RegulatoryPressure}/100"
        );

        recap.AppendLine(
            $"Modernization Readiness: " +
            $"{session.ModernizationReadiness}/100"
        );

        if (session.IsCooperativeMember)
        {
            recap.AppendLine(
                $"Cooperative Shares: " +
                $"₱{session.CooperativeSharePaid:N0} / " +
                $"₱{GameSessionData.CooperativeShareRequirement:N0}"
            );

            recap.AppendLine(
                $"Outstanding Cooperative Debt: " +
                $"₱{session.CooperativeDebt:N0}"
            );
        }

        recap.AppendLine();

        recap.AppendLine("WEEKLY RECORD");

        if (session.WeeklyReports != null)
        {
            foreach (WeeklyReport report in session.WeeklyReports)
            {
                if (report == null)
                    continue;

                string milestone =
                    string.IsNullOrWhiteSpace(report.MilestoneTitle)
                        ? $"WEEK {report.WeekNumber}"
                        : report.MilestoneTitle;

                string financialResult =
                    report.NetIncome >= 0
                        ? $"+₱{report.NetIncome:N0}"
                        : $"-₱{Math.Abs(report.NetIncome):N0}";

                recap.AppendLine(
                    $"WEEK {report.WeekNumber} | {milestone}"
                );

                recap.AppendLine(
                    $"Net Result: {financialResult}"
                );

                AddVehicleLossesToRecap(recap, report);

                recap.AppendLine();
            }
        }

        AddCampaignEventsToRecap(recap);

        if (session.FailureWeek > 0)
        {
            recap.AppendLine(
                $"OPERATION TERMINATED IN WEEK {session.FailureWeek}"
            );
        }
        else if (session.CurrentWeek >= CampaignManager.MaximumWeeks)
        {
            recap.AppendLine(
                "SIX-WEEK CAMPAIGN COMPLETED"
            );
        }

        return recap.ToString().Trim();
    }


    private void AddVehicleLossesToRecap(
        System.Text.StringBuilder recap,
        WeeklyReport report)
    {
        if (report.WeekStartState == null ||
            report.WeekEndState == null ||
            report.WeekEndState.Fleet == null)
        {
            return;
        }

        foreach (JeepneyStateSnapshot vehicle
            in report.WeekEndState.Fleet)
        {
            if (vehicle == null ||
                !vehicle.IsPermanentlyLost)
            {
                continue;
            }

            bool wasAlreadyLost = false;

            if (report.WeekStartState.Fleet != null)
            {
                foreach (JeepneyStateSnapshot previous
                    in report.WeekStartState.Fleet)
                {
                    if (previous == null)
                        continue;

                    if (previous.Id == vehicle.Id &&
                        previous.IsPermanentlyLost)
                    {
                        wasAlreadyLost = true;
                        break;
                    }
                }
            }

            if (wasAlreadyLost)
                continue;

            recap.AppendLine(
                $"  VEHICLE LOST: {vehicle.Name}"
            );

            recap.AppendLine(
                $"  Cause: {vehicle.PermanentLossReason}"
            );
        }
    }


    
private class EventHighlight
{
    public WeeklyReport Report;
    public WeeklyEventRecord Record;
    public int Score;
}

    private void AddCampaignEventsToRecap(
        System.Text.StringBuilder recap)
    {
        if (session.WeeklyReports == null)
            return;

        List<EventHighlight> candidates =
            new List<EventHighlight>();

        foreach (WeeklyReport report in session.WeeklyReports)
        {
            if (report == null || report.EventHistory == null)
                continue;

            foreach (WeeklyEventRecord record in report.EventHistory)
            {
                if (record == null)
                    continue;

                // Exclude mandatory milestones and notices.
                if (record.Category == EventCategory.Milestone)
                    continue;

                if (!string.IsNullOrEmpty(record.EventId) &&
                    record.EventId.ToLower().Contains("modernization_notice"))
                    continue;

                // Only consider decisions actually made by the player.
                if (string.IsNullOrWhiteSpace(record.ChoiceText))
                    continue;

                // Require at least one recorded consequence.
                if (record.AppliedChanges == null ||
                    record.AppliedChanges.Count == 0)
                    continue;

                int score = ScoreEvent(record);

                candidates.Add(new EventHighlight
                {
                    Report = report,
                    Record = record,
                    Score = score
                });
            }
        }

        // Select the three most consequential events.
        List<EventHighlight> selected = candidates
            .OrderByDescending(e => e.Score)
            .ThenBy(e => e.Report.WeekNumber)
            .ThenBy(e => e.Record.Day)
            .Take(3)
            .OrderBy(e => e.Report.WeekNumber)
            .ThenBy(e => e.Record.Day)
            .ToList();

        recap.AppendLine();
        recap.AppendLine("KEY DECISIONS");

        if (selected.Count == 0)
        {
            recap.AppendLine(
                "No major operational decisions were recorded."
            );

            return;
        }

        foreach (EventHighlight highlight in selected)
        {
            WeeklyEventRecord record = highlight.Record;

            recap.AppendLine();

            recap.AppendLine(
                $"WEEK {highlight.Report.WeekNumber}, DAY {record.Day}"
            );

            recap.AppendLine(record.Title);

            if (!string.IsNullOrWhiteSpace(record.TargetJeepneyName))
            {
                recap.AppendLine(
                    $"Affected: {record.TargetJeepneyName}"
                );
            }

            if (!string.IsNullOrWhiteSpace(record.TargetDriverName))
            {
                recap.AppendLine(
                    $"Driver: {record.TargetDriverName}"
                );
            }

            recap.AppendLine(
                $"Decision: {record.ChoiceText}"
            );

            if (!string.IsNullOrWhiteSpace(record.ChoiceSummary))
            {
                recap.AppendLine(record.ChoiceSummary);
            }

            // Show up to two recorded consequences.
            int changesShown = 0;

            foreach (SimulationChange change in record.AppliedChanges)
            {
                if (change == null ||
                    string.IsNullOrWhiteSpace(change.Message))
                    continue;

                if (changesShown >= 2)
                    break;

                recap.AppendLine($"- {change.Message}");
                changesShown++;
            }
        }
    }

    private int ScoreEvent(WeeklyEventRecord record)
    {
        int score = 0;

        // Base importance from event category.
        switch (record.Category)
        {
            case EventCategory.Mechanical:
                score = 70;
                break;

            case EventCategory.Regulatory:
                score = 65;
                break;

            case EventCategory.Financial:
                score = 60;
                break;

            case EventCategory.Driver:
                score = 55;
                break;

            case EventCategory.Cooperative:
                score = 50;
                break;

            case EventCategory.Operational:
                score = 40;
                break;

            default:
                score = 30;
                break;
        }

        // More recorded consequences generally indicate
        // a more significant decision.
        score += Mathf.Min(record.AppliedChanges.Count, 4) * 5;

        string consequenceText = "";

        foreach (SimulationChange change in record.AppliedChanges)
        {
            if (change != null)
                consequenceText += " " + change.Message;
        }

        consequenceText = consequenceText.ToLower();

        // Severe consequences receive additional priority.
        if (ContainsAny(consequenceText,
            "permanently lost",
            "permanent loss",
            "resigned",
            "fleet suspension",
            "suspended"))
        {
            score += 40;
        }

        if (ContainsAny(consequenceText,
            "debt",
            "fine",
            "enforcement",
            "regulatory pressure",
            "failed"))
        {
            score += 25;
        }

        if (ContainsAny(consequenceText,
            "condition",
            "fatigue",
            "trust",
            "unavailable",
            "repair"))
        {
            score += 15;
        }

        return score;
    }

    private bool ContainsAny(string source, params string[] keywords)
    {
        foreach (string keyword in keywords)
        {
            if (source.Contains(keyword))
                return true;
        }

        return false;
    }



    private int GetOperationalFleetCount()
    {
        int count = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            if (jeepney.CanReturnToService)
            {
                count++;
            }
        }

        return count;
    }

    public void Cleanup()
    {
        endButton.onClick.RemoveAllListeners();

        endingState = null;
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