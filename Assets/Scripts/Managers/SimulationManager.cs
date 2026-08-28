using System.Collections.Generic;
using UnityEngine;

public class SimulationManager : MonoBehaviour
{

    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [SerializeField] private EventManager eventManager;
    [SerializeField] private SimulationPanelController simulationPanel;

    [SerializeField] private float dayDuration;
    [SerializeField] private float numberOfDaysInWeek;
    
    private float simulationDuration;
    private float remainingTime;
    private bool isRunning = false; 
    private bool isPaused = false; 

    private bool hasTriggeredMidWeekEvent;
    
    public int boundary = 500; // will get changed somewhere in the future
    public float earningInterval = 5f; // here for now, but ideally jeeps have their own rate as well
    private int currentTotalEarnings;
    private float expectedTotalEarnings; // can also possibly change in the future

    private GameEvent currentEvent;

    private WeeklyReport weeklyReport;

    public void Initialize()
    {
        simulationDuration = dayDuration * numberOfDaysInWeek;
        remainingTime = simulationDuration;

        currentTotalEarnings = 0;
        expectedTotalEarnings = boundary * numberOfDaysInWeek * gameManager.Fleet.Count; // expected earnings for the week
        hasTriggeredMidWeekEvent = false;

        simulationPanel.Initialize(gameManager);
        simulationPanel.SetCurrentTotalEarnings(currentTotalEarnings, expectedTotalEarnings);
    }

    public void StartSimulation(int startingCapital, int maintenanceCost)
    {
        weeklyReport = new WeeklyReport
        {
            StartingCapital = startingCapital,
            WeekNumber = gameManager.CurrentWeek,
            MaintenanceExpenses = maintenanceCost
        };
        isRunning = true;
        // simulationPanel.RefreshFleet();
        // simulationPanel.RefreshCapital(gameManager.Capital);
        simulationPanel.UpdateHeader(gameManager);

        Debug.Log("IN SIMULATION PHASE");
    }

    private void Update()
    {
        if (!isRunning)
            return;

        if (isPaused)
            return;

        remainingTime -= Time.deltaTime;
        
        if (remainingTime <= 0f)
        {
            GenerateWeeklyReport();
            EndSimulation();
            return;
        }

        if (remainingTime % earningInterval < Time.deltaTime)
        {
            EarningOpportunity();
            simulationPanel.RefreshRowEarnings();
            Debug.Log("Earning Opportunity Triggered");

            // update total expected earnings display
        }

        // payout whenever a day ends
        if (remainingTime % dayDuration < Time.deltaTime)
        {
            Debug.Log("Day Ended, Paying Out Earnings");
            EndOfDayPayOutEarnings();
            simulationPanel.RefreshRowEarnings();

            Debug.Log("Degrade Jeeps");
            DegradeJeeps();

        }

        // do event
        if (!hasTriggeredMidWeekEvent && remainingTime <= simulationDuration/2.0f)
        {
            hasTriggeredMidWeekEvent = true;

            // choose a target jeepney first
            currentEvent = eventManager.GetNextEvent(gameManager.Fleet[0]); // for now, jeepney1 harcoded

            PauseSimulation();

            simulationPanel.ShowEvent(currentEvent, this);
        }

        simulationPanel.RefreshFleet();
        simulationPanel.SetRemainingTime(remainingTime);
    }

    private void EndOfDayPayOutEarnings()
    {
        int totalBoundaryIncomeToday  = 0;
        foreach (Jeepney jeep in gameManager.Fleet)
        {
            int earningsToday = jeep.PayOutEarnings();
            if (earningsToday >= boundary)
            {
                totalBoundaryIncomeToday  += boundary;
            } 
            else
            {
                totalBoundaryIncomeToday  += earningsToday; // to be determined what if boundary not met
            }
        }

        gameManager.ChangeCapital(totalBoundaryIncomeToday);

        currentTotalEarnings += totalBoundaryIncomeToday ;

        weeklyReport.BoundaryIncome = currentTotalEarnings;

        simulationPanel.SetCurrentTotalEarnings(currentTotalEarnings, expectedTotalEarnings);
    }

