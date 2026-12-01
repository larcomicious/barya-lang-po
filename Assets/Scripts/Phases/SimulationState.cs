using UnityEngine;
using System.Collections.Generic;

public enum SimulationPhase
{
    Operating,
    WeekComplete
}

public class SimulationState : IGameState
{
    private class PendingVehicleUnavailability
    {
        public Jeepney Vehicle;
        public int Days;
        public int ActivationAbsoluteDay;
        public string Reason;
    }

    private GameManager gameManager;
    private GameSessionData session;

    private SimulationUI simulationUI;
    private WeeklyPlan plan;

    private EventManager eventManager;
    private GameEvent selectedEvent;
    private readonly Dictionary<GameEvent, WeeklyEventRecord> eventRecords = new();

    private float dayDuration;
    private int numberOfDays;

    private float dayTimer;
    private int currentDay;

    private bool isRunning;
    private bool isPaused;
    private bool isManuallyPaused;
    private bool weekEndingPending;
    private float pendingHandlingMinutes;

    private const int MaximumActiveUrgentEvents = 2;
    private const float TimeStepEpsilon = 0.0001f;

    // Events waiting for an urgent slot to become available.
    // Their response windows do not start until they are presented.
    private readonly Queue<GameEvent> pendingEventPresentations = new();

    private int weeklyIncome;
    private int weeklyEventIncome;
    private int weeklyEventExpenses;

    public bool IsManuallyPaused => isManuallyPaused;

    public int CurrentDay => currentDay;
    public int NumberOfDays => numberOfDays;
    public float DayTimer => dayTimer;
    public int WeeklyIncome => weeklyIncome;

    public string CurrentWeekdayName => OperatingCalendar.GetWeekdayName(currentDay);

    public bool IsCurrentDayWeekend => OperatingCalendar.IsWeekend(currentDay);

    public bool IsCurrentDayHoliday => session != null && session.IsHoliday(GetAbsoluteOperatingDay());

    public int CurrentDailyBoundary => SimulationBalance.GetDailyBoundary(IsCurrentDayWeekend || IsCurrentDayHoliday);

    public string CurrentCalendarLabel
    {
        get
        {
            string dayType = IsCurrentDayHoliday
                ? " · HOLIDAY"
                : IsCurrentDayWeekend ? " · WEEKEND" : string.Empty;

            return $"{CurrentWeekdayName} · DAY {currentDay}/{numberOfDays}{dayType}";
        }
    }

    private WeeklyReport weeklyReport;
    private CooperativeWeekResult cooperativeWeekResult;

    private readonly List<SimulationChange> weeklyChanges = new();

    private readonly List<WeeklyEventRecord> weeklyEventRecords = new();

    private WeeklyEventRecord activeEventRecord;
    private WeeklyStateSnapshot weekStartSnapshot;

    // event system
    private float eventTimer;
    private int eventsScheduledThisWeek;
    private int eventsTargetThisWeek;
    private int eventsScheduledToday;
    private int dailyEventLimit;
    private SimulationEventQueue eventQueue;
    private readonly List<PendingVehicleUnavailability> pendingVehicleUnavailability = new();

    // speed settings
    private static readonly float[] SimulationSpeedOptions = {1f, 2f, 3f, 5f};
    private int simulationSpeedIndex = 0;
    public float SimulationSpeed => SimulationSpeedOptions[simulationSpeedIndex];


    private SimulationPhase currentPhase = SimulationPhase.Operating;
    public SimulationPhase CurrentPhase => currentPhase;
    public bool IsWeekComplete => currentPhase == SimulationPhase.WeekComplete;
    
    public void EnterState(GameManager manager)
    {
        gameManager = manager;
        session = gameManager.GetGameSession();

        plan = session.CurrentPlan;

        if (eventManager == null)
        {
            eventManager = new EventManager(session);
        }
        else
        {
            eventManager.SetSession(session);
        }

        simulationUI = gameManager.GetSimulationUI();

        SetupSimulation();

        Debug.Log($"Campaign Week {session.CurrentWeek}");

        Debug.Log($"Milestone: " + $"{gameManager.CampaignManager.GetMilestoneTitle()}");

        simulationUI.Show();
        simulationUI.Initialize(this, session);
        simulationUI.RefreshTimer(dayTimer, dayDuration, SimulationSpeed);
        simulationUI.AddTerminalMessage($"WEEK {session.CurrentWeek} — DISPATCH STARTED");
        simulationUI.AddTerminalMessage($"Fleet: {session.Fleet.Count} jeepneys");
        LogOperatingDayDetails();

        simulationUI.HideImpactPopup();
        StartSimulation();
        
    }

    public void ExitState()
    {
        gameManager = null;
        session = null;
        plan = null;

        selectedEvent = null;
        eventRecords.Clear();
        eventQueue?.Clear();
        pendingEventPresentations.Clear();

        pendingHandlingMinutes = 0f;
        weekEndingPending = false;
        isManuallyPaused = false;

        if (simulationUI != null)
        {
            simulationUI.Hide();
            simulationUI.Cleanup();
        }
    
        simulationUI = null;
        isRunning = false;
        isPaused = false;
    }

    // public void UpdateState()
    // {
    //     if (!isRunning || isPaused || currentPhase != SimulationPhase.Operating)
    //         return;

    //     float simulationDeltaTime = Time.deltaTime * SimulationSpeed;

    //     dayTimer -= simulationDeltaTime;

    //     if (dayTimer < 0f)
    //         dayTimer = 0f;

    //     UpdateEventScheduler();
        
    //     if (dayTimer <= 0f)
    //     {
    //         CompleteCurrentDay();
    //     }

    //     simulationUI.RefreshTimer(dayTimer, dayDuration, SimulationSpeed);

    //     // Fleet dispatch progress should remain stopped
    //     // while the entire operation is suspended.
    //     if (session.IsFleetSuspended)
    //     {
    //         simulationUI.RefreshDispatchProgress(0f);
    //     }
    //     else
    //     {
    //         simulationUI.RefreshDispatchProgress(
    //             1f - (dayTimer / dayDuration)
    //         );
    //     }
    // }
    public void UpdateState()
    {
        if (!isRunning || isPaused || currentPhase != SimulationPhase.Operating)
            return;

        if (weekEndingPending)
        {
            TryCompleteWeekEndIfReady();
            RefreshOperatingUI();
            return;
        }

        float simulationDeltaTime = Time.deltaTime * SimulationSpeed;

        AdvanceSimulationSeconds(simulationDeltaTime);
    }

    private void RefreshOperatingUI()
    {
        if (simulationUI == null || dayDuration <= 0f)
            return;

        simulationUI.RefreshTimer(dayTimer, dayDuration, SimulationSpeed);

        // if (session != null && session.IsFleetSuspended)
        //     simulationUI.RefreshDispatchProgress(0f);
        // else
        //     simulationUI.RefreshDispatchProgress(1f - (dayTimer / dayDuration));
        
        simulationUI.RefreshEventNotifications();
    }


