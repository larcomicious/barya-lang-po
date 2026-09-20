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

        ShowCampaignDecision();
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
            JeepneyPlan jeepneyPlan = new JeepneyPlan(jeepney.Id, jeepney.AssignedDriver.Agreement, jeepney.MaintenanceTier);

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

    public void SetEmergencyReserve(int amount)
    {
        if (amount < 0)
            amount = 0;

        plan.EmergencyReserve = amount;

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

        Debug.Log($"Emergency Reserve: ₱{plan.EmergencyReserve:N0}");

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

            jeepney.SetMaintenanceTier(jeepneyPlan.MaintenanceTier);

            jeepney.AssignedDriver.Agreement = jeepneyPlan.Agreement;
        }
    }

    private void ApplyPlanCosts()
    {
        session.Capital -= plan.GetTotalMaintenanceCost();
    }

    private void ShowCampaignDecision()
    {
        switch (session.CurrentWeek)
        {
            case 2:
                ShowWeek2PressureNotice();
                break;

            case 3:
                ShowWeek3ConsolidationDecision();
                break;

            case 4:
                ShowWeek4FinancingDecision();
                break;
        }
    }

    private void ShowWeek3ConsolidationDecision()
    {
        if (session.ConsolidationDecisionMade)
            return;

        planningUI.ShowDecision(
            "CONSOLIDATION DECISION",

            "A cooperative pathway is now available.\n\n" +

            "Joining can improve your readiness for " +
            "modernization, reduce regulatory exposure, " +
            "and give your operation access to collective " +
            "financing pathways.\n\n" +

            "However, membership introduces recurring " +
            "dues and collective financial obligations.\n\n" +

            "Remaining independent preserves short-term " +
            "autonomy, but increases regulatory exposure.",

            "BEGIN CONSOLIDATION",
            OnJoinCooperative,

            "REMAIN INDEPENDENT",
            OnRemainIndependent
        );
    }

    private void OnJoinCooperative()
    {
        gameManager.CooperativeManager.JoinCooperative();

        planningUI.Refresh();

        planningUI.ShowInformation(
            "CONSOLIDATION BEGUN",
            "You have chosen to begin the cooperative " +
            "consolidation pathway.\n\n" +

            "Modernization readiness has increased, " +
            "and regulatory pressure has been reduced.\n\n" +

            "The operation will now take on cooperative " +
            "dues and collective obligations.",

            "CONTINUE",
            planningUI.HideCampaignDecision
        );
    }

    private void OnRemainIndependent()
    {
        gameManager.CooperativeManager.RemainIndependent();

        planningUI.Refresh();

        planningUI.ShowInformation(
            "CONTINUING INDEPENDENTLY",
            "You have chosen to remain independent " +
            "for now.\n\n" +

            "This preserves your current operating autonomy, " +
            "but increases your exposure to regulatory pressure " +
            "as the campaign progresses.",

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

    private void ShowWeek4FinancingDecision()
    {
        if (session.ConsolidationStatus !=
            ConsolidationStatus.CooperativeMember)
        {
            return;
        }

        if (!gameManager.CooperativeManager.CanAcceptFinancing())
            return;

        planningUI.ShowDecision(
            "COOPERATIVE FINANCING PATH",

            "Your cooperative provides access to a " +
            "collective financing pathway tied to " +
            "modernization preparation.\n\n" +

            "Accepting increases modernization readiness, " +
            "but creates a recurring financial obligation.\n\n" +

            "Declining keeps your current finances flexible " +
            "but slows your preparation for modernization.",

            "ACCEPT FINANCING",
            OnAcceptFinancing,

            "DECLINE FOR NOW",
            OnDeclineFinancing
        );
    }

    private void OnAcceptFinancing()
    {
        gameManager.CooperativeManager.AcceptFinancing();

        planningUI.Refresh();

        planningUI.ShowInformation(
            "FINANCING ACCEPTED",
            "The cooperative financing commitment has " +
            "been accepted.\n\n" +

            "Modernization readiness increased, but the " +
            "operation now has a recurring financing obligation.",

            "CONTINUE",
            planningUI.HideCampaignDecision
        );
    }

    private void OnDeclineFinancing()
    {
        gameManager.CooperativeManager.DeclineFinancing();

        planningUI.Refresh();

        planningUI.ShowInformation(
            "FINANCING DECLINED",
            "You have chosen to keep your finances flexible " +
            "for now.\n\n" +

            "Your cooperative membership remains active.",

            "CONTINUE",
            planningUI.HideCampaignDecision
        );
    }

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