    private void EarningOpportunity()
    {
        foreach (Jeepney jeepney in gameManager.Fleet)
        {
            jeepney.GenerateIncome();
            // Debug.Log($"{jeepney.AssignedDriver.Agreement}, min: {jeepney.EarningsVarianceMin}, max: {jeepney.EarningsVarianceMax}, degradeChance: {jeepney.DegradeChance}");
        }
    }

    private void DegradeJeeps()
    {
        foreach (Jeepney jeepney in gameManager.Fleet)
        {
            jeepney.DegradeJeep();
            // Debug.Log($"{jeepney.Name}'s condition is: {jeepney.Condition}");
        }
    }

    private void EndSimulation()
    {
        isRunning = false;
        remainingTime = simulationDuration;
        gameManager.OnSimulationEnded(weeklyReport);
    }

    public void PauseSimulation()
    {
        isPaused = true;
    }

    public void ResumeSimulation()
    {
        isPaused = false;
    }

    public void OnEventChoiceSelected(int index)
    {   
        // get consequences and summary
        (List<EventConsequence> chosenConsequences, string summary) = eventManager.ChooseOption(index);
        weeklyReport.Summary.Add(summary);

        // apply consequences
        foreach (EventConsequence consequence in chosenConsequences)
        {
            if (consequence.CapitalChange != default)
            {
                gameManager.ChangeCapital(consequence.CapitalChange);
                Debug.Log($"Applied change in capital: {consequence.CapitalChange}");

                weeklyReport.EventExpenses += Mathf.Abs(consequence.CapitalChange);
            }
            if (consequence.ConditionChange != -1)
            {
                currentEvent.TargetJeepney.ChangeConditionBy(consequence.ConditionChange);
                Debug.Log($"Applied change in condition: {consequence.ConditionChange} for {currentEvent.TargetJeepney.Name}");
            }

            if (consequence.TrustChange != default)
            {
                currentEvent.TargetJeepney.AssignedDriver.ChangeTrust(consequence.TrustChange);
                Debug.Log($"Applied change in trust: {consequence.TrustChange} for {currentEvent.TargetJeepney.AssignedDriver.Name}");
            }
        }

        simulationPanel.HideEvent();

        simulationPanel.RefreshFleet();
        simulationPanel.RefreshCapital(gameManager.Capital);

        ResumeSimulation();
    }

    private void GenerateWeeklyReport()
    {
        // // weeklyReport.BoundaryIncome = currentTotalEarnings;
        // // event expenses added as soon as events are confirmed
        // weeklyReport.NetIncome = weeklyReport.BoundaryIncome - weeklyReport.MaintenanceExpenses - weeklyReport.EventExpenses;
        // Debug.Log($"net income {weeklyReport.NetIncome}");
        // // weeklyReport.EndingCapital = gameManager.Capital + weeklyReport.NetIncome;
        // weeklyReport.EndingCapital = gameManager.Capital;

        // weeklyReport.FleetSnapshot.Clear();
        // foreach (Jeepney jeep in gameManager.Fleet)
        // {
        //     weeklyReport.FleetSnapshot.Add(jeep);
        // }

        // Debug.Log($"Boundary income: ₱{weeklyReport.BoundaryIncome}");
        // Debug.Log($"Maintenance: ₱{weeklyReport.MaintenanceExpenses}");
        // Debug.Log($"Event expenses: ₱{weeklyReport.EventExpenses}");
        // Debug.Log($"Net income: ₱{weeklyReport.NetIncome}");
        // Debug.Log($"Ending capital: ₱{weeklyReport.EndingCapital}");
        // // weekly summaries added before consequences get reflected
    }
}
