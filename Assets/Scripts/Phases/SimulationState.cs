using UnityEngine;
using System.Collections.Generic;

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
    private int weeklyEventIncome;
    private int weeklyEventExpenses;

    private int emergencyReserveRemaining;
    public int EmergencyReserveRemaining => emergencyReserveRemaining;
    public int CurrentDay => currentDay;
    public int NumberOfDays => numberOfDays;
    public float DayTimer => dayTimer;
    public int WeeklyIncome => weeklyIncome;

    private WeeklyReport weeklyReport;
    private CooperativeWeekResult cooperativeWeekResult;

    private readonly List<SimulationChange> weeklyChanges = new();

    // event system
    private float eventTimer;
    private int eventsScheduledThisWeek;
    private int eventsTargetThisWeek;
    private int eventsScheduledToday;
    private int dailyEventLimit;
    private SimulationEventQueue eventQueue;
    public void EnterState(GameManager manager)
    {
        gameManager = manager;
        session = gameManager.GetGameSession();

        plan = session.CurrentPlan;

        eventManager = new EventManager(session);

        simulationUI = gameManager.GetSimulationUI();

        SetupSimulation();

        Debug.Log($"Campaign Week {session.CurrentWeek}");

        Debug.Log($"Milestone: " + $"{gameManager.CampaignManager.GetMilestoneTitle()}");

        simulationUI.Show();
        simulationUI.Initialize(this,session);
        simulationUI.AddTerminalMessage($"WEEK {session.CurrentWeek} — DISPATCH STARTED");
        simulationUI.AddTerminalMessage($"Fleet: {session.Fleet.Count} jeepneys");

        simulationUI.HideImpactPopup();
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

        UpdateEventScheduler();
    }

    private void SetupSimulation()
    {
        dayDuration = session.DayDuration;
        numberOfDays = session.NumberOfDays;

        currentDay = 1;
        dayTimer = dayDuration;

        weeklyIncome = 0;
        weeklyEventIncome = 0;
        weeklyEventExpenses = 0;

        emergencyReserveRemaining = plan != null ? plan.EmergencyReserve : 0;
        Debug.Log($"Emergency Reserve: ₱{emergencyReserveRemaining:N0}");

        weeklyChanges.Clear();

        eventsScheduledThisWeek = 0;
        eventsScheduledToday = 0;
        eventsTargetThisWeek = GetWeeklyEventTarget();
        dailyEventLimit = GetDailyEventLimit();
        eventTimer = GetNextEventDelay();

        eventQueue = simulationUI.EventQueue;
        eventQueue.Initialize(OnEventReady);
        eventManager.BeginWeek(session.CurrentWeek);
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

            if (jeepney.IsTemporarilyUnavailable)
            {
                string reason = jeepney.TemporaryUnavailableReason;

                RecordChange(
                    "FLEET",
                    $"{jeepney.Name} did not operate today. " +
                    $"{reason}. No boundary income was collected."
                );

                jeepney.CompleteUnavailableOperatingDay();

                continue;
            }

            int boundaryRemittance = jeepney.SimulateDailyOperation();

            session.Capital += boundaryRemittance;
            weeklyIncome += boundaryRemittance;

            simulationUI.AddTerminalMessage(
                $"{jeepney.AssignedDriver.Name}: " + 
                $"{jeepney.Name} collected ₱{jeepney.LastDailyGrossEarnings:N0}. " +
                $"Boundary: ₱{jeepney.DailyBoundary:N0}. " +
                $"Operator received ₱{boundaryRemittance:N0}.");
        }

        simulationUI.Refresh();

        // CheckForReactiveEvent();
    }

    // private void CheckForReactiveEvent()
    // {
    //     foreach (Jeepney jeepney in session.Fleet)
    //     {
    //         if (jeepney.IsPermanentlyLost)
    //             continue;

    //         // 1. Deterministic driver attrition
    //         if (eventManager.TryGetDriverAttritionEvent(jeepney,currentDay,out GameEvent driverEvent))
    //         {
    //             TriggerEvent(driverEvent);
    //             return;
    //         }

    //         // 2. Existing fatigue/mechanical events
    //         if (eventManager.TryGetReactiveEvent(jeepney,currentDay,out GameEvent reactiveEvent))
    //         {
    //             TriggerEvent(reactiveEvent);
    //             return;
    //         }
    //     }
    // }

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

    // public void ResolvePendingEvent(int choiceIndex)
    // {
    //     if (pendingEvent == null)
    //         return;

    //     if (choiceIndex < 0 ||
    //         choiceIndex >= pendingEvent.Choices.Count)
    //     {
    //         return;
    //     }

    //     EventChoice choice = pendingEvent.Choices[choiceIndex];

    //     ApplyChoice(pendingEvent, choice);

    //     // simulationUI.AddTerminalMessage($"EVENT RESOLVED: {choice.Summary}");
    //     RecordChange("EVENT", choice.Summary);

    //     pendingEvent = null;

    //     simulationUI.CloseEventPanel();

    //     FinishDay();
    // }

    public void ResolvePendingEvent(int choiceIndex)
    {
        if (pendingEvent == null)
            return;

        if (choiceIndex < 0 || choiceIndex >= pendingEvent.Choices.Count)
            return;

        EventChoice choice = pendingEvent.Choices[choiceIndex];

        ApplyChoice(pendingEvent,choice);

        // simulationUI.AddTerminalMessage($"EVENT RESOLVED: {choice.Summary}");
        RecordChange("EVENT", choice.Summary);

        pendingEvent = null;

        simulationUI.CloseEventPanel();

        eventQueue.MarkCurrentEventResolved();

        isPaused = false;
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

    // private void ApplyConsequence(GameEvent gameEvent, EventConsequence consequence)
    // {
    //     if (consequence.CapitalChange < 0)
    //     {
    //         int cost = -consequence.CapitalChange;

    //         if (gameEvent.IsEmergency)
    //         {
    //             int reserveUsed = Mathf.Min(emergencyReserveRemaining, cost);

    //             emergencyReserveRemaining -= reserveUsed;

    //             cost -= reserveUsed;

    //             session.Capital -= reserveUsed;
    //         }

    //         session.Capital -= cost;

    //         weeklyEventExpenses += -consequence.CapitalChange;
    //     }
    //     else
    //     {
    //         session.Capital += consequence.CapitalChange;
    //     }

    //     Jeepney target = gameEvent.TargetJeepney;

    //     if (target == null)
    //         return;

    //     if (target.AssignedDriver != null)
    //     {
    //         target.AssignedDriver.Trust += consequence.TrustChange;

    //         target.AssignedDriver.AddFatigue(consequence.FatigueChange);
    //     }

    //     target.ChangeConditionBy(consequence.ConditionChange);

    //     if (consequence.PermanentlyLoseVehicle)
    //     {
    //         target.PermanentlyLose(PermanentLossReason.Mechanical);
    //     }

    //     if (consequence.DriverResigns)
    //     {
    //         target.AssignedDriver.Resign();
    //         target.PermanentlyLose(PermanentLossReason.Driver);
    //         simulationUI.AddTerminalMessage($"{target.AssignedDriver.Name} has resigned. " +$"{target.Name} is no longer operational.");
    //     }
    // }

    private void ApplyConsequence(GameEvent gameEvent, EventConsequence consequence)
    {
        if (consequence == null)
            return;

        Jeepney target = gameEvent.TargetJeepney;

        /*
        * CAPITAL
        */
        if (consequence.CapitalChange != 0)
        {
            int reserveUsed = 0;
            int directCapitalChange;

            if (consequence.CapitalChange < 0)
            {
                int cost = -consequence.CapitalChange;

                if (gameEvent.IsEmergency)
                {
                    reserveUsed = Mathf.Min(emergencyReserveRemaining, cost);

                    emergencyReserveRemaining -= reserveUsed;

                    session.Capital -= reserveUsed;

                    cost -= reserveUsed;
                }

                session.Capital -= cost;

                directCapitalChange = -cost;
                weeklyEventExpenses += -consequence.CapitalChange;
            }
            else
            {
                session.Capital += consequence.CapitalChange;

                directCapitalChange = consequence.CapitalChange;
                weeklyEventIncome += consequence.CapitalChange;
            }

            // weeklyEventExpenses += Mathf.Abs(consequence.CapitalChange);

            if (reserveUsed > 0)
            {
                RecordChange(
                    "RESERVE",
                    $"Emergency reserve used -₱{reserveUsed:N0}"
                );

                simulationUI.ShowImpact(
                    $"-₱{reserveUsed:N0} RESERVE"
                );
            }

            if (directCapitalChange != 0)
            {
                RecordChange(
                    "CAPITAL",
                    $"Capital {(directCapitalChange > 0 ? "+" : "")}" +
                    $"₱{directCapitalChange:N0}"
                );

                simulationUI.ShowImpact(
                    directCapitalChange > 0
                        ? $"+₱{directCapitalChange:N0}"
                        : $"-₱{-directCapitalChange:N0}"
                );
            }
        }
/*
        * CAMPAIGN-LEVEL EFFECTS
        * These effects also apply to global events with no target jeepney.
        */
        if (consequence.RegulatoryPressureChange != 0)
        {
            session.RegulatoryPressure = Mathf.Clamp(
                session.RegulatoryPressure + consequence.RegulatoryPressureChange,
                0,
                100
            );

            RecordChange(
                "REGULATORY",
                $"Regulatory Pressure " +
                $"{(consequence.RegulatoryPressureChange > 0 ? "+" : "")}" +
                $"{consequence.RegulatoryPressureChange}"
            );

            simulationUI.ShowImpact(
                consequence.RegulatoryPressureChange > 0
                    ? $"+{consequence.RegulatoryPressureChange} REG. PRESSURE"
                    : $"{consequence.RegulatoryPressureChange} REG. PRESSURE"
            );
        }

        if (consequence.ModernizationReadinessChange != 0)
        {
            session.AddModernizationReadiness(consequence.ModernizationReadinessChange);

            RecordChange(
                "MODERNIZATION",
                $"Modernization Readiness " +
                $"{(consequence.ModernizationReadinessChange > 0 ? "+" : "")}" +
                $"{consequence.ModernizationReadinessChange}"
            );

            simulationUI.ShowImpact(
                consequence.ModernizationReadinessChange > 0
                    ? $"+{consequence.ModernizationReadinessChange} READINESS"
                    : $"{consequence.ModernizationReadinessChange} READINESS"
            );
        }
        /*
        * TARGET VEHICLE / DRIVER
        */
        if (target == null)
            return;
        
        /*
        * TEMPORARY VEHICLE UNAVAILABILITY
        */
        if (consequence.TemporaryUnavailableDays > 0)
        {
            string reason =
                string.IsNullOrWhiteSpace(
                    consequence.TemporaryUnavailableReason)
                ? "Temporarily unavailable"
                : consequence.TemporaryUnavailableReason.Trim();

            target.SetTemporaryUnavailability(
                consequence.TemporaryUnavailableDays,
                reason
            );

            RecordChange(
                "FLEET",
                $"{target.Name} will be unavailable for " +
                $"{consequence.TemporaryUnavailableDays} operating day(s). " +
                reason
            );

            simulationUI.ShowImpact(
                $"{target.Name} OFFLINE"
            );
        }

        Driver driver = target.AssignedDriver;

        if (driver != null)
        {
            if (consequence.TrustChange != 0)
            {
                driver.Trust = Mathf.Clamp(driver.Trust + consequence.TrustChange, 0, 100);

                RecordChange(
                    "TRUST",
                    $"{driver.Name}: Trust " +
                    $"{(consequence.TrustChange > 0 ? "+" : "")}" +
                    $"{consequence.TrustChange}"
                );

                simulationUI.ShowImpact(
                    consequence.TrustChange > 0
                        ? $"+{consequence.TrustChange} TRUST"
                        : $"{consequence.TrustChange} TRUST"
                );
            }

            if (consequence.FatigueChange != 0)
            {
                driver.AddFatigue(
                    consequence.FatigueChange
                );

                RecordChange(
                    "FATIGUE",
                    $"{driver.Name}: Fatigue " +
                    $"{(consequence.FatigueChange > 0 ? "+" : "")}" +
                    $"{consequence.FatigueChange}"
                );

                simulationUI.ShowImpact(
                    consequence.FatigueChange > 0
                        ? $"+{consequence.FatigueChange} FATIGUE"
                        : $"{consequence.FatigueChange} FATIGUE"
                );
            }
        }

        /*
        * CONDITION
        */
        if (consequence.ConditionChange != 0)
        {
            target.ChangeConditionBy(
                consequence.ConditionChange
            );

            RecordChange(
                "CONDITION",
                $"{target.Name}: Condition " +
                $"{(consequence.ConditionChange > 0 ? "+" : "")}" +
                $"{consequence.ConditionChange}"
            );

            simulationUI.ShowImpact(
                consequence.ConditionChange > 0
                    ? $"+{consequence.ConditionChange} CONDITION"
                    : $"{consequence.ConditionChange} CONDITION"
            );
        }

        /*
        * PERMANENT VEHICLE LOSS
        */
        if (consequence.PermanentlyLoseVehicle)
        {
            PermanentLossReason lossReason = consequence.VehicleLossReason;

            if (lossReason == PermanentLossReason.None)
                lossReason = PermanentLossReason.Mechanical;

            target.PermanentlyLose(lossReason);

            RecordChange(
                "FLEET",
                $"{target.Name} was permanently lost."
            );

            simulationUI.ShowImpact(
                $"{target.Name} LOST"
            );
        }

        /*
        * DRIVER RESIGNATION
        */
        if (consequence.DriverResigns)
        {
            if (target.AssignedDriver != null)
            {
                string driverName = target.AssignedDriver.Name;

                target.AssignedDriver.Resign();

                target.PermanentlyLose(PermanentLossReason.Driver);

                RecordChange(
                    "DRIVER",
                    $"{driverName} resigned. " +
                    $"{target.Name} is no longer operational."
                );

                simulationUI.ShowImpact(
                    "DRIVER RESIGNED"
                );
            }
        }
    }


    private void RecordChange(string category,string message)
    {
        SimulationChange change = new SimulationChange(currentDay, category, message);

        weeklyChanges.Add(change);

        simulationUI.AddTerminalMessage(change.GetDisplayText());
    }

    private void FinishDay()
    {
        if (currentDay >= numberOfDays)
        {
            EndSimulation();
            return;
        }

        currentDay++;

        eventsScheduledToday = 0;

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
            EventIncome = weeklyEventIncome,
            NetIncome = weeklyIncome + weeklyEventIncome - plan.GetTotalMaintenanceCost() - weeklyEventExpenses - (cooperativeWeekResult != null ? cooperativeWeekResult.TotalExpenses : 0),
            // NetIncome = weeklyIncome - plan.GetTotalMaintenanceCost() - weeklyEventExpenses - (cooperativeWeekResult != null ? cooperativeWeekResult.TotalExpenses : 0),
            StartingCapital = plan.StartingCapital,
            EndingCapital = session.Capital
        };

        Debug.Log($"Weekly Report - Week {weeklyReport.WeekNumber}");
        Debug.Log($"Boundary Income: {weeklyReport.BoundaryIncome}");
        Debug.Log($"Maintenance Expenses: {weeklyReport.MaintenanceExpenses}");
        Debug.Log($"Event Income: {weeklyReport.EventIncome}");
        Debug.Log($"Event Expenses: {weeklyReport.EventExpenses}");
        Debug.Log($"Net Income: {weeklyReport.NetIncome}");
        Debug.Log($"Starting Capital: {weeklyReport.StartingCapital}");
        Debug.Log($"Ending Capital: {weeklyReport.EndingCapital}");

        return weeklyReport;
    }
    private int GetWeeklyEventTarget() // to be tweaked. not using current week num lol
    {
        switch (session.CurrentWeek)
        {
            case 1:
                return 2;

            case 2:
                return 4;

            case 3:
                return 6;

            case 4:
                return 8;

            case 5:
                return 10;

            case 6:
                return 12;

            default:
                return 6;
        }
    }
    private int GetDailyEventLimit()
    {
        switch (session.CurrentWeek)
        {
            case 1:
            case 2:
                return 1;

            case 3:
            case 4:
                return 2;

            case 5:
            case 6:
                return 3;

            default:
                return 3;
        }
    }

    private float GetNextEventDelay()
    {
        if (eventsScheduledThisWeek >= eventsTargetThisWeek)
        {
            return float.MaxValue;
        }

        // int eventsRemaining = eventsTargetThisWeek - eventsScheduledThisWeek;
        float totalSimulationTime = dayDuration * numberOfDays;

        float approximateInterval = totalSimulationTime / (eventsTargetThisWeek + 1);

        float jitter = Random.Range(0.75f,1.25f);

        return approximateInterval * jitter;
    }

    private void UpdateEventScheduler()
    {
        if (eventsScheduledThisWeek >= eventsTargetThisWeek)
        {
            return;
        }

        if (eventsScheduledToday >= dailyEventLimit)
        {
            return;
        }

        if (eventQueue.IsBusy)
        {
            return;
        }

        eventTimer -= Time.deltaTime;

        if (eventTimer > 0f)
            return;

        TryScheduleEvent();
    }

    private void TryScheduleEvent()
    {
        int difficulty = gameManager.CampaignManager.GetDifficultyLevel();

        if (eventManager.TryGetEvent(session.Fleet, currentDay, difficulty, out GameEvent gameEvent))
        {
            eventQueue.Enqueue(gameEvent);

            eventsScheduledThisWeek++;
            eventsScheduledToday++;

            eventTimer = GetNextEventDelay();

            simulationUI.AddTerminalMessage($"EVENT QUEUED: {gameEvent.Title}");
        }
        else
        {
            /*
            * No eligible event right now.
            * Retry soon rather than consuming
            * the weekly event slot.
            */
            eventTimer = Mathf.Min(1.0f, dayDuration * 0.25f);
        }
    }

    private void OnEventReady(GameEvent queuedEvent)
    {
        if (queuedEvent == null)
        {
            eventQueue.MarkCurrentEventResolved();
            return;
        }

        pendingEvent =
            queuedEvent;

        isPaused = true;

        simulationUI.AddTerminalMessage($"ALERT: {queuedEvent.Title}");

        simulationUI.ShowEventNotification(queuedEvent);
    }

    private void EndSimulation()
    {
        isRunning = false;
        isPaused = false;

        simulationUI.AddTerminalMessage("WEEKLY SIMULATION COMPLETE.");

        cooperativeWeekResult = gameManager.CooperativeManager.ProcessWeekEnd();

        if (cooperativeWeekResult.DuesPaid > 0)
        {
            weeklyChanges.Add(
                new SimulationChange(
                    currentDay,
                    "COOPERATIVE",
                    $"Cooperative dues -₱{cooperativeWeekResult.DuesPaid:N0}"
                )
            );
        }

        if (cooperativeWeekResult.SharePayment > 0)
        {
            weeklyChanges.Add(
                new SimulationChange(
                    currentDay,
                    "COOPERATIVE",
                    $"Share contribution -₱{cooperativeWeekResult.SharePayment:N0}"
                )
            );
        }

        if (cooperativeWeekResult.ReadinessChange > 0)
        {
            weeklyChanges.Add(
                new SimulationChange(
                    currentDay,
                    "MODERNIZATION",
                    $"Modernization Readiness +" +
                    $"{cooperativeWeekResult.ReadinessChange}"
                )
            );
        }

        WeeklyReport report = GenerateWeeklyReport();

        report.ChangeLog.Clear();
        report.ChangeLog.AddRange(weeklyChanges);

        if (!string.IsNullOrEmpty(cooperativeWeekResult.Summary))
        {
            report.Summary.Add(cooperativeWeekResult.Summary);
        }

        session.WeeklyReports.Add(report);

        gameManager.CampaignManager.CheckFailureConditions();

        gameManager.SwitchState(gameManager.SettlementState);
    }
}