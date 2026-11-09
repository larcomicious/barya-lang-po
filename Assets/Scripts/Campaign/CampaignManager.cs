using UnityEngine;

public class CampaignManager
{
    private readonly GameSessionData session;
    public const int MaximumWeeks = 6;
    public const int RegulatoryFailureThreshold = 100;
    private bool allowPostFailureContinuation;
    public CampaignManager(GameSessionData gameSession, bool allowContinue)
    {
        session = gameSession;
        allowPostFailureContinuation = allowContinue;
    }

    public bool IsCampaignComplete()
    {
        return session.CurrentWeek >= MaximumWeeks;
    }

    public bool IsNormalFinalWeek()
    {
        return
            session.CampaignStatus ==
            CampaignStatus.Operational &&
            session.CurrentWeek == MaximumWeeks;
    }

    public bool CanContinueAfterFailure()
    {
        if (!allowPostFailureContinuation)
            return false;

        if (session.CampaignStatus != CampaignStatus.Failed)
        {
            return false;
        }

        if (session.CurrentWeek >= MaximumWeeks)
        {
            return false;
        }

        if (!CanContinueCampaign())
        {
            return false;
        }

        // For now, specifically allow continuation
        // after fleet attrition failures.
        if (!session.HasFleetAttritionFailure)
        {
            return false;
        }

        return true;
    }

    public bool ContinueAfterFailure()
    {
        if (!CanContinueAfterFailure())
            return false;

        session.CampaignStatus =
            CampaignStatus.Degraded;

        bool advanced =
            AdvanceWeek();

        if (!advanced)
            return false;

        Debug.Log(
            $"Player chose to continue after " +
            $"failure. Entering Week " +
            $"{session.CurrentWeek} in degraded mode."
        );

        return true;
    }

    public CampaignMilestone GetCurrentMilestone()
    {
        switch (session.CurrentWeek)
        {
            case 1:
                return CampaignMilestone.Establishment;

            case 2:
                return CampaignMilestone.Pressure;

            case 3:
                return CampaignMilestone.ConsolidationDecision;

            case 4:
                return CampaignMilestone.Escalation;

            case 5:
                return CampaignMilestone.Crisis;

            case 6:
                return CampaignMilestone.FinalWindow;

            default:
                return CampaignMilestone.FinalWindow;
        }
    }

    public string GetMilestoneTitle()
    {
        switch (GetCurrentMilestone())
        {
            case CampaignMilestone.Establishment:
                return "ESTABLISHMENT";

            case CampaignMilestone.Pressure:
                return "PRESSURE";

            case CampaignMilestone.ConsolidationDecision:
                return "CONSOLIDATION DECISION";

            case CampaignMilestone.Escalation:
                return "ESCALATION";

            case CampaignMilestone.Crisis:
                return "CRISIS";

            case CampaignMilestone.FinalWindow:
                return "FINAL WINDOW";

            default:
                return "UNKNOWN";
        }
    }

    public string GetMilestoneDescription()
    {
        switch (GetCurrentMilestone())
        {
            case CampaignMilestone.Establishment:
                return "Keep the operation running.";

            case CampaignMilestone.Pressure:
                return "Maintain stability as operational pressures increase.";

            case CampaignMilestone.ConsolidationDecision:
                return "Decide how to approach the transition toward consolidation and modernization.";

            case CampaignMilestone.Escalation:
                return "Manage the consequences of your earlier decisions.";

            case CampaignMilestone.Crisis:
                return "Keep the fleet viable under increasing pressure.";

            case CampaignMilestone.FinalWindow:
                return "Reach the end of the campaign and face the final outcome.";

            default:
                return "";
        }
    }

    public bool AdvanceWeek()
    {

        if (session.CurrentWeek >= MaximumWeeks)
        {
            Debug.Log($"Cannot advance beyond Week 6.");

            return false;
        }

        session.CurrentWeek++;

        Debug.Log($"Campaign advanced to Week {session.CurrentWeek}.");

        return true;
    }

