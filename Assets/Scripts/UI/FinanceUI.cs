using System.Collections.Generic;
using UnityEngine;

public class FinanceUI : MonoBehaviour
{
    [Header("Maintenance")]
    [SerializeField] private Transform maintenanceContainer;
    [SerializeField] private MaintenanceRowUI maintenanceRowPrefab;

    [Header("Emergency Reserve")]
    [SerializeField] private EmergencyReserveUI emergencyReserveUI;

    private PlanningState planningState;
    private GameSessionData session;

    private readonly List<MaintenanceRowUI> maintenanceRows = new();

    public void Initialize(
        PlanningState state,
        GameSessionData gameSession)
    {
        planningState = state;
        session = gameSession;

        emergencyReserveUI.Initialize(
            planningState
        );

        BuildMaintenanceRows();
    }

    public void Refresh()
    {
        if (planningState == null)
            return;

        WeeklyPlan plan = planningState.GetPlan();

        foreach (MaintenanceRowUI row in maintenanceRows)
        {
            JeepneyPlan jeepneyPlan =
                plan.GetPlanForJeepney(row.GetJeepneyId());

            if (jeepneyPlan == null)
                continue;

            row.Refresh(
                jeepneyPlan.MaintenanceTier
            );
        }

        emergencyReserveUI.Refresh();
    }

    private void BuildMaintenanceRows()
    {
        ClearRows();

        WeeklyPlan plan = planningState.GetPlan();

        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyPlan jeepneyPlan =
                plan.GetPlanForJeepney(jeepney.Id);

            if (jeepneyPlan == null)
                continue;

            MaintenanceRowUI row =
                Instantiate(
                    maintenanceRowPrefab,
                    maintenanceContainer
                );

            row.Initialize(
                jeepney,
                jeepneyPlan.MaintenanceTier,
                planningState.SetMaintenance
            );

            maintenanceRows.Add(row);
        }
    }

    private void ClearRows()
    {
        foreach (Transform child in maintenanceContainer)
        {
            Destroy(child.gameObject);
        }

        maintenanceRows.Clear();
    }

    public void Cleanup()
    {
        emergencyReserveUI.Cleanup();
        ClearRows();

        planningState = null;
        session = null;
    }
}