    private void SetupSimulation()
    {
        dayDuration = session.DayDuration;
        numberOfDays = session.NumberOfDays;

        currentPhase = SimulationPhase.Operating;

        currentDay = 1;
        dayTimer = dayDuration;
        ApplyCurrentDailyBoundary();

        ActivatePendingVehicleUnavailability(GetAbsoluteOperatingDay());

        weeklyIncome = 0;
        weeklyEventIncome = 0;
        weeklyEventExpenses = 0;

        weeklyChanges.Clear();
        weeklyEventRecords.Clear();

        selectedEvent = null;
        eventRecords.Clear();
        activeEventRecord = null;
        pendingEventPresentations.Clear();

        pendingHandlingMinutes = 0f;
        weekEndingPending = false;
        isManuallyPaused = false;

        eventsScheduledThisWeek = 0;
        eventsScheduledToday = 0;
        eventsTargetThisWeek = GetWeeklyEventTarget();
        dailyEventLimit = GetDailyEventLimit();
        eventTimer = GetNextEventDelay();

        eventQueue = simulationUI.EventQueue;
        eventQueue.Initialize(OnEventReady);
        eventManager.BeginWeek(session.CurrentWeek);

        weekStartSnapshot = CaptureStateSnapshot(WeeklySnapshotMoment.WeekStartAfterPlanning, 0);
    }

    private void StartSimulation()
    {
        isRunning = true;
        isManuallyPaused = false;
        isPaused = false;

        simulationUI.RefreshPauseControl(false);
    }

    public void PauseSimulation()
    {
        if (!isRunning || currentPhase != SimulationPhase.Operating)
            return;

        isManuallyPaused = true;
        isPaused = true;

        simulationUI.RefreshPauseControl(true);
    }

    public void ResumeSimulation()
    {
        isManuallyPaused = false;

        // An open event decision panel still requires the simulation to pause.
        isPaused = selectedEvent != null;

        simulationUI.RefreshPauseControl(false);

        if (!isPaused)
            ConsumePendingHandlingTime();
    }

    public void ToggleSimulationPause()
    {
        if (isManuallyPaused)
            ResumeSimulation();
        else
            PauseSimulation();
    }

