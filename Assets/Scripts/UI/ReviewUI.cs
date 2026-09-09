using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ReviewUI : MonoBehaviour
{
    [Header("Header")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    [Header("Fleet")]
    [SerializeField] private Transform fleetSummaryContainer;
    [SerializeField] private JeepneyReviewRowUI jeepneyReviewRowPrefab;

    [Header("Financial Summary")]
    [SerializeField] private TMP_Text maintenanceCostText;
    [SerializeField] private TMP_Text reserveText;
    [SerializeField] private TMP_Text remainingCapitalText;

    private PlanningState planningState;
    private GameSessionData session;

    private readonly List<JeepneyReviewRowUI> reviewRows = new();

    public void Initialize(
        PlanningState state,
        GameSessionData gameSession)
    {
        planningState = state;
        session = gameSession;

        BuildFleetSummary();
        Refresh();
    }

    public void Refresh()
    {
        if (planningState == null)
            return;

        WeeklyPlan plan = planningState.GetPlan();

        if (plan == null)
            return;

        titleText.text =
            $"WEEK {plan.WeekNumber} PLAN REVIEW";

        maintenanceCostText.text =
            $"₱{plan.GetTotalMaintenanceCost():N0}";

        reserveText.text =
            $"₱{plan.EmergencyReserve:N0}";

        remainingCapitalText.text =
            $"₱{plan.GetRemainingCapital():N0}";

        RefreshFleetSummary();
    }

    private void BuildFleetSummary()
    {
        ClearFleetSummary();

        WeeklyPlan plan = planningState.GetPlan();

        foreach (Jeepney jeepney in session.Fleet)
        {
            JeepneyPlan jeepneyPlan =
                plan.GetPlanForJeepney(jeepney.Id);

            if (jeepneyPlan == null)
                continue;

            JeepneyReviewRowUI row =
                Instantiate(
                    jeepneyReviewRowPrefab,
                    fleetSummaryContainer
                );

            row.Initialize(
                jeepney,
                jeepneyPlan
            );

            reviewRows.Add(row);
        }
    }

    private void RefreshFleetSummary()
    {
        WeeklyPlan plan = planningState.GetPlan();

        for (int i = 0; i < reviewRows.Count; i++)
        {
            if (i >= session.Fleet.Count)
                continue;

            Jeepney jeepney = session.Fleet[i];

            JeepneyPlan jeepneyPlan =
                plan.GetPlanForJeepney(jeepney.Id);

            if (jeepneyPlan == null)
                continue;

            reviewRows[i].Initialize(
                jeepney,
                jeepneyPlan
            );
        }
    }

    private void ClearFleetSummary()
    {
        foreach (Transform child in fleetSummaryContainer)
        {
            Destroy(child.gameObject);
        }

        reviewRows.Clear();
    }

    public void Cleanup()
    {
        ClearFleetSummary();

        planningState = null;
        session = null;
    }
}