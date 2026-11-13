using UnityEngine;
using System.Collections.Generic;

public class PlanningState: IGameState
{
    private GameManager gameManager;
    private GameSessionData session;
    private WeeklyPlan plan;
    private PlanningUI planningUI;

    public void EnterState(GameManager manager)
    {
        Debug.Log("Entered Planning State");

        gameManager = manager;
        session = gameManager.GetGameSession();
        planningUI = gameManager.GetPlanningUI();

        if (session == null)
        {
            Debug.LogError("PlanningState: GameSessionData is missing.");
            return;
        }

        if (planningUI == null)
        {
            Debug.LogError("PlanningState: PlanningUI reference is missing.");
            return;
        }

        CreateWeeklyPlan();

        Debug.Log(gameManager.CampaignManager.GetMilestoneAnnouncement());

        planningUI.Show();
        planningUI.Initialize(this, session, plan);

        ShowCampaignMilestone();
    }
    public void UpdateState()
    {
    }

    public void ExitState()
    {
        Debug.Log("Exited Planning State");

        if (planningUI != null)
        {
            planningUI.Hide();
            planningUI.Cleanup();
        }

        planningUI = null;
        session = null;
        gameManager = null;
        plan = null;
    }

    private void CreateWeeklyPlan()
    {
        plan = new WeeklyPlan(session.CurrentWeek, session.Capital);

        foreach (Jeepney jeepney in session.Fleet)
        {
            DriverAgreement agreement = jeepney.AssignedDriver != null ? jeepney.AssignedDriver.Agreement : DriverAgreement.Balanced;

            bool maintenanceApplicable = !jeepney.IsPermanentlyLost;

            JeepneyPlan jeepneyPlan = new JeepneyPlan(jeepney.Id, agreement, jeepney.MaintenanceTier, maintenanceApplicable);

            plan.JeepneyPlans.Add(jeepneyPlan);
        }
    }

    public WeeklyPlan GetPlan()
    {
        return plan;
    }

    public void SetAgreement(string jeepneyId, DriverAgreement agreement)
    {
        JeepneyPlan jeepneyPlan = plan.GetPlanForJeepney(jeepneyId);

        if (jeepneyPlan == null)
        {
            Debug.LogError($"No plan found for jeepney {jeepneyId}.");
            return;
        }

        jeepneyPlan.Agreement = agreement;

        RefreshUI();
    }

    public void SetMaintenance(string jeepneyId, MaintenanceTier maintenanceTier)
    {
        JeepneyPlan jeepneyPlan = plan.GetPlanForJeepney(jeepneyId);

        if (jeepneyPlan == null)
        {
            Debug.LogError($"No plan found for jeepney {jeepneyId}.");
            return;
        }

        jeepneyPlan.MaintenanceTier = maintenanceTier;

        RefreshUI();
    }

    private void RefreshUI()
    {
        if (planningUI != null)
            planningUI.Refresh();
    }

