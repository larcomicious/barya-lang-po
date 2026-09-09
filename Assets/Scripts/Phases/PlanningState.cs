using UnityEngine;
using System.Collections.Generic;

public class PlanningState: IGameState
{
    private GameManager1 gameManager;
    private GameSessionData session;
    private WeeklyPlan plan;
    private PlanningUI planningUI;


    public void EnterState(GameManager1 manager)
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

        planningUI.Show();
        planningUI.Initialize(this, session, plan);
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
        plan = new WeeklyPlan(
            session.CurrentWeek,
            session.Capital
        );

        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyPlan jeepneyPlan = new JeepneyPlan(
                jeepney.Id,
                jeepney.AssignedDriver.Agreement,
                jeepney.MaintenanceTier
            );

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

    public void SetMaintenance(
        string jeepneyId,
        MaintenanceTier maintenanceTier)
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
        List<string> errors =
            plan.GetValidationErrors();

        if (errors.Count > 0)
        {
            Debug.LogWarning(
                "Cannot commit planning:\n" +
                string.Join("\n", errors)
            );

            return;
        }

        ApplyPlanToFleet();
        ApplyPlanCosts();

        session.SetCurrentPlan(plan);

        Debug.Log(
            $"Committed Week {plan.WeekNumber} plan."
        );

        Debug.Log(
            $"Maintenance Cost: ₱{plan.GetTotalMaintenanceCost():N0}"
        );

        Debug.Log(
            $"Emergency Reserve: ₱{plan.EmergencyReserve:N0}"
        );

        Debug.Log(
            $"Remaining Capital: ₱{plan.GetRemainingCapital():N0}"
        );

        gameManager.SwitchState(
            gameManager.SimulationState
        );
    }
    private void ApplyPlanToFleet()
    {
        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyPlan jeepneyPlan =
                plan.GetPlanForJeepney(jeepney.Id);

            if (jeepneyPlan == null)
                continue;

            jeepney.SetMaintenanceTier(
                jeepneyPlan.MaintenanceTier
            );

            jeepney.AssignedDriver.Agreement =
                jeepneyPlan.Agreement;
        }
    }

    private void ApplyPlanCosts()
    {
        session.Capital -=
            plan.GetTotalMaintenanceCost();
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