    private void ApplyCurrentDailyBoundary()
    {
        if (session == null || session.Fleet == null)
            return;


        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            jeepney.SetDailyBoundary(CurrentDailyBoundary);
        }
    }

    private void LogOperatingDayDetails()
    {
        string holidayLabel = IsCurrentDayHoliday ? " (HOLIDAY)" : string.Empty;

        simulationUI.AddTerminalMessage(
            $"{CurrentWeekdayName}{holidayLabel} | " +
            $"Operating hours: 5:00 AM–10:00 PM | " +
            $"Daily boundary per jeepney: ₱{CurrentDailyBoundary:N0}"
        );
    }

    private void CompleteCurrentDay()
    {
        if (!isRunning || currentPhase != SimulationPhase.Operating || dayTimer > TimeStepEpsilon)
            return;

        // Daily operations settle even if incidents remain unresolved.
        // Their response windows pause overnight.
        SimulateDay();

        FinishDay();
    }

    private void SimulateDay()
    {
        if (session.IsFleetSuspended)
        {
            string reason = session.FleetSuspensionReason;

            RecordChange(
                "OPERATIONS",
                $"The entire fleet did not operate today. {reason}"
            );

            // Vehicle-specific temporary unavailability still advances
            // as simulation days pass, even while the fleet is suspended.
            foreach (Jeepney jeepney in session.Fleet)
            {
                if (jeepney == null || jeepney.IsPermanentlyLost)
                    continue;

                if (jeepney.IsTemporarilyUnavailable)
                {
                    jeepney.CompleteUnavailableOperatingDay();
                }
            }

            session.CompleteFleetSuspensionDay();

            simulationUI.AddTerminalMessage(
                $"Fleet suspension day completed. " +
                $"{session.FleetSuspensionDaysRemaining} day(s) remaining."
            );

            simulationUI.Refresh();

            return;
        }
        simulationUI.AddTerminalMessage($"DAY {currentDay}: Fleet operating...");

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            // Permanently lost vehicles no longer operate.
            if (jeepney.IsPermanentlyLost)
                continue;

            // Temporary unavailability consumes one operating day.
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

            // Check the remaining operational requirements.
            if (!jeepney.CanOperateToday)
            {
                RecordChange(
                    "FLEET",
                    $"{jeepney.Name} could not operate because " +
                    "its vehicle or driver was unavailable."
                );

                continue;
            }

            int boundaryRemittance = jeepney.SimulateDailyOperation(out bool mechanicalLossOccurred);

            session.Capital += boundaryRemittance;
            weeklyIncome += boundaryRemittance;

            if (mechanicalLossOccurred)
            {
                RecordChange(
                    "FLEET",
                    $"{jeepney.Name} suffered a mechanical failure and is now permanently lost."
                );

                simulationUI.ShowImpact($"{jeepney.Name} LOST", "jeepney", 1);
            }
            simulationUI.ShowImpact($"INCOME: ₱{boundaryRemittance:N0}", "capital", 0);

            simulationUI.AddTerminalMessage(
                $"{jeepney.AssignedDriver.Name}: " +
                $"{jeepney.Name} collected " +
                $"₱{jeepney.LastDailyGrossEarnings:N0}. " +
                $"Boundary: ₱{jeepney.DailyBoundary:N0}. " +
                $"Operator received ₱{boundaryRemittance:N0}."
            );
        }

        simulationUI.Refresh();
    }

    private void EnterWeekCompleteState()
    {
        currentPhase = SimulationPhase.WeekComplete;
        isPaused = true;

        simulationUI.AddTerminalMessage(
            "WEEK COMPLETE. OPERATIONS ARE IDLE."
        );

        simulationUI.ShowWeekComplete(session.CurrentWeek);
        simulationUI.Refresh();
    }

    public void ContinueToSettlement()
    {
        if (!isRunning || !IsWeekComplete)
            return;

        EndSimulation();
    }


    public void OpenEvent(GameEvent gameEvent)
    {
        if (gameEvent == null || selectedEvent != null || eventQueue == null || !eventQueue.Contains(gameEvent))
            return;

        selectedEvent = gameEvent;

        // Opening a decision panel pauses all operating-time systems.
        isPaused = true;

        simulationUI.OpenEventPanel(gameEvent);
    }

    public void CloseSelectedEvent()
    {
        if (selectedEvent == null)
            return;

        selectedEvent = null;

        simulationUI.CloseEventPanel();

        // Preserve a manually activated global pause.
        isPaused = isManuallyPaused;

        if (!isPaused)
            ConsumePendingHandlingTime();
    }

    public void ResolveEvent(GameEvent gameEvent, int choiceIndex)
    {
        if (gameEvent == null || selectedEvent != gameEvent || eventQueue == null || !eventQueue.Contains(gameEvent))
            return;

        if (choiceIndex < 0 || choiceIndex >= gameEvent.Choices.Count)
            return;

        if (!eventRecords.TryGetValue(gameEvent, out WeeklyEventRecord eventRecord))
        {
            Debug.LogError($"[SimulationState] Missing event record for {gameEvent.Title}.");

            return;
        }

        EventChoice choice = gameEvent.Choices[choiceIndex];

        int handlingTime = Mathf.Max(0, choice.HandlingTimeMinutes);

        // Record the player's decision and when it was made.
        eventRecord.ChoiceId = choice.ChoiceId;
        eventRecord.ChoiceText = choice.Text;
        eventRecord.ChoiceSummary = choice.Summary;
        eventRecord.HandlingTimeMinutes = handlingTime;

        eventRecord.ResolutionWeek = session.CurrentWeek;
        eventRecord.ResolutionDay = currentDay;
        eventRecord.ResolutionTime = GetCurrentClockTime();

        // Apply the selected consequences immediately.
        activeEventRecord = eventRecord;

        ApplyChoice(gameEvent, choice);

        activeEventRecord = null;

        RecordChange(
            "EVENT",
            $"{gameEvent.Title}: {choice.Text}. {choice.Summary}",
            false
        );

        // Resolve only the selected incident.
        eventQueue.Remove(gameEvent);
        eventRecords.Remove(gameEvent);

        simulationUI.RemoveEventNotification(gameEvent);

        selectedEvent = null;
        simulationUI.CloseEventPanel();

        isPaused = isManuallyPaused;

        // A waiting event may now be presented.
        // Its response window begins before this action's handling time.
        TryPresentPendingEvents();

        pendingHandlingMinutes += handlingTime;

        if (!isPaused)
            ConsumePendingHandlingTime();

        if (weekEndingPending)
            TryCompleteWeekEndIfReady();

        simulationUI.Refresh();
    }

    private void ApplyChoice(GameEvent gameEvent, EventChoice choice)
    {
        foreach (EventConsequence consequence in choice.Consequences)
        {
            if (consequence == null)
                continue;
            
            ApplyConsequence(gameEvent, consequence);
        }

        // only schedules the follow-up associated with the choice that the player actually selected. It doesn't schedule follow-ups for choices that weren't taken.
        if (choice.FollowUps != null && choice.FollowUps.Count > 0)
        {
            eventManager.ScheduleFollowUps(
                choice.FollowUps,
                gameEvent.TargetJeepney,
                choice.FollowUpDelayDays,
                currentDay,
                gameEvent.Id,
                choice.ChoiceId,
                gameEvent.ChainDepth
            );
        }
        else if (!string.IsNullOrWhiteSpace(choice.FollowUpEventId))
        {
            // Compatibility with choices that only specify the legacy field.
            eventManager.ScheduleFollowUp(
                choice.FollowUpEventId,
                gameEvent.TargetJeepney,
                choice.FollowUpDelayDays,
                currentDay,
                gameEvent.Id,
                choice.ChoiceId,
                gameEvent.ChainDepth
            );
        }

        simulationUI.Refresh();
    }

    private void ApplyConsequence(GameEvent gameEvent, EventConsequence consequence)
    {
        if (consequence == null)
            return;

        Jeepney target = gameEvent.TargetJeepney;

        /*
        * CAPITAL
        *
        * All event-related money changes use the shared capital pool.
        * There is no separate emergency reserve.
        */
        if (consequence.CapitalChange != 0)
        {
            int capitalChange = consequence.CapitalChange;

            session.Capital += capitalChange;

            if (capitalChange < 0)
            {
                weeklyEventExpenses += -capitalChange;
            }
            else
            {
                weeklyEventIncome += capitalChange;
            }

            RecordChange(
                "CAPITAL",
                $"Capital {(capitalChange > 0 ? "+" : "")}" +
                $"₱{capitalChange:N0}"
            );

            simulationUI.ShowImpact(
                capitalChange > 0 ? $"+₱{capitalChange:N0}": $"-₱{-capitalChange:N0}", 
                "capital",
                capitalChange > 0 ? 0 : 1);
        }
        /* CAMPAIGN-LEVEL EFFECTS
        * These effects also apply to global events with no target jeepney.
        */
        if (consequence.RegulatoryPressureChange != 0)
        {
            session.RegulatoryPressure = Mathf.Clamp(
                session.RegulatoryPressure + consequence.RegulatoryPressureChange,
                0,
                100
            );

            gameManager.CampaignManager.RefreshRegulatoryFailureFlag();

            RecordChange(
                "REGULATORY",
                $"Regulatory Pressure " +
                $"{(consequence.RegulatoryPressureChange > 0 ? "+" : "")}" +
                $"{consequence.RegulatoryPressureChange}"
            );

            simulationUI.ShowImpact(
                consequence.RegulatoryPressureChange > 0
                    ? $"+{consequence.RegulatoryPressureChange} REG. PRESSURE"
                    : $"{consequence.RegulatoryPressureChange} REG. PRESSURE",
                "pressure",
                consequence.RegulatoryPressureChange > 0 ? 1 : 0);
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
                    : $"{consequence.ModernizationReadinessChange} READINESS",
                "modernization",
                consequence.ModernizationReadinessChange > 0 ? 0 : 1
            );
        }

        /*
        * FLEET-WIDE OPERATIONAL SUSPENSION
        */
        if (consequence.FleetSuspensionDays > 0)
        {
            string reason =
                string.IsNullOrWhiteSpace(consequence.FleetSuspensionReason)
                    ? "Fleet-wide operational disruption"
                    : consequence.FleetSuspensionReason.Trim();

            session.ApplyFleetSuspension(
                consequence.FleetSuspensionDays,
                reason
            );

            RecordChange(
                "OPERATIONS",
                $"Fleet operations suspended for at least " +
                $"{session.FleetSuspensionDaysRemaining} operating day(s). " +
                reason
            );

            simulationUI.ShowImpact(
                "FLEET OPERATIONS SUSPENDED",
                "fleet",
                2
            );
        }

        /*
        * FLEET-WIDE DRIVER TRUST
        */
        if (consequence.FleetDriverTrustChange != 0)
        {
            int affectedDrivers = 0;

            foreach (Jeepney jeepney in session.Fleet)
            {
                if (jeepney == null ||
                    jeepney.AssignedDriver == null ||
                    jeepney.AssignedDriver.HasResigned)
                {
                    continue;
                }

                Driver cur_driver = jeepney.AssignedDriver;

                int previousTrust = cur_driver.Trust;

                cur_driver.Trust = Mathf.Clamp(
                    cur_driver.Trust + consequence.FleetDriverTrustChange,
                    0,
                    100
                );

                int actualChange = cur_driver.Trust - previousTrust;

                if (actualChange == 0)
                    continue;

                affectedDrivers++;

                RecordChange(
                    "TRUST",
                    $"{cur_driver.Name}: Trust " +
                    $"{(actualChange > 0 ? "+" : "")}{actualChange}"
                );
            }

            if (affectedDrivers > 0)
            {
                simulationUI.ShowImpact(
                    consequence.FleetDriverTrustChange > 0
                        ? $"+{consequence.FleetDriverTrustChange} FLEET TRUST"
                        : $"{consequence.FleetDriverTrustChange} FLEET TRUST",
                    "fleet",
                    consequence.FleetDriverTrustChange > 0 ? 0 : 1
                );
            }

            Debug.Log(
                $"[Simulation] Fleet-wide trust change applied to " +
                $"{affectedDrivers} driver(s)."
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
            int unavailableDays = consequence.TemporaryUnavailableDays;

            int activationDelay = Mathf.Max(0, consequence.TemporaryUnavailableActivationDelayDays);

            string reason =
                string.IsNullOrWhiteSpace(consequence.TemporaryUnavailableReason)
                    ? "Temporarily unavailable"
                    : consequence.TemporaryUnavailableReason.Trim();

            if (activationDelay == 0)
            {
                // Immediate unavailability.
                target.SetTemporaryUnavailability(unavailableDays, reason);

                RecordChange(
                    "FLEET",
                    $"{target.Name} is immediately unavailable for " +
                    $"{unavailableDays} operating day(s). {reason}"
                );

                simulationUI.ShowImpact($"{target.Name} OFFLINE", "jeepney", 2);
            }
            else
            {
                // Deferred unavailability.
                int activationAbsoluteDay = GetAbsoluteOperatingDay() + activationDelay;

                pendingVehicleUnavailability.Add(
                    new PendingVehicleUnavailability
                    {
                        Vehicle = target,
                        Days = unavailableDays,
                        ActivationAbsoluteDay = activationAbsoluteDay,
                        Reason = reason
                    }
                );

                RecordChange(
                    "FLEET",
                    $"{target.Name} will become unavailable in " +
                    $"{activationDelay} operating day(s), for " +
                    $"{unavailableDays} operating day(s). {reason}"
                );

                simulationUI.ShowImpact($"{target.Name} OFFLINE SOON", "jeepney", 2);
            }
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
                        : $"{consequence.TrustChange} TRUST",
                    "trust",
                    consequence.TrustChange > 0 ? 0 : 1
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
                        : $"{consequence.FatigueChange} FATIGUE",
                    "fatigue",
                    consequence.FatigueChange > 0 ? 1 : 0
                );
            }
        }

        /*
        * CONDITION
        */
        if (consequence.ConditionChange != 0)
        {
            bool mechanicalLossOccurred = target.ChangeConditionBy(consequence.ConditionChange);

            RecordChange(
                "CONDITION",
                $"{target.Name}: Condition " +
                $"{(consequence.ConditionChange > 0 ? "+" : "")}" +
                $"{consequence.ConditionChange}"
            );

            simulationUI.ShowImpact(
                consequence.ConditionChange > 0
                    ? $"+{consequence.ConditionChange} CONDITION"
                    : $"{consequence.ConditionChange} CONDITION",
                "condition",
                consequence.ConditionChange > 0 ? 0 : 1
            );

            if (mechanicalLossOccurred)
            {
                RecordChange(
                    "FLEET",
                    $"{target.Name} suffered a mechanical failure and is now permanently lost."
                );

                simulationUI.ShowImpact($"{target.Name} LOST", "jeepney", 1);
            }
                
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
                $"{target.Name} LOST", "jeepney", 1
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

                simulationUI.ShowImpact("DRIVER RESIGNED", "driver", 1);
            }
        }
    }


    private void RecordChange(string category, string message, bool associateWithActiveEvent = true)
    {
        SimulationChange change = new SimulationChange(currentDay, category, message);

        weeklyChanges.Add(change);

        if (associateWithActiveEvent && activeEventRecord != null)
        {
            activeEventRecord.AppliedChanges.Add(
                new SimulationChange(
                    change.Day,
                    change.Category,
                    change.Message
                )
            );
        }

        simulationUI.AddTerminalMessage(change.GetDisplayText());
    }

    private void FinishDay()
    {
        if (currentDay >= numberOfDays)
        {
            ActivatePendingVehicleUnavailability(GetAbsoluteOperatingDay() + 1);

            // Do not carry active incidents into the next week's planning phase.
            // Remaining events can be resolved during the end-of-week closeout.
            if (GetOutstandingEventCount() > 0)
            {
                weekEndingPending = true;
                dayTimer = 0f;

                simulationUI.AddTerminalMessage(
                    "OPERATING WEEK CLOSED. Resolve remaining incidents " +
                    "before weekly settlement. Response windows are paused."
                );

                simulationUI.Refresh();
                return;
            }

            EnterWeekCompleteState();
            return;
        }

        currentDay++;

        ApplyCurrentDailyBoundary();
        ActivatePendingVehicleUnavailability(GetAbsoluteOperatingDay());

        eventsScheduledToday = 0;

        dayTimer = dayDuration;
        isPaused = isManuallyPaused;

        simulationUI.AddTerminalMessage($"DAY {currentDay}: Dispatch beginning.");

        LogOperatingDayDetails();
        simulationUI.Refresh();
    }

    private void ActivatePendingVehicleUnavailability(int absoluteDayToPrepare)
    {
        for (int i = pendingVehicleUnavailability.Count - 1; i >= 0; i--)
        {
            PendingVehicleUnavailability pending = pendingVehicleUnavailability[i];

            if (pending.ActivationAbsoluteDay > absoluteDayToPrepare)
                continue;

            if (pending.Vehicle != null && !pending.Vehicle.IsPermanentlyLost)
            {
                pending.Vehicle.SetTemporaryUnavailability(pending.Days, pending.Reason);

                RecordChange(
                    "FLEET",
                    $"{pending.Vehicle.Name} is now unavailable for " +
                    $"{pending.Days} operating day(s). {pending.Reason}"
                );

                Debug.Log(
                    $"[Simulation] Activated delayed unavailability for " +
                    $"{pending.Vehicle.Name}. Duration: {pending.Days} day(s)."
                );
            }

            pendingVehicleUnavailability.RemoveAt(i);
        }
    }


    private WeeklyStateSnapshot CaptureStateSnapshot(WeeklySnapshotMoment moment, int dayNumber)
    {
        WeeklyStateSnapshot snapshot = new WeeklyStateSnapshot
        {
            WeekNumber = session.CurrentWeek,
            DayNumber = dayNumber,
            Moment = moment,

            // General operation
            Capital = session.Capital,
            CampaignStatus = session.CampaignStatus,
            CampaignOutcome = session.CampaignOutcome,

            // Campaign conditions
            HasRegulatoryFailure = session.HasRegulatoryFailure,
            HasCooperativeDebtFailure = session.HasCooperativeDebtFailure,
            HasFleetAttritionFailure = session.HasFleetAttritionFailure,
            HasMechanicalAttritionFailure = session.HasMechanicalAttritionFailure,

            RegulatoryPressure = session.RegulatoryPressure,
            ModernizationReadiness = session.ModernizationReadiness,

            // Consolidation
            ConsolidationStatus = session.ConsolidationStatus,
            IsCooperativeMember = session.IsCooperativeMember,
            ConsolidationDecisionMade = session.ConsolidationDecisionMade,

            CooperativeSharePaid = session.CooperativeSharePaid,
            CooperativeShareRemaining = session.CooperativeShareRemaining,
            CooperativeDebt = session.CooperativeDebt,
            CooperativeShareRequirementMet = session.CooperativeShareRequirementMet,

            // Fleet-wide suspension
            IsFleetSuspended = session.IsFleetSuspended,
            FleetSuspensionDaysRemaining = session.FleetSuspensionDaysRemaining,
            FleetSuspensionReason = session.FleetSuspensionReason
        };

        foreach (Jeepney jeepney in session.Fleet)
        {
            if (jeepney == null)
                continue;

            Driver driver = jeepney.AssignedDriver;

            JeepneyStateSnapshot vehicleSnapshot =
                new JeepneyStateSnapshot
                {
                    Id = jeepney.Id,
                    Name = jeepney.Name,

                    // Mechanical state
                    ConditionValue = jeepney.ConditionValue,
                    Condition = jeepney.Condition,

                    MaintenanceTier = jeepney.MaintenanceTier,
                    MaintenanceCost = jeepney.MaintenanceCost,

                    // Availability and loss
                    IsPermanentlyLost = jeepney.IsPermanentlyLost,
                    PermanentLossReason = jeepney.PermanentLossReason,

                    IsTemporarilyUnavailable = jeepney.IsTemporarilyUnavailable,
                    TemporaryUnavailableDaysRemaining = jeepney.TemporaryUnavailableDaysRemaining,

                    TemporaryUnavailableReason = jeepney.TemporaryUnavailableReason,

                    UnavailableReason = jeepney.UnavailableReason,

                    CanOperateToday = jeepney.CanOperateToday,
                    CanReturnToService = jeepney.CanReturnToService,

                    // Financial and operational state
                    CurrentEarnings = jeepney.CurrentEarnings,
                    DailyBoundary = jeepney.DailyBoundary,

                    LastDailyGrossEarnings = jeepney.LastDailyGrossEarnings,
                    LastDailyBoundaryRemittance = jeepney.LastDailyBoundaryRemittance,

                    LastDailyDriverSurplus = jeepney.LastDailyDriverSurplus,
                    LastDailyBoundaryShortfall = jeepney.LastDailyBoundaryShortfall,

                    LastDailyBoundaryMet = jeepney.LastDailyBoundaryMet
                };

            if (driver != null)
            {
                vehicleSnapshot.Driver = new DriverStateSnapshot
                {
                    Name = driver.Name,

                    Trust = driver.Trust,
                    Fatigue = driver.Fatigue,

                    Agreement = driver.Agreement,

                    IsAvailable = driver.IsAvailable,
                    HasResigned = driver.HasResigned
                };
            }

            snapshot.Fleet.Add(vehicleSnapshot);
        }

        return snapshot;
    }


    private WeeklyReport GenerateWeeklyReport()
    {
        CampaignManager campaign = gameManager.CampaignManager;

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
            EndingCapital = session.Capital,
            Milestone = campaign.GetCurrentMilestone(),
            MilestoneTitle = campaign.GetMilestoneTitle(),
            MilestoneDescription = campaign.GetMilestoneDescription()
        };

        Debug.Log($"Weekly Report - Week {weeklyReport.WeekNumber}");
        Debug.Log($"Boundary Income: {weeklyReport.BoundaryIncome}");
        Debug.Log($"Maintenance Expenses: {weeklyReport.MaintenanceExpenses}");
        Debug.Log($"Event Income: {weeklyReport.EventIncome}");
        Debug.Log($"Event Expenses: {weeklyReport.EventExpenses}");
        Debug.Log($"Net Income: {weeklyReport.NetIncome}");
        Debug.Log($"Starting Capital: {weeklyReport.StartingCapital}");
        Debug.Log($"Ending Capital: {weeklyReport.EndingCapital}");
        Debug.Log($"[WeeklyReport] Week {weeklyReport.WeekNumber} | " + $"{weeklyReport.MilestoneTitle}\n" + weeklyReport.MilestoneDescription);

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

        float totalSimulationTime = dayDuration * numberOfDays;

        float approximateInterval = totalSimulationTime / (eventsTargetThisWeek + 1);

        float jitter = Random.Range(0.75f,1.25f);

        return approximateInterval * jitter;
        // return 1f;
    }

    // private void UpdateEventScheduler()
    // {
    //     if (!isRunning || isPaused || currentPhase != SimulationPhase.Operating)
    //         return;

    //     // Do not generate additional events if the active-event limit is reached.
    //     if (eventQueue == null || !eventQueue.HasCapacity)
    //         return;

    //     // Never generate events outside operating hours.
    //     if (dayTimer <= 0f)
    //         return;

    //     // PRIORITY 1: Guaranteed milestones and due follow-ups.
    //     if (eventManager.TryGetPriorityEvent(session.Fleet, currentDay, out GameEvent priorityEvent))
    //     {
    //         QueueScheduledEvent(priorityEvent);
    //         return;
    //     }

    //     // Ordinary event scheduling retains its existing limits.
    //     if (eventsScheduledThisWeek >= eventsTargetThisWeek)
    //         return;

    //     if (eventsScheduledToday >= dailyEventLimit)
    //         return;

    //     eventTimer -= Time.deltaTime * SimulationSpeed;

    //     if (eventTimer > 0f)
    //         return;

    //     TryScheduleEvent();
    // }

    // private void TryScheduleEvent()
    // {
    //     int difficulty = gameManager.CampaignManager.GetDifficultyLevel();

    //     if (eventManager.TryGetRegularEvent(
    //         session.Fleet,
    //         currentDay,
    //         difficulty,
    //         out GameEvent gameEvent))
    //     {
    //         QueueScheduledEvent(gameEvent);
    //     }
    //     else
    //     {
    //         // No eligible event. Retry without consuming an event slot.
    //         eventTimer = Mathf.Min(1.0f, dayDuration * 0.25f);
    //     }
    // }

    // private void QueueScheduledEvent(GameEvent gameEvent)
    // {
    //     if (gameEvent == null || eventQueue == null)
    //         return;

    //     if (!eventQueue.TryAdd(gameEvent))
    //         return;

    //     // All accepted events count toward existing weekly and daily targets.
    //     eventsScheduledThisWeek++;
    //     eventsScheduledToday++;

    //     eventTimer = GetNextEventDelay();

    //     simulationUI.AddTerminalMessage($"EVENT RECEIVED: {gameEvent.Title}");

    //     Debug.Log(
    //         $"[EventScheduler] Added '{gameEvent.Title}'. " +
    //         $"Active: {eventQueue.ActiveCount}/{SimulationEventQueue.MaximumActiveEvents} | " +
    //         $"Weekly: {eventsScheduledThisWeek}/{eventsTargetThisWeek} | " +
    //         $"Daily: {eventsScheduledToday}/{dailyEventLimit}"
    //     );
    // }

    // private void OnEventReady(GameEvent queuedEvent)
    // {
    //     if (queuedEvent == null)
    //         return;

    //     Jeepney target = queuedEvent.TargetJeepney;

    //     WeeklyEventRecord eventRecord = new WeeklyEventRecord
    //     {
    //         Day = currentDay,

    //         EventId = queuedEvent.Id,
    //         Category = queuedEvent.Category,
    //         Title = queuedEvent.Title,
    //         Description = queuedEvent.Description,

    //         TargetJeepneyId = target != null ? target.Id : "",
    //         TargetJeepneyName = target != null ? target.Name : "",

    //         TargetDriverName =
    //             target != null && target.AssignedDriver != null
    //                 ? target.AssignedDriver.Name
    //                 : ""
    //     };

    //     // Each event gets its own record.
    //     weeklyEventRecords.Add(eventRecord);
    //     eventRecords[queuedEvent] = eventRecord;

    //     // Show the new event without pausing the simulation.
    //     simulationUI.ShowEventNotification(queuedEvent);
    // }
    private int GetOutstandingEventCount()
    {
        int activeCount = eventQueue != null ? eventQueue.ActiveCount : 0;

        return activeCount + pendingEventPresentations.Count;
    }

    private bool HasTotalEventCapacity()
    {
        return GetOutstandingEventCount() < SimulationEventQueue.MaximumActiveEvents;
    }

    private bool CanPresentEventImmediately(GameEvent gameEvent)
    {
        if (gameEvent == null || eventQueue == null || !eventQueue.HasCapacity)
            return false;

        if (gameEvent.Urgency == EventUrgency.Urgent && eventQueue.ActiveUrgentCount >= MaximumActiveUrgentEvents)
            return false;

        return true;
    }

    private void TryPresentPendingEvents()
    {
        if (eventQueue == null)
            return;

        while (pendingEventPresentations.Count > 0)
        {
            GameEvent nextEvent = pendingEventPresentations.Peek();

            if (!CanPresentEventImmediately(nextEvent))
                break;

            pendingEventPresentations.Dequeue();

            if (!eventQueue.TryAdd(nextEvent))
            {
                pendingEventPresentations.Enqueue(nextEvent);
                break;
            }
        }
    }

    private bool CanAdvanceRegularEventTimer()
    {
        return !weekEndingPending &&
            HasTotalEventCapacity() &&
            eventsScheduledThisWeek < eventsTargetThisWeek &&
            eventsScheduledToday < dailyEventLimit;
    }

    private void TryScheduleEventsAtCurrentTime()
    {
        if (!isRunning || isPaused || currentPhase != SimulationPhase.Operating || weekEndingPending || dayTimer <= TimeStepEpsilon || !HasTotalEventCapacity())
            return;

        // Preserve the existing priority system.
        if (eventManager.TryGetPriorityEvent(session.Fleet, currentDay, out GameEvent priorityEvent))
        {
            QueueScheduledEvent(priorityEvent);
            return;
        }

        if (eventsScheduledThisWeek >= eventsTargetThisWeek || eventsScheduledToday >= dailyEventLimit)
            return;

        if (eventTimer <= TimeStepEpsilon)
            TryScheduleEvent();
    }

    private void TryScheduleEvent()
    {
        int difficulty = gameManager.CampaignManager.GetDifficultyLevel();

        if (eventManager.TryGetRegularEvent(session.Fleet, currentDay, difficulty, out GameEvent gameEvent))
        {
            QueueScheduledEvent(gameEvent);
        }
        else
        {
            // No eligible event. Retry without consuming an event slot.
            eventTimer = Mathf.Min(1.0f, dayDuration * 0.25f);
        }
    }

    private void QueueScheduledEvent(GameEvent gameEvent)
    {
        if (gameEvent == null || eventQueue == null || !HasTotalEventCapacity())
            return;

        eventsScheduledThisWeek++;
        eventsScheduledToday++;

        eventTimer = GetNextEventDelay();

        if (CanPresentEventImmediately(gameEvent))
        {
            eventQueue.TryAdd(gameEvent);
        }
        else
        {
            // The event is generated, but waits until an urgent slot is available.
            // Its response window has not started.
            pendingEventPresentations.Enqueue(gameEvent);

            simulationUI.AddTerminalMessage($"EVENT WAITING FOR DISPATCH CAPACITY: {gameEvent.Title}");
        }

        Debug.Log(
            $"[EventScheduler] Generated '{gameEvent.Title}'. " +
            $"Active: {eventQueue.ActiveCount}, " +
            $"Waiting: {pendingEventPresentations.Count}, " +
            $"Urgent: {eventQueue.ActiveUrgentCount}/{MaximumActiveUrgentEvents}, " +
            $"Weekly: {eventsScheduledThisWeek}/{eventsTargetThisWeek}, " +
            $"Daily: {eventsScheduledToday}/{dailyEventLimit}"
        );
    }

    private string GetCurrentClockTime()
    {
        if (dayDuration <= 0f)
            return "5:00 AM";

        float progress = 1f - (dayTimer / dayDuration);

        return OperatingCalendar.FormatClockTime(progress, SimulationSpeed);
    }

    private void OnEventReady(GameEvent queuedEvent)
    {
        if (queuedEvent == null)
            return;

        // Response windows begin only when the event becomes visible.
        queuedEvent.RemainingResponseMinutes = Mathf.Max(0f, queuedEvent.ResponseWindowMinutes);

        queuedEvent.ResponseWindowStarted = queuedEvent.HasResponseDeadline;

        Jeepney target = queuedEvent.TargetJeepney;

        WeeklyEventRecord eventRecord = new WeeklyEventRecord
        {
            Week = session.CurrentWeek,
            Day = currentDay,
            TriggerTime = GetCurrentClockTime(),

            EventId = queuedEvent.Id,
            Category = queuedEvent.Category,
            Urgency = queuedEvent.Urgency,
            Title = queuedEvent.Title,
            Description = queuedEvent.Description,
            ResponseWindowMinutes = queuedEvent.ResponseWindowMinutes,

            TargetJeepneyId = target != null ? target.Id : "",
            TargetJeepneyName = target != null ? target.Name : "",

            TargetDriverName =
                target != null && target.AssignedDriver != null
                    ? target.AssignedDriver.Name
                    : ""
        };

        queuedEvent.EventRecord = eventRecord;

        weeklyEventRecords.Add(eventRecord);
        eventRecords[queuedEvent] = eventRecord;

        simulationUI.ShowEventNotification(queuedEvent);

        Debug.Log(
            $"[Event] Presented '{queuedEvent.Id}' at " +
            $"{eventRecord.TriggerTime}. Urgency: {queuedEvent.Urgency}; " +
            (queuedEvent.HasResponseDeadline
                ? $"response window: {queuedEvent.ResponseWindowMinutes} operating minutes."
                : "no response deadline.")
        );
    }

    private float GetSecondsUntilNextResponseDeadline(float operatingMinutesPerSecond)
    {
        if (eventQueue == null || operatingMinutesPerSecond <= 0f)
            return float.MaxValue;

        float nextDeadlineSeconds = float.MaxValue;

        foreach (GameEvent gameEvent in eventQueue.ActiveEvents)
        {
            if (gameEvent == null || !gameEvent.ResponseWindowStarted || !gameEvent.HasResponseDeadline)
                continue;

            float remainingMinutes = Mathf.Max(0f, gameEvent.RemainingResponseMinutes);
            float secondsUntilDeadline = remainingMinutes / operatingMinutesPerSecond;
            nextDeadlineSeconds = Mathf.Min(nextDeadlineSeconds, secondsUntilDeadline);
        }

        return nextDeadlineSeconds;
    }

    private void ProcessExpiredResponseWindows()
    {
        if (eventQueue == null)
            return;

        List<GameEvent> expiredEvents = new List<GameEvent>();

        foreach (GameEvent gameEvent in eventQueue.ActiveEvents)
        {
            if (gameEvent != null &&
                gameEvent.ResponseWindowStarted &&
                gameEvent.HasResponseDeadline &&
                gameEvent.RemainingResponseMinutes <= TimeStepEpsilon)
            {
                expiredEvents.Add(gameEvent);
            }
        }

        foreach (GameEvent gameEvent in expiredEvents)
            ApplyTimeoutOutcome(gameEvent);
    }

    private void ApplyTimeoutOutcome(GameEvent gameEvent)
    {
        if (gameEvent == null || eventQueue == null || !eventQueue.Contains(gameEvent))
            return;

        if (!eventRecords.TryGetValue(gameEvent, out WeeklyEventRecord eventRecord))
        {
            Debug.LogError(
                $"[SimulationState] Missing event record for timed-out event '{gameEvent.Title}'."
            );

            return;
        }

        eventRecord.TimedOut = true;
        eventRecord.ResolutionWeek = session.CurrentWeek;
        eventRecord.ResolutionDay = currentDay;
        eventRecord.ResolutionTime = GetCurrentClockTime();

        eventRecord.TimeoutSummary = "The response window expired without a decision.";

        // Associate timeout consequences with this event's history.
        activeEventRecord = eventRecord;

        if (gameEvent.TimeoutConsequences != null)
        {
            foreach (EventConsequence consequence
                    in gameEvent.TimeoutConsequences)
            {
                if (consequence == null)
                    continue;

                ApplyConsequence(gameEvent, consequence);
            }
        }

        activeEventRecord = null;

        RecordChange(
            "EVENT",
            $"TIMEOUT: {gameEvent.Title}. The response window expired.",
            false
        );

        simulationUI.AddTerminalMessage(
            $"RESPONSE MISSED: {gameEvent.Title}"
        );

        eventQueue.Remove(gameEvent);
        eventRecords.Remove(gameEvent);

        simulationUI.RemoveEventNotification(gameEvent);

        TryPresentPendingEvents();

        simulationUI.Refresh();

        if (weekEndingPending)
            TryCompleteWeekEndIfReady();
    }

    private void AdvanceResponseWindows(float elapsedOperatingMinutes)
    {
        if (eventQueue == null || elapsedOperatingMinutes <= 0f)
            return;

        foreach (GameEvent gameEvent in eventQueue.ActiveEvents)
        {
            if (gameEvent == null ||
                !gameEvent.ResponseWindowStarted ||
                !gameEvent.HasResponseDeadline)
            {
                continue;
            }

            gameEvent.RemainingResponseMinutes = Mathf.Max(
                0f,
                gameEvent.RemainingResponseMinutes - elapsedOperatingMinutes
            );
        }
    }

    private float AdvanceSimulationSeconds(float requestedSimulationSeconds)
    {
        if (requestedSimulationSeconds <= 0f ||
            dayDuration <= 0f ||
            weekEndingPending)
        {
            return requestedSimulationSeconds;
        }

        float remainingSeconds = requestedSimulationSeconds;
        int iterationCount = 0;

        while (remainingSeconds > TimeStepEpsilon &&
            isRunning &&
            !isPaused &&
            currentPhase == SimulationPhase.Operating &&
            !weekEndingPending)
        {
            iterationCount++;

            if (iterationCount > 10000)
            {
                Debug.LogError(
                    "[SimulationState] Time advancement exceeded its safety limit. " +
                    "Remaining simulation time was not processed."
                );

                break;
            }

            TryPresentPendingEvents();
            ProcessExpiredResponseWindows();
            TryScheduleEventsAtCurrentTime();

            if (dayTimer <= TimeStepEpsilon)
            {
                CompleteCurrentDay();
                continue;
            }

            // Find the next point where something important happens.
            float stepSeconds = Mathf.Min(
                remainingSeconds,
                dayTimer
            );

            bool advanceEventTimer = CanAdvanceRegularEventTimer();

            if (advanceEventTimer)
            {
                stepSeconds = Mathf.Min(
                    stepSeconds,
                    Mathf.Max(0f, eventTimer)
                );
            }

            float operatingMinutesPerSecond =
                OperatingCalendar.OperatingMinutesPerDay / dayDuration;

            float secondsUntilDeadline =
                GetSecondsUntilNextResponseDeadline(
                    operatingMinutesPerSecond
                );

            if (secondsUntilDeadline <= TimeStepEpsilon)
            {
                ProcessExpiredResponseWindows();
                continue;
            }

            stepSeconds = Mathf.Min(
                stepSeconds,
                secondsUntilDeadline
            );

            if (stepSeconds <= TimeStepEpsilon)
            {
                ProcessExpiredResponseWindows();

                if (dayTimer <= TimeStepEpsilon)
                    CompleteCurrentDay();

                continue;
            }

            // Advance the operating clock.
            dayTimer = Mathf.Max(
                0f,
                dayTimer - stepSeconds
            );

            // Advance regular event scheduling.
            if (advanceEventTimer)
            {
                eventTimer = Mathf.Max(
                    0f,
                    eventTimer - stepSeconds
                );
            }

            // Convert elapsed simulation seconds into operating minutes.
            float elapsedOperatingMinutes =
                stepSeconds * operatingMinutesPerSecond;

            AdvanceResponseWindows(elapsedOperatingMinutes);

            remainingSeconds = Mathf.Max(
                0f,
                remainingSeconds - stepSeconds
            );

            // Handle timeouts before daily settlement if both occur together.
            ProcessExpiredResponseWindows();

            if (dayTimer <= TimeStepEpsilon)
                CompleteCurrentDay();
        }

        RefreshOperatingUI();

        return remainingSeconds;
    }

    private void ConsumePendingHandlingTime()
    {
        if (pendingHandlingMinutes <= 0f ||
            isPaused ||
            !isRunning ||
            currentPhase != SimulationPhase.Operating)
        {
            return;
        }

        float handlingMinutes = pendingHandlingMinutes;
        pendingHandlingMinutes = 0f;

        simulationUI.AddTerminalMessage(
            $"OPERATOR HANDLING TIME: {handlingMinutes:0.#} operating minute(s)."
        );

        // Convert handling minutes into the same simulation-time units used
        // by dayTimer. The current simulation speed does not multiply this cost.
        float handlingSimulationSeconds =
            handlingMinutes * dayDuration /
            OperatingCalendar.OperatingMinutesPerDay;

        float unprocessedSeconds = AdvanceSimulationSeconds(
            handlingSimulationSeconds
        );

        if (unprocessedSeconds > TimeStepEpsilon)
        {
            float afterHoursMinutes =
                unprocessedSeconds *
                OperatingCalendar.OperatingMinutesPerDay /
                dayDuration;

            simulationUI.AddTerminalMessage(
                $"AFTER-HOURS CLOSEOUT: {afterHoursMinutes:0.#} minute(s) " +
                "occurred after the operating week closed. Response windows " +
                "and the operating clock remain paused."
            );
        }
    }

    private void TryCompleteWeekEndIfReady()
    {
        if (!weekEndingPending || GetOutstandingEventCount() > 0)
            return;

        weekEndingPending = false;

        EnterWeekCompleteState();
    }

    private void EndSimulation()
    {
        isRunning = false;
        isPaused = true;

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

        // Evaluate campaign failure conditions before
        // capturing the final state of the week.
        gameManager.CampaignManager.CheckFailureConditions();

        // Generate the weekly report.
        WeeklyReport report = GenerateWeeklyReport();

        // Attach the historical snapshots.
        report.WeekStartState = weekStartSnapshot;

        report.WeekEndState = CaptureStateSnapshot(WeeklySnapshotMoment.WeekEndAfterSettlement, numberOfDays);

        // Preserve the existing weekly change log.
        report.ChangeLog.Clear();
        report.ChangeLog.AddRange(weeklyChanges);

        // Preserve your structured event history.
        report.EventHistory.Clear();
        report.EventHistory.AddRange(weeklyEventRecords);

        // Preserve cooperative settlement summary.
        if (!string.IsNullOrEmpty(cooperativeWeekResult.Summary))
        {
            report.Summary.Add(cooperativeWeekResult.Summary);
        }

        // Save the completed report.
        session.WeeklyReports.Add(report);

        gameManager.SwitchState(gameManager.SettlementState);

        Debug.Log(
            $"[Weekly Event History] " +
            $"Week {report.WeekNumber}: " +
            $"{report.EventHistory.Count} event(s)"
        );

        foreach (WeeklyEventRecord record in report.EventHistory)
        {
            Debug.Log(
                $"DAY {record.Day} | {record.Title}\n" +
                $"Target: {record.TargetJeepneyName}\n" +
                $"Choice: {record.ChoiceText}\n" +
                $"Summary: {record.ChoiceSummary}"
            );

            foreach (SimulationChange change in record.AppliedChanges)
            {
                Debug.Log(
                    $"  [{change.Category}] {change.Message}"
                );
            }
        }
    }

    public void ResetForNewCampaign()
    {
        // Stop and clear any remaining queued events.
        eventQueue?.Clear();

        // Reset EventManager's campaign-specific history.
        eventManager?.ResetForNewCampaign();

        // Clear active event state.
        selectedEvent = null;
        eventRecords.Clear();
        pendingEventPresentations.Clear();

        pendingHandlingMinutes = 0f;
        weekEndingPending = false;
        isManuallyPaused = false;

        // Stop simulation.
        isRunning = false;
        isPaused = false;

        // Reset daily progression.
        currentPhase = SimulationPhase.Operating;
        currentDay = 0;
        dayTimer = 0f;

        // Reset weekly financial tracking.
        weeklyIncome = 0;
        weeklyEventIncome = 0;
        weeklyEventExpenses = 0;

        weeklyReport = null;
        cooperativeWeekResult = null;
        weekStartSnapshot = null;
        weeklyChanges.Clear();
        pendingVehicleUnavailability.Clear();

        // Reset event scheduling.
        eventTimer = 0f;
        eventsScheduledThisWeek = 0;
        eventsTargetThisWeek = 0;
        eventsScheduledToday = 0;
        dailyEventLimit = 0;

        // Start each new campaign at normal speed.
        simulationSpeedIndex = 0;

        weeklyEventRecords.Clear();

        activeEventRecord = null;

        Debug.Log("[SimulationState] Campaign data reset.");
    }

    private int GetAbsoluteOperatingDay()
    {
        int daysPerWeek = Mathf.Max(1, numberOfDays);
        int week = Mathf.Max(1, session.CurrentWeek);
        int day = Mathf.Max(1, currentDay);

        return ((week - 1) * daysPerWeek) + day;
    }

    public void CycleSimulationSpeed()
    {
        simulationSpeedIndex = (simulationSpeedIndex + 1) % SimulationSpeedOptions.Length;

        float newSpeed = SimulationSpeed;

        if (simulationUI != null)
        {
            simulationUI.RefreshSpeedControl(newSpeed);

            simulationUI.AddTerminalMessage($"Simulation speed changed to {newSpeed:0.#}×.");
        }

        Debug.Log(
            $"[Simulation] Speed changed to {newSpeed:0.#}×."
        );
    }
}