    public void CommitPlan()
    {
        List<string> errors = plan.GetValidationErrors();

        if (errors.Count > 0)
        {
            Debug.LogWarning("Cannot commit planning:\n" + string.Join("\n", errors));

            return;
        }

        ApplyPlanToFleet();
        ApplyPlanCosts();

        session.SetCurrentPlan(plan);

        Debug.Log($"Committed Week {plan.WeekNumber} plan.");

        Debug.Log($"Maintenance Cost: ₱{plan.GetTotalMaintenanceCost():N0}");

        Debug.Log($"Remaining Capital: ₱{plan.GetRemainingCapital():N0}");

        gameManager.SwitchState(gameManager.SimulationState);
    }
    private void ApplyPlanToFleet()
    {
        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyPlan jeepneyPlan = plan.GetPlanForJeepney(jeepney.Id);

            if (jeepneyPlan == null)
                continue;

            // Never apply a new maintenance plan to a lost vehicle.
            if (jeepney.IsPermanentlyLost || !jeepneyPlan.IsMaintenanceApplicable)
                continue;

            jeepney.SetMaintenanceTier(jeepneyPlan.MaintenanceTier);

            if (jeepney.AssignedDriver != null)
                jeepney.AssignedDriver.Agreement = jeepneyPlan.Agreement;
        }
    }

    private void ApplyPlanCosts()
    {
        session.Capital -= plan.GetTotalMaintenanceCost();
    }

    private void ShowCampaignMilestone()
    {
        switch (session.CurrentWeek)
        {
            case 3:
                ShowWeek3ConsolidationDecision();
                break;
            case 1:
            case 2:
            case 4:
            case 5:
            case 6:
                ShowMilestoneBriefing();
                break;
        }
    }

    private void ShowMilestoneBriefing()
    {
        CampaignManager campaign = gameManager.CampaignManager;

        string title = $"WEEK {session.CurrentWeek} — " + campaign.GetMilestoneTitle();
        string description = campaign.GetMilestoneDescription(); 

        planningUI.ShowInformation(title, description, "UNDERSTOOD", planningUI.HideCampaignDecision);
    }

    private void ShowWeek3ConsolidationDecision()
    {
        if (session.ConsolidationDecisionMade)
            return;

        planningUI.ShowDecision(
            "CONSOLIDATION DECISION",
            "A cooperative pathway is now available.\n\n" +
            "Joining improves your readiness for modernization, reduces regulatory pressure, " +
            "and gives your operation access to the cooperative pathway.\n\n" +
            "However, consolidation creates a ₱20,000 cooperative share commitment.\n\n" +
            "For this operation, ₱5,000 will be deducted from your capital at the end of " +
            "each week from Week 3 through Week 6, plus ₱250 in weekly cooperative dues.\n\n" +
            "You must maintain enough capital to meet these obligations.\n\n" +
            "Remaining independent preserves short-term financial flexibility, " +
            "but increases regulatory exposure.",

            "BEGIN CONSOLIDATION",
            OnJoinCooperative,

            "REMAIN INDEPENDENT",
            OnRemainIndependent
        );
    }

    private void OnJoinCooperative()
    {
        gameManager.CooperativeManager.JoinCooperative();

        planningUI.ShowInformation(
            "CONSOLIDATION BEGUN",
            "Your operation has entered the cooperative pathway.\n\n" +
            "Share commitment: ₱20,000\n" +
            "Weekly share contribution: ₱5,000\n" +
            "Weekly cooperative dues: ₱250\n\n" +
            "The ₱5,000 share contribution will be deducted " +
            "at the end of Weeks 3, 4, 5, and 6.\n\n" +
            "Failure to meet the cooperative financial obligation " +
            "will result in the Buried in Debt outcome.",
            "UNDERSTOOD",
            planningUI.HideCampaignDecision
        );
    }
    private void OnRemainIndependent()
    {
        gameManager.CooperativeManager.RemainIndependent();
        gameManager.CampaignManager.RefreshRegulatoryFailureFlag();

        planningUI.Refresh();

        planningUI.ShowInformation(
            "CONTINUING INDEPENDENTLY",
            "You have chosen to continue operating independently " +
            "for the remainder of this campaign.\n\n" +

            "This avoids the cooperative share commitment and recurring " +
            "dues while preserving your current operating autonomy. " +
            "However, regulatory pressure will continue to rise more " +
            "quickly than it would under cooperative membership.\n\n" +

            "This campaign will not offer another consolidation decision.",

            "CONTINUE",
            planningUI.HideCampaignDecision
        );
    }

    private void ShowWeek2PressureNotice()
    {
        planningUI.ShowInformation(
            "WEEK 2 — PRESSURE",
            "The modernization transition is beginning " +
            "to affect your operation.\n\n" +
            "Your traditional units can continue operating " +
            "for now, but the decisions you make about " +
            "the transition will increasingly affect " +
            "your future options.",
            "UNDERSTOOD",
            planningUI.HideCampaignDecision
        );
    }

    // private void ShowWeek4FinancingDecision()
    // {
    //     if (session.ConsolidationStatus !=
    //         ConsolidationStatus.CooperativeMember)
    //     {
    //         return;
    //     }

    //     if (!gameManager.CooperativeManager.CanAcceptFinancing())
    //         return;

    //     planningUI.ShowDecision(
    //         "COOPERATIVE SHARE FINANCING",

    //         "Your cooperative share requires a " +
    //         "₱20,000 financial commitment.\n\n" +

    //         "The cooperative provides a financing " +
    //         "pathway that allows you to manage this " +
    //         "commitment while continuing to operate " +
    //         "your traditional fleet.\n\n" +

    //         "Accepting the arrangement increases " +
    //         "modernization readiness, but creates an " +
    //         "outstanding financial obligation with " +
    //         "weekly repayments of ₱1,000.\n\n" +

    //         "Declining keeps your finances flexible " +
    //         "for now, but does not advance your " +
    //         "financing-based modernization progress.",

    //         "ACCEPT SHARE FINANCING",
    //         OnAcceptFinancing,

    //         "DECLINE FOR NOW",
    //         OnDeclineFinancing
    //     );
    // }

    // private void OnAcceptFinancing()
    // {
    //     gameManager.CooperativeManager.AcceptFinancing();

    //     planningUI.Refresh();

    //     planningUI.ShowInformation(
    //         "SHARE FINANCING ACCEPTED",

    //         "You have accepted the cooperative " +
    //         "financing pathway for the ₱20,000 " +
    //         "share commitment.\n\n" +

    //         "Modernization readiness increased.\n\n" +

    //         "Your operation now has an outstanding " +
    //         "financial obligation with weekly repayments " +
    //         "of ₱1,000.",

    //         "CONTINUE",
    //         planningUI.HideCampaignDecision
    //     );
    // }

    // private void OnDeclineFinancing()
    // {
    //     gameManager.CooperativeManager.DeclineFinancing();

    //     planningUI.Refresh();

    //     planningUI.ShowInformation(
    //         "FINANCING DECLINED",

    //         "You have chosen not to use the cooperative " +
    //         "financing pathway for now.\n\n" +

    //         "Your cooperative membership remains active " +
    //         "and your ₱20,000 share commitment remains.",

    //         "CONTINUE",
    //         planningUI.HideCampaignDecision
    //     );
    // }

    private List<PlanningHint> GetCurrentHints() // hardcoded for now
    {
        return new List<PlanningHint>
        {
            new PlanningHint(
                "CHECKPOINT ALERT",
                "Balita ko may i-ACT checkpoint sa Cubao bukas. Ingat sa mga mausok na yunit.",
                "— Mang Lito"
            ),

            new PlanningHint(
                "PASSENGER DEMAND",
                "Mukhang malakas ang pasada sa EDSA ngayong linggo.",
                "— Jun-Jun"
            )
        };
    }

}