    public void CheckFailureConditions()
    {
        RefreshRegulatoryFailureFlag();

        CheckFleetAttrition();
        CheckMechanicalAttrition();

        EvaluateCampaignStatus();

        session.CampaignCheck();
    }


    private void CheckFleetAttrition()
    {
        int lostUnits = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            if (jeepney.IsPermanentlyLost)
                lostUnits++;
        }

        if (lostUnits >= 2)
            session.HasFleetAttritionFailure = true;
    }

    private void CheckMechanicalAttrition()
    {
        int mechanicalLosses = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            if (jeepney.IsPermanentlyLost && jeepney.PermanentLossReason == PermanentLossReason.Mechanical)
            {
                mechanicalLosses++;
            }
        }

        if (mechanicalLosses >= 2)
        {
            session.HasMechanicalAttritionFailure = true;
        }
    }


    public bool HasStructuralFailure()
    {
        return session.HasRegulatoryFailure || session.HasCooperativeDebtFailure || session.HasFleetAttritionFailure;
    }

    public CampaignOutcome EvaluateFinalOutcome()
    {
        if (session.CampaignOutcome != CampaignOutcome.None)
        {
            return session.CampaignOutcome;
        }

        session.CampaignOutcome =
            CampaignOutcome.StillStanding;

        return session.CampaignOutcome;
    }

    public string GetMilestoneAnnouncement()
    {
        switch (GetCurrentMilestone())
        {
            case CampaignMilestone.Establishment:
                return
                    "WEEK 1 — ESTABLISHMENT\n" + "Keep the operation running.";

            case CampaignMilestone.Pressure:
                return
                    "WEEK 2 — PRESSURE\n" + "Operational pressures are beginning to increase.";

            case CampaignMilestone.ConsolidationDecision:
                return
                    "WEEK 3 — CONSOLIDATION DECISION\n" + "A cooperative pathway is now available.";

            case CampaignMilestone.Escalation:
                return
                    "WEEK 4 — ESCALATION\n" + "The consequences of earlier decisions are becoming more significant.";

            case CampaignMilestone.Crisis:
                return
                    "WEEK 5 — CRISIS\n" + "The operation is under increasing pressure.";

            case CampaignMilestone.FinalWindow:
                return
                    "WEEK 6 — FINAL WINDOW\n" + "The campaign is approaching its final outcome.";

            default:
                return "";
        }
    }

    public int GetDifficultyLevel() // to be used with event system
    {
        switch (session.CurrentWeek)
        {
            case 1:
                return 0;

            case 2:
                return 1;

            case 3:
                return 2;

            case 4:
                return 3;

            case 5:
                return 4;

            case 6:
                return 5;

            default:
                return 5;
        }
    }

    public int ApplyWeeklyPressure()
    {
        int basePressure = 0;

        switch (session.CurrentWeek)
        {
            case 1:
                basePressure = 0;
                break;

            case 2:
                basePressure = 5;
                break;

            case 3:
                basePressure = 10;
                break;

            case 4:
                basePressure = 15;
                break;

            case 5:
                basePressure = 20;
                break;

            case 6:
                basePressure = 25;
                break;

            default:
                basePressure = 25;
                break;
        }

        bool isCooperativeMember = session.ConsolidationStatus == ConsolidationStatus.CooperativeMember;

        int actualPressure = basePressure;

        if (isCooperativeMember)
        {
            // Cooperative membership reduces the rate
            // of regulatory pressure for this prototype.
            actualPressure = Mathf.RoundToInt(basePressure * 0.4f);
        }

        session.RegulatoryPressure =
            Mathf.Clamp(
                session.RegulatoryPressure +
                actualPressure,
                0,
                RegulatoryFailureThreshold
            );

        RefreshRegulatoryFailureFlag();

        Debug.Log(
            $"Regulatory Pressure: " +
            $"{session.RegulatoryPressure}/{RegulatoryFailureThreshold} " +
            $"(+{actualPressure})"
        );

        return actualPressure;
    }

    public void RefreshRegulatoryFailureFlag()
    {
        if (session.RegulatoryPressure < RegulatoryFailureThreshold)
            return;

        if (!session.HasRegulatoryFailure)
        {
            Debug.LogWarning(
                "[CampaignManager] Regulatory failure threshold reached."
            );
        }

        session.HasRegulatoryFailure = true;
    }

    public string GetFailureMessage()
    {
        if (session.HasRegulatoryFailure)
        {
            return
                "The operation has reached a regulatory failure state.";
        }

        if (session.HasFleetAttritionFailure)
        {
            return
                "Two fleet units have been permanently lost. " +
                "The operation is no longer viable under normal conditions.";
        }

        if (session.HasCooperativeDebtFailure)
        {
            return
                "The cooperative share financing obligation " +
                "could no longer be sustained.";
        }

        return "";
    }

    public CampaignOutcome EvaluateFailureOutcome()
    {
        if (session.HasRegulatoryFailure)
        {
            session.CampaignOutcome = CampaignOutcome.Confiscated;

            return session.CampaignOutcome;
        }

        if (session.HasFleetAttritionFailure)
        {
            if (session.HasMechanicalAttritionFailure)
            {
                session.CampaignOutcome = CampaignOutcome.RunToTheGround;
            }
            else
            {
                session.CampaignOutcome = CampaignOutcome.LeftBehind;
            }

            return session.CampaignOutcome;
        }

        if (session.HasCooperativeDebtFailure)
        {
            session.CampaignOutcome = CampaignOutcome.BuriedInDebt;

            return session.CampaignOutcome;
        }

        // If none of the specific failure narratives apply,
        // the operation simply became financially / operationally
        // impossible to continue.
        session.CampaignOutcome = CampaignOutcome.Bankruptcy;

        return session.CampaignOutcome;
    }

    public void EnterDegradedState()
    {
        if (session.CampaignStatus == CampaignStatus.Degraded)
            return;

        session.CampaignStatus = CampaignStatus.Degraded;

        Debug.Log("Campaign has entered a degraded state.");
    }

    public void EvaluateCampaignStatus()
    {
        bool hasFailure =
            session.HasRegulatoryFailure ||
            session.HasCooperativeDebtFailure ||
            session.HasFleetAttritionFailure;

        if (!hasFailure)
            return;

        EnterFailureState();
    }

    private void EnterFailureState()
    {
        if (session.CampaignStatus != CampaignStatus.Operational)
        {
            return;
        }

        session.CampaignStatus = CampaignStatus.Failed;

        session.FailureWeek = session.CurrentWeek;

        EvaluateFailureOutcome();

        Debug.Log(
            $"CAMPAIGN FAILED in Week " +
            $"{session.FailureWeek}. " +
            $"Outcome: {session.CampaignOutcome}"
        );
    }

    public bool CanContinueCampaign()
    {
        if (session.Capital <= 0)
        {
            Debug.Log("Campaign cannot continue: no capital.");

            return false;
        }

        if (GetViableFleetCount() <= 0)
        {
            Debug.Log("Campaign cannot continue: no viable fleet units can return to service.");

            return false;
        }

        if (!CanFormMinimumPlan())
        {
            Debug.Log("Campaign cannot continue: insufficient capital " + "for minimum fleet maintenance.");

            return false;
        }

        return true;
    }

    private int GetViableFleetCount()
    {
        int count = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            if (jeepney.CanReturnToService)
                count++;
        }

        return count;
    }

    private bool CanFormMinimumPlan()
    {
        int requiredMaintenance = 0;
        int viableUnits = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null || !jeepney.CanReturnToService)
                continue;

            viableUnits++;

            requiredMaintenance += 500;
        }

        if (viableUnits <= 0)
            return false;

        return session.Capital >= requiredMaintenance;
    }

    public string GetModernizationReadinessLabel()
    {
        if (session.ModernizationReadiness >= 75)
            return "HIGH";

        if (session.ModernizationReadiness >= 50)
            return "DEVELOPING";

        if (session.ModernizationReadiness >= 25)
            return "EARLY";

        return "NOT STARTED";
    }
}