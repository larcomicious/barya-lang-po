using UnityEngine;

public class SimulationState : IGameState
{
    private GameManager gameManager;
    private GameSessionData session;

    private SimulationUI simulationUI;
    private WeeklyPlan plan;

    private EventManager eventManager;
    private GameEvent pendingEvent;

    private float dayDuration;
    private int numberOfDays;

    private float dayTimer;
    private int currentDay;

    private bool isRunning;
    private bool isPaused;

    private int weeklyIncome;
    private int weeklyEventExpenses;

    private int emergencyReserveRemaining;
    public int EmergencyReserveRemaining => emergencyReserveRemaining;
    public int CurrentDay => currentDay;
    public int NumberOfDays => numberOfDays;
    public float DayTimer => dayTimer;

    public int WeeklyIncome => weeklyIncome;

    public GameEvent PendingEvent => pendingEvent;

    private WeeklyReport weeklyReport;
    private CooperativeWeekResult cooperativeWeekResult;
    public void EnterState(GameManager manager)
    {
        gameManager = manager;
        session = gameManager.GetGameSession();

        plan = session.CurrentPlan;

        eventManager = new EventManager();

        simulationUI = gameManager.GetSimulationUI();

        SetupSimulation();

        Debug.Log($"Campaign Week {session.CurrentWeek}");

        Debug.Log($"Milestone: " + $"{gameManager.CampaignManager.GetMilestoneTitle()}");

        simulationUI.Show();
        simulationUI.Initialize(this,session);
        simulationUI.AddTerminalMessage($"WEEK {session.CurrentWeek} — DISPATCH STARTED");
        simulationUI.AddTerminalMessage($"Fleet: {session.Fleet.Count} jeepneys");

        StartSimulation();
        
    }

    public void ExitState()
    {
        gameManager = null;
        session = null;
        plan = null;

        pendingEvent = null;

        if (simulationUI != null)
        {
            simulationUI.Hide();
            simulationUI.Cleanup();
        }
    
        simulationUI = null;
        isRunning = false;
        isPaused = false;
    }

    public void UpdateState()
    {
        if (!isRunning || isPaused)
            return;

        dayTimer -= Time.deltaTime;

        if (dayTimer < 0f)
            dayTimer = 0f;

        simulationUI.RefreshTimer(dayTimer, dayDuration);

        simulationUI.RefreshDispatchProgress(1f - (dayTimer / dayDuration));

        if (dayTimer <= 0f)
        {
            CompleteCurrentDay();
        }
    }

    private void SetupSimulation()
    {
        dayDuration = session.DayDuration;
        numberOfDays = session.NumberOfDays;

        currentDay = 1;
        dayTimer = dayDuration;

        weeklyIncome = 0;
        weeklyEventExpenses = 0;

        emergencyReserveRemaining = plan != null ? plan.EmergencyReserve : 0;
        Debug.Log($"Emergency Reserve: ₱{emergencyReserveRemaining:N0}");
    }

    private void StartSimulation()
    {
        isRunning = true;
        isPaused = false;
    }

    public void PauseSimulation()
    {
        isPaused = true;
    }

    public void ResumeSimulation()
    {
        isPaused = false;
    }

    private void CompleteCurrentDay()
    {
        if (!isRunning || pendingEvent != null)
            return;

        SimulateDay();

        if (pendingEvent != null)
            return;

        FinishDay();
    }

    private void SimulateDay()
    {
        simulationUI.AddTerminalMessage($"DAY {currentDay}: Fleet operating...");

        foreach (Jeepney jeepney in session.Fleet)
        {

            if (jeepney.IsPermanentlyLost)
                continue;

            if (jeepney.AssignedDriver.HasResigned)
                continue;

            int income = jeepney.SimulateDailyOperation();

            session.Capital += income;
            weeklyIncome += income;

            simulationUI.AddTerminalMessage($"{jeepney.AssignedDriver.Name}: " + $"{jeepney.Name} earned ₱{income:N0}");
        }

        simulationUI.Refresh();

        CheckForReactiveEvent();
    }

    private void CheckForReactiveEvent()
    {
        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney.IsPermanentlyLost)
                continue;

            // 1. Deterministic driver attrition
            if (eventManager.TryGetDriverAttritionEvent(jeepney,currentDay,out GameEvent driverEvent))
            {
                TriggerEvent(driverEvent);
                return;
            }

