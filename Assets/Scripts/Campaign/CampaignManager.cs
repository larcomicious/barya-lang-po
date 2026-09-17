using UnityEngine;

public class CampaignManager
{
    private readonly GameSessionData session;

    public const int MaximumWeeks = 6;

    public CampaignManager(GameSessionData gameSession)
    {
        session = gameSession;
    }

    public bool IsCampaignComplete()
    {
        return session.CurrentWeek >= MaximumWeeks;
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

    public void AdvanceWeek()
    {
        if (session.CurrentWeek >= MaximumWeeks)
        {
            return;
        }

        session.CurrentWeek++;

        Debug.Log(
            $"Campaign advanced to Week {session.CurrentWeek}."
        );
    }

    public void CheckFailureConditions()
    {
        CheckFleetAttrition();
        CheckMechanicalAttrition();
    }

    private void CheckFleetAttrition()
    {
        int lostUnits = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (IsPermanentlyLost(jeepney))
            {
                lostUnits++;
            }
        }

        if (lostUnits >= 2)
        {
            session.HasFleetAttritionFailure = true;
        }
    }

    public bool IsPermanentlyLost(Jeepney jeepney)
    {
        return false; // always return false for now
    }

    private void CheckMechanicalAttrition()
    {
        int mechanicalLosses = 0;

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (IsMechanicallyLost(jeepney))
            {
                mechanicalLosses++;
            }
        }

        if (mechanicalLosses >= 2)
        {
            session.HasMechanicalAttritionFailure = true;
        }
    }

    private bool IsMechanicallyLost(Jeepney jeepney)
    {
        return false; // always return false for now
    }

    public bool HasStructuralFailure()
    {
        return session.HasRegulatoryFailure || session.HasCooperativeDebtFailure || session.HasFleetAttritionFailure;
    }

    public CampaignOutcome EvaluateFinalOutcome()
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

        session.CampaignOutcome = CampaignOutcome.StillStanding;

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

    public void ApplyWeeklyPressure()
    {
        switch (session.CurrentWeek)
        {
            case 1:
                break;

            case 2:
                session.RegulatoryPressure += 5;
                break;

            case 3:
                session.RegulatoryPressure += 10;
                break;

            case 4:
                session.RegulatoryPressure += 15;
                break;

            case 5:
                session.RegulatoryPressure += 20;
                break;

            case 6:
                session.RegulatoryPressure += 25;
                break;
        }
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
                "The cooperative financing arrangement has reached " +
                "a severe failure state.";
        }

        return "";
    }
}