            // 2. Existing fatigue/mechanical events
            if (eventManager.TryGetReactiveEvent(jeepney,currentDay,out GameEvent reactiveEvent))
            {
                TriggerEvent(reactiveEvent);
                return;
            }
        }
    }

    private void TriggerEvent(GameEvent triggeredEvent)
    {
        pendingEvent = triggeredEvent;

        isPaused = true;

        simulationUI.AddTerminalMessage($"ALERT: {triggeredEvent.Title}");

        simulationUI.ShowEventNotification(triggeredEvent);
    }

    public void OpenPendingEvent()
    {
        if (pendingEvent == null)
            return;

        simulationUI.OpenEventPanel(pendingEvent);
    }

    public void ResolvePendingEvent(int choiceIndex)
    {
        if (pendingEvent == null)
            return;

        if (choiceIndex < 0 ||
            choiceIndex >= pendingEvent.Choices.Count)
        {
            return;
        }

        EventChoice choice = pendingEvent.Choices[choiceIndex];

        ApplyChoice(pendingEvent, choice);

        simulationUI.AddTerminalMessage($"EVENT RESOLVED: {choice.Summary}");

        pendingEvent = null;

        simulationUI.CloseEventPanel();

        FinishDay();
    }

    private void ApplyChoice(GameEvent gameEvent, EventChoice choice)
    {
        foreach (EventConsequence consequence in choice.Consequences)
        {
            if (consequence == null)
                continue;

            ApplyConsequence(gameEvent, consequence);
        }

        simulationUI.Refresh();
    }

    private void ApplyConsequence(GameEvent gameEvent, EventConsequence consequence)
    {
        if (consequence.CapitalChange < 0)
        {
            int cost = -consequence.CapitalChange;

            if (gameEvent.IsEmergency)
            {
                int reserveUsed = Mathf.Min(emergencyReserveRemaining, cost);

                emergencyReserveRemaining -= reserveUsed;

                cost -= reserveUsed;

                session.Capital -= reserveUsed;
            }

            session.Capital -= cost;

            weeklyEventExpenses += -consequence.CapitalChange;
        }
        else
        {
            session.Capital += consequence.CapitalChange;
        }

        Jeepney target = gameEvent.TargetJeepney;

        if (target == null)
            return;

        if (target.AssignedDriver != null)
        {
            target.AssignedDriver.Trust += consequence.TrustChange;

            target.AssignedDriver.AddFatigue(consequence.FatigueChange);
        }

        target.ChangeConditionBy(consequence.ConditionChange);

        if (consequence.PermanentlyLoseVehicle)
        {
            target.PermanentlyLose(PermanentLossReason.Mechanical);
        }

        if (consequence.DriverResigns)
        {
            target.AssignedDriver.Resign();
            target.PermanentlyLose(PermanentLossReason.Driver);
            simulationUI.AddTerminalMessage($"{target.AssignedDriver.Name} has resigned. " +$"{target.Name} is no longer operational.");
        }
    }

    private void FinishDay()
    {
        if (currentDay >= numberOfDays)
        {
            EndSimulation();
            return;
        }

        currentDay++;

        dayTimer = dayDuration;

        isPaused = false;

        simulationUI.AddTerminalMessage($"DAY {currentDay}: Dispatch beginning.");

        simulationUI.Refresh();
    }

    private WeeklyReport GenerateWeeklyReport()
    {
        weeklyReport = new WeeklyReport
        {
            WeekNumber = plan.WeekNumber,
            BoundaryIncome = weeklyIncome,
            MaintenanceExpenses = plan.GetTotalMaintenanceCost(),
            CooperativeExpenses = cooperativeWeekResult != null ? cooperativeWeekResult.TotalExpenses : 0,
            EventExpenses = weeklyEventExpenses,
            NetIncome = weeklyIncome - plan.GetTotalMaintenanceCost() - weeklyEventExpenses - (cooperativeWeekResult != null ? cooperativeWeekResult.TotalExpenses : 0),
            StartingCapital = plan.StartingCapital,
            EndingCapital = session.Capital
        };

        Debug.Log($"Weekly Report - Week {weeklyReport.WeekNumber}");
        Debug.Log($"Boundary Income: {weeklyReport.BoundaryIncome}");
        Debug.Log($"Maintenance Expenses: {weeklyReport.MaintenanceExpenses}");
        Debug.Log($"Event Expenses: {weeklyReport.EventExpenses}");
        Debug.Log($"Net Income: {weeklyReport.NetIncome}");
        Debug.Log($"Starting Capital: {weeklyReport.StartingCapital}");
        Debug.Log($"Ending Capital: {weeklyReport.EndingCapital}");

        return weeklyReport;
    }

    private void EndSimulation()
    {
        isRunning = false;
        isPaused = false;

        simulationUI.AddTerminalMessage("WEEKLY SIMULATION COMPLETE.");

        cooperativeWeekResult = gameManager.CooperativeManager.ProcessWeekEnd();

        WeeklyReport report = GenerateWeeklyReport();

        if (!string.IsNullOrEmpty(cooperativeWeekResult.Summary))
        {
            report.Summary.Add(cooperativeWeekResult.Summary);
        }

        session.WeeklyReports.Add(report);

        gameManager.CampaignManager.CheckFailureConditions();

        gameManager.SwitchState(gameManager.SettlementState);
    }
}