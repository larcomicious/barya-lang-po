using System.Collections.Generic;
using UnityEngine;

public class EventManager
{
    private class EventCandidate
    {
        public Jeepney Jeepney;
        public string EventId;

        public EventTargetScope TargetScope = EventTargetScope.Vehicle;

        public string OccurrenceGroup;

        public float Weight;
    }
    // for event chains
    private sealed class PendingFollowUpEvent
    {
        public List<EventFollowUp> Alternatives =
            new List<EventFollowUp>();

        public string TargetJeepneyId;
        public int DueAbsoluteDay;
        public long Sequence;

        public string SourceEventId;
        public string SourceChoiceId;

        public int ChainDepth;
    }

    private readonly Dictionary<string, int> lastTriggeredDayByJeep = new();
    private readonly Dictionary<string, int> lastTriggeredDayByGlobalEvent = new();
    private readonly Dictionary<string, int> weeklyTriggerCounts = new();
    private readonly HashSet<string> triggeredGuaranteedEvents = new();
    private int currentWeek;

    private readonly List<EventDefinition> eventDefinitions = new();

    private GameSessionData session;
    private readonly EventContentCatalog eventContentCatalog;
    private bool eventCatalogReady;

    private readonly List<PendingFollowUpEvent> pendingFollowUps = new List<PendingFollowUpEvent>();
    private long nextFollowUpSequence;

    // runtime safeguard
    private const int MaxPendingFollowUpGroups = 100;
    private const int MaxFollowUpChainDepth = 12;
    private const int MaxFollowUpsPerChoice = 12;

    private const bool EnableEventChainDiagnostics = true;

    private void TraceEventChain(string message)
    {
        if (EnableEventChainDiagnostics)
        {
            Debug.Log($"[EventChain] {message}");
        }
    }
    
    public EventManager(GameSessionData gameSession)
    {
        session = gameSession;
        
        eventContentCatalog = EventContentCatalog.LoadFromResources();

        InitializeEventDefinitions();
    }

    public void SetSession(GameSessionData gameSession)
    {
        if (gameSession == null)
        {
            Debug.LogError(
                "[EventManager] Cannot attach a null game session."
            );
            return;
        }

        if (session == gameSession)
            return;

        // A different session represents a different game session.
        session = gameSession;

        currentWeek = 0;
        pendingFollowUps.Clear();
        nextFollowUpSequence = 0;

        lastTriggeredDayByJeep.Clear();
        lastTriggeredDayByGlobalEvent.Clear();
        weeklyTriggerCounts.Clear();

        Debug.Log(
            "[EventManager] Attached a new session. " +
            "Pending follow-ups and trigger history were reset."
        );
    }

    private void InitializeEventDefinitions()
    {
        eventDefinitions.Clear();
        eventCatalogReady = false;

        if (eventContentCatalog == null || !eventContentCatalog.IsValid)
        {
            Debug.LogError("[EventManager] Cannot initialize events. " + "The event catalog is missing or invalid.");
            return;
        }

        List<EventDefinition> loadedDefinitions = eventContentCatalog.GetSchedulingDefinitions();

        if (loadedDefinitions == null || loadedDefinitions.Count == 0)
        {
            Debug.LogError("[EventManager] The event catalog contains no schedules.");
            return;
        }

        foreach (EventDefinition definition in loadedDefinitions)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.EventId))
            {
                Debug.LogError("[EventManager] Invalid scheduling definition encountered.");
                eventDefinitions.Clear();
                return;
            }
        }

        eventDefinitions.AddRange(loadedDefinitions);
        eventCatalogReady = true;

        Debug.Log($"[EventManager] Successfully loaded " + $"{eventDefinitions.Count} catalog scheduling definitions.");
    }
    
    public void ResetForNewCampaign()
    {
        currentWeek = 0;

        pendingFollowUps.Clear();
        nextFollowUpSequence = 0;

        lastTriggeredDayByJeep.Clear();
        lastTriggeredDayByGlobalEvent.Clear();
        weeklyTriggerCounts.Clear();
        triggeredGuaranteedEvents.Clear();

        Debug.Log("[EventManager] Campaign data reset.");
    }
        
    public void BeginWeek(int week)
    {

        if (week == 1 && currentWeek > 0)
        {
            // The campaign has restarted. Do not carry old follow-ups
            // into the new run.
            pendingFollowUps.Clear();
            nextFollowUpSequence = 0;

            Debug.Log(
                "[EventManager] New campaign detected. " +
                "Cleared pending follow-ups."
            );
        }

        currentWeek = week;

        lastTriggeredDayByJeep.Clear();
        lastTriggeredDayByGlobalEvent.Clear();
        weeklyTriggerCounts.Clear();
        triggeredGuaranteedEvents.Clear();
    }

    private string GetGuaranteedEventKey(EventDefinition definition)
    {
        return $"{currentWeek}:content:{definition.EventId}";
    }

    private string GetContentEventKey(Jeepney jeepney, string occurrenceKey, EventTargetScope targetScope)
    {
        if (targetScope == EventTargetScope.Global)
            return $"{currentWeek}:GLOBAL:content:{occurrenceKey}";

        if (jeepney == null)
            return string.Empty;

        return $"{currentWeek}:{jeepney.Id}:content:{occurrenceKey}";
    }

    private void RecordTriggeredContentEvent(Jeepney jeepney, string eventId, int currentDay, EventTargetScope targetScope, string occurrenceGroup = null)
    {
        if (string.IsNullOrWhiteSpace(eventId))
            return;

        string occurrenceKey = !string.IsNullOrWhiteSpace(occurrenceGroup) ? occurrenceGroup : eventId;

        if (targetScope == EventTargetScope.Global)
        {
            lastTriggeredDayByGlobalEvent[eventId] = currentDay;
        }
        else
        {
            if (jeepney == null)
                return;

            lastTriggeredDayByJeep[jeepney.Id] = currentDay;
        }

        string key = GetContentEventKey(jeepney, occurrenceKey, targetScope);

        if (string.IsNullOrEmpty(key))
            return;

        if (weeklyTriggerCounts.ContainsKey(key))
            weeklyTriggerCounts[key]++;
        else
            weeklyTriggerCounts[key] = 1;
    }

    private string GetOccurrenceGroupForEventId(string eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId))
            return null;

        EventDefinition definition = eventDefinitions.Find(item => item != null && item.EventId == eventId);

        return definition != null
            ? definition.OccurrenceGroup
            : null;
    }

    private bool HasTriggeredToday(
        Jeepney jeepney,
        int currentDay)
    {
        if (jeepney == null)
            return true;

        if (lastTriggeredDayByJeep.TryGetValue(
                jeepney.Id,
                out int lastDay))
        {
            return lastDay == currentDay;
        }

        return false;
    }

    private bool HasTriggeredGuaranteedEvent(EventDefinition definition)
    {
        return triggeredGuaranteedEvents.Contains(
            GetGuaranteedEventKey(definition)
        );
    }

    // works across week boundaries
    public void ScheduleFollowUp(
        string eventId,
        Jeepney target,
        int delayDays,
        int currentDay,
        string sourceEventId,
        string sourceChoiceId,
        int sourceChainDepth = 0)
    {
        // Compatibility wrapper for existing callers.
        ScheduleFollowUps(
            new List<EventFollowUp>
            {
                new EventFollowUp
                {
                    EventId = eventId,
                    Conditions = new List<EventTriggerCondition>()
                }
            },
            target,
            delayDays,
            currentDay,
            sourceEventId,
            sourceChoiceId,
            sourceChainDepth
        );
    }

    public void ScheduleFollowUps(
        List<EventFollowUp> alternatives,
        Jeepney target,
        int delayDays,
        int currentDay,
        string sourceEventId,
        string sourceChoiceId,
        int sourceChainDepth = 0)
    {
        if (alternatives == null || alternatives.Count == 0)
            return;

        if (alternatives.Count > MaxFollowUpsPerChoice)
        {
            Debug.LogError(
                $"[EventChain] Choice '{sourceChoiceId}' has " +
                $"{alternatives.Count} alternatives. The maximum is " +
                $"{MaxFollowUpsPerChoice}. Nothing was scheduled."
            );

            return;
        }

        if (pendingFollowUps.Count >= MaxPendingFollowUpGroups)
        {
            Debug.LogError(
                $"[EventChain] Pending follow-up limit of " +
                $"{MaxPendingFollowUpGroups} reached. " +
                $"Could not schedule '{sourceEventId}' / '{sourceChoiceId}'."
            );

            return;
        }

        int nextChainDepth = sourceChainDepth + 1;

        if (nextChainDepth > MaxFollowUpChainDepth)
        {
            Debug.LogError(
                $"[EventChain] Follow-up depth limit of " +
                $"{MaxFollowUpChainDepth} reached for " +
                $"'{sourceEventId}' / '{sourceChoiceId}'."
            );

            return;
        }

        if (eventContentCatalog == null)
        {
            Debug.LogError(
                "Cannot schedule follow-ups because the event catalog is missing."
            );
            return;
        }

        int safeDelay = Mathf.Max(1, delayDays);

        int dueAbsoluteDay =
            GetAbsoluteDay(currentWeek, currentDay) + safeDelay;

        string targetId = target != null ? target.Id : string.Empty;

        List<EventFollowUp> alternativesCopy = new List<EventFollowUp>();

        for (int i = 0; i < alternatives.Count; i++)
        {
            EventFollowUp alternative = alternatives[i];

            if (alternative == null ||
                string.IsNullOrWhiteSpace(alternative.EventId))
            {
                Debug.LogError(
                    $"Choice '{sourceChoiceId}' contains an invalid follow-up."
                );
                return;
            }

            if (!eventContentCatalog.HasEnabledContentForId(
                    alternative.EventId))
            {
                Debug.LogError(
                    $"Cannot schedule follow-up '{alternative.EventId}'. " +
                    "Its content is missing or disabled."
                );
                return;
            }

            List<EventTriggerCondition> conditions =
                new List<EventTriggerCondition>();

            if (alternative.Conditions != null)
            {
                foreach (EventTriggerCondition condition in alternative.Conditions)
                {
                    if (condition == null)
                        continue;
                    
                    if (target == null && !IsCampaignLevelConditionProperty(condition.Property))
                    {
                        Debug.LogError(
                            $"Global event '{sourceEventId}' cannot schedule a " +
                            $"global follow-up using vehicle-specific condition " +
                            $"'{condition.Property}'."
                        );

                        return;
                    }

                    conditions.Add(new EventTriggerCondition
                    {
                        Property = condition.Property,
                        Operator = condition.Operator,
                        Value = condition.Value
                    });
                }
            }

            // An unconditional branch is a fallback, so it must be last.
            if (conditions.Count == 0 && i != alternatives.Count - 1)
            {
                Debug.LogError(
                    $"Choice '{sourceChoiceId}' has an unconditional " +
                    "follow-up before the end of its branch list."
                );
                return;
            }

            alternativesCopy.Add(new EventFollowUp
            {
                EventId = alternative.EventId,
                Conditions = conditions
            });
        }

        // Avoid scheduling the same choice's branch group twice.
        foreach (PendingFollowUpEvent pending in pendingFollowUps)
        {
            if (pending.DueAbsoluteDay == dueAbsoluteDay &&
                pending.TargetJeepneyId == targetId &&
                pending.SourceEventId == sourceEventId &&
                pending.SourceChoiceId == sourceChoiceId)
            {
                Debug.LogWarning(
                    $"Follow-up branches for '{sourceEventId}' / " +
                    $"'{sourceChoiceId}' are already scheduled."
                );
                return;
            }
        }

        PendingFollowUpEvent group = new PendingFollowUpEvent
        {
            Alternatives = alternativesCopy,
            TargetJeepneyId = targetId,
            DueAbsoluteDay = dueAbsoluteDay,
            Sequence = nextFollowUpSequence++,
            SourceEventId = sourceEventId,
            SourceChoiceId = sourceChoiceId,
            ChainDepth = nextChainDepth,
        };

        pendingFollowUps.Add(group);

        Debug.Log(
            $"Scheduled {alternativesCopy.Count} follow-up branch(es) " +
            $"for '{sourceEventId}', choice '{sourceChoiceId}', " +
            $"due on absolute day {dueAbsoluteDay}."
        );
    }
    
    private int GetAbsoluteDay(int week, int day)
    {
        int daysPerWeek =
            session != null && session.NumberOfDays > 0
                ? session.NumberOfDays
                : 7;

        return
            Mathf.Max(0, week - 1) * daysPerWeek +
            Mathf.Max(1, day);
    }

    private void RecordGuaranteedEvent(EventDefinition definition)
    {
        triggeredGuaranteedEvents.Add(
            GetGuaranteedEventKey(definition)
        );
    }

    private bool CanTriggerContentEvent(Jeepney jeepney, EventDefinition definition, int currentDay) // for jeepney targeted events
    {
        if (jeepney == null || definition == null)
            return false;
        
        if (definition.TargetScope != EventTargetScope.Vehicle)
            return false;

        if (string.IsNullOrWhiteSpace(definition.EventId))
            return false;

        if (eventContentCatalog == null || !eventContentCatalog.HasEnabledContentForId(definition.EventId))
            return false;

        if (!IsDefinitionEligible(definition))
            return false;

        if (session.IsFleetSuspended)
            return false;

        if (!jeepney.CanOperateToday)
            return false;

        if (jeepney.IsTemporarilyUnavailable)
            return false;

        if (jeepney.AssignedDriver == null || jeepney.AssignedDriver.HasResigned)
            return false;

        if (HasTriggeredToday(jeepney, currentDay))
            return false;

        string occurrenceKey = !string.IsNullOrWhiteSpace(definition.OccurrenceGroup) ? definition.OccurrenceGroup : definition.EventId;

        string key = GetContentEventKey(jeepney, occurrenceKey, EventTargetScope.Vehicle);

        int occurrences = weeklyTriggerCounts.TryGetValue(key, out int count) ? count : 0;

        if (occurrences >= definition.MaximumOccurrencesPerWeek)
            return false;

        return AreTriggerConditionsSatisfied(definition, jeepney);
    }

    private bool CanTriggerGlobalContentEvent(
        EventDefinition definition,
        int currentDay)
    {
        if (definition == null)
            return false;

        if (definition.TargetScope != EventTargetScope.Global)
            return false;

        if (string.IsNullOrWhiteSpace(definition.EventId))
            return false;

        if (eventContentCatalog == null ||
            !eventContentCatalog.HasEnabledContentForId(definition.EventId))
        {
            return false;
        }

        if (!IsDefinitionEligible(definition))
            return false;

        // Prevent the same global event from occurring more than once
        // on the same operating day.
        if (lastTriggeredDayByGlobalEvent.TryGetValue(
                definition.EventId,
                out int lastDay) &&
            lastDay == currentDay)
        {
            return false;
        }

        string occurrenceKey = !string.IsNullOrWhiteSpace(definition.OccurrenceGroup) ? definition.OccurrenceGroup : definition.EventId;

        string key = GetContentEventKey(null, occurrenceKey, EventTargetScope.Global);

        int occurrences = weeklyTriggerCounts.TryGetValue(key, out int count) ? count : 0;

        if (occurrences >= definition.MaximumOccurrencesPerWeek)
            return false;

        return AreTriggerConditionsSatisfied(definition.TriggerConditions, null);
    }

    private bool AreTriggerConditionsSatisfied(
        EventDefinition definition,
        Jeepney jeepney)
    {
        if (definition == null)
            return false;

        return AreTriggerConditionsSatisfied(
            definition.TriggerConditions,
            jeepney
        );
    }

    private bool AreTriggerConditionsSatisfied(
        List<EventTriggerCondition> conditions,
        Jeepney jeepney,
        string diagnosticContext = null)
    {
        if (conditions == null || conditions.Count == 0)
            return true;

        foreach (EventTriggerCondition condition in conditions)
        {
            if (condition == null)
                return false;

            if (!TryGetNumericValue(
                    condition.Property,
                    jeepney,
                    out float actualValue))
            {
                if (EnableEventChainDiagnostics && !string.IsNullOrWhiteSpace(diagnosticContext))
                {
                    Debug.LogWarning(
                        $"[EventChain] Could not retrieve condition property " +
                        $"'{condition.Property}' for {diagnosticContext}."
                    );
                }

                return false;
            }

            if (!System.Enum.TryParse<EventConditionOperator>(
                    condition.Operator,
                    true,
                    out EventConditionOperator comparison))
            {
                return false;
            }

            bool satisfied;

            switch (comparison)
            {
                case EventConditionOperator.GreaterThan:
                    satisfied = actualValue > condition.Value;
                    break;

                case EventConditionOperator.GreaterThanOrEqual:
                    satisfied = actualValue >= condition.Value;
                    break;

                case EventConditionOperator.LessThan:
                    satisfied = actualValue < condition.Value;
                    break;

                case EventConditionOperator.LessThanOrEqual:
                    satisfied = actualValue <= condition.Value;
                    break;

                case EventConditionOperator.Equal:
                    satisfied = Mathf.Approximately(
                        actualValue,
                        condition.Value
                    );
                    break;

                case EventConditionOperator.NotEqual:
                    satisfied = !Mathf.Approximately(
                        actualValue,
                        condition.Value
                    );
                    break;

                default:
                    if (EnableEventChainDiagnostics && !string.IsNullOrWhiteSpace(diagnosticContext))
                    {
                        Debug.LogWarning(
                            $"[EventChain] Cannot evaluate condition " +
                            $"'{condition.Property}' for {diagnosticContext}."
                        );
                    }

                    return false;
            }

            // Conditions are ANDed: every condition must pass.
            if (!satisfied)
            {
                if (EnableEventChainDiagnostics && !string.IsNullOrWhiteSpace(diagnosticContext))
                {
                    Debug.Log(
                        $"[EventChain] Branch condition failed for " +
                        $"{diagnosticContext}: {condition.Property} " +
                        $"{condition.Operator} {condition.Value}; " +
                        $"actual value: {actualValue}."
                    );
                }

                return false;
            }   
        }

        if (EnableEventChainDiagnostics && !string.IsNullOrWhiteSpace(diagnosticContext))
        {
            Debug.Log(
                $"[EventChain] All branch conditions passed for " +
                $"{diagnosticContext}."
            );
        }

        return true;
    }

    private bool TryGetNumericValue(
        string property,
        Jeepney jeepney,
        out float value)
    {
        value = 0f;

        switch (property)
        {
            case "DriverFatigue":
                if (jeepney?.AssignedDriver == null)
                    return false;

                value = jeepney.AssignedDriver.Fatigue;
                return true;

            case "DriverTrust":
                if (jeepney?.AssignedDriver == null)
                    return false;

                value = jeepney.AssignedDriver.Trust;
                return true;

            case "VehicleCondition":
                if (jeepney == null)
                    return false;

                value = jeepney.ConditionValue;
                return true;

            case "DriverPresent":
                if (jeepney == null)
                    return false;

                value = jeepney.AssignedDriver != null ? 1f : 0f;
                return true;

            case "DriverResigned":
                if (jeepney == null)
                    return false;

                value = jeepney.AssignedDriver != null && jeepney.AssignedDriver.HasResigned ? 1f : 0f;
                return true;

            case "DriverAvailable":
                if (jeepney == null)
                    return false;

                value = jeepney.AssignedDriver != null && jeepney.AssignedDriver.IsAvailable && !jeepney.AssignedDriver.HasResigned ? 1f : 0f;
                return true;

            case "VehiclePermanentlyLost":
                if (jeepney == null)
                    return false;

                value = jeepney.IsPermanentlyLost ? 1f : 0f;
                return true;

            case "VehicleTemporarilyUnavailable":
                if (jeepney == null)
                    return false;

                value = jeepney.IsTemporarilyUnavailable ? 1f : 0f;
                return true;

            case "RegulatoryPressure":
                value = session.RegulatoryPressure;
                return true;

            case "ModernizationReadiness":
                value = session.ModernizationReadiness;
                return true;

            case "Capital":
                value = session.Capital;
                return true;

            case "CurrentWeek":
                value = session.CurrentWeek;
                return true;
            
            case "FleetSuspensionDaysRemaining":
                if (session == null)
                    return false;

                value = session.FleetSuspensionDaysRemaining;
                return true;
            case "AverageDriverTrust":
                if (session == null || session.Fleet == null)
                    return false;

                int totalTrust = 0;
                int driverCount = 0;

                foreach (Jeepney unit in session.Fleet)
                {
                    if (unit == null || unit.AssignedDriver == null || unit.AssignedDriver.HasResigned)
                        continue;

                    totalTrust += unit.AssignedDriver.Trust;
                    driverCount++;
                }

                value = driverCount > 0 ? (float)totalTrust / driverCount : 0f;
                return true;

            default:
                return false;
        }
    }

    private bool IsDefinitionEligible(EventDefinition definition)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.EventId) || 
            eventContentCatalog == null || !eventContentCatalog.HasEnabledContentForId(definition.EventId))
            return false;

        if (session.CurrentWeek < definition.MinimumWeek || session.CurrentWeek > definition.MaximumWeek)
            return false;

        if (session.RegulatoryPressure < definition.MinimumRegulatoryPressure || session.RegulatoryPressure > definition.MaximumRegulatoryPressure)
            return false;

        if (definition.IndependentOnly && session.ConsolidationStatus != ConsolidationStatus.Independent)
            return false;

        if (definition.CooperativeOnly && session.ConsolidationStatus != ConsolidationStatus.CooperativeMember)
            return false;

        return true;
    }

    private static bool IsCampaignLevelConditionProperty(string property)
    {
        switch (property)
        {
            case "RegulatoryPressure":
            case "ModernizationReadiness":
            case "Capital":
            case "CurrentWeek":
            case "FleetSuspensionDaysRemaining":
            case "AverageDriverTrust":
                return true;

            default:
                return false;
        }
    }

    private MaintenanceTier GetMaintenanceTier(Jeepney jeepney)
    {
        JeepneyPlan plan = session.CurrentPlan?.GetPlanForJeepney(jeepney.Id);

        return plan != null
            ? plan.MaintenanceTier
            : jeepney.MaintenanceTier;
    }

    private float GetMaintenanceWeightMultiplier(Jeepney jeepney)
    {
        switch (GetMaintenanceTier(jeepney))
        {
            case MaintenanceTier.Minimal:
                return 2.5f;

            case MaintenanceTier.Basic:
                return 1.75f;

            case MaintenanceTier.Standard:
                return 1f;

            case MaintenanceTier.Preventative:
                return 0.5f;

            default:
                return 1f;
        }
    }

    private float GetWeight(EventDefinition definition, Jeepney jeepney)
    {
        float weight = definition.BaseWeight;

        if (definition.Category == EventCategory.Regulatory)
        {
            float pressureFactor =
                Mathf.Lerp(
                    1f,
                    3f,
                    session.RegulatoryPressure / 100f
                );

            weight *= pressureFactor;
        }

        if (definition.Category == EventCategory.Mechanical && jeepney != null)
        {
            weight *= GetMaintenanceWeightMultiplier(jeepney);
        }

        return weight;
    }

    private float GetConfiguredWeightMultiplier(
        EventDefinition definition,
        Jeepney jeepney)
    {
        if (string.IsNullOrWhiteSpace(definition.WeightProperty))
            return 1f;

        if (!TryGetNumericValue(
                definition.WeightProperty,
                jeepney,
                out float value))
        {
            return 1f;
        }

        float normalized = Mathf.InverseLerp(
            definition.WeightMinimumValue,
            definition.WeightMaximumValue,
            value
        );

        return Mathf.Lerp(
            definition.WeightAtMinimum,
            definition.WeightAtMaximum,
            normalized
        );
    }

    // approx:
    // Pressure 0
    // → normal regulatory weight
    // Pressure 50
    // → ~2× regulatory weight
    // Pressure 100
    // → ~3× regulatory weight

    //     Independent
    //     ↓
    // Regulatory Pressure rises
    //     ↓
    // Regulatory events become more likely
    //     ↓
    // Regulatory events can further increase pressure
    //     ↓
    // More enforcement pressure

    // Cooperative
    //     ↓
    // Lower regulatory pressure growth
    //     ↓
    // Lower regulatory event weighting
    //     ↓
    // More access to modernization-related events

    public bool TryGetEvent(
        List<Jeepney> fleet,
        int currentDay,
        int difficultyLevel,
        out GameEvent gameEvent)
    {
        if (TryGetPriorityEvent(fleet, currentDay, out gameEvent))
            return true;

        return TryGetRegularEvent(
            fleet,
            currentDay,
            difficultyLevel,
            out gameEvent
        );
    }

    public bool TryGetPriorityEvent(List<Jeepney> fleet,
        int currentDay,
        out GameEvent gameEvent)
    {
        if (!eventCatalogReady)
        {
            gameEvent = null;
            return false;
        }
        gameEvent = null;

        // Priority 1: Guaranteed milestones.
        if (TryGetGuaranteedEvent(fleet, currentDay, out gameEvent))
        {
            Debug.Log($"[EventManager] Guaranteed event triggered: " + $"{gameEvent.Id}");

            return true;
        }

        // Priority 2: Due event-chain follow-ups.
        if (TryGetDueFollowUpEvent(fleet, currentDay, out gameEvent))
        {
            Debug.Log($"[EventManager] Follow-up event triggered: " + $"{gameEvent.Id}");

            return true;
        }

        return false;
    }

    public bool TryGetRegularEvent(List<Jeepney> fleet, int currentDay, int difficultyLevel, out GameEvent gameEvent)
    {
        gameEvent = null;

        if (!eventCatalogReady)
            return false;

        Debug.Log($"[EventManager] Getting catalog event for day " + $"{currentDay}, difficulty {difficultyLevel}.");

        List<EventCandidate> candidates = new List<EventCandidate>();

        foreach (EventDefinition definition in eventDefinitions)
        {
            if (definition.Guaranteed)
                continue;

            if (!IsDefinitionEligible(definition))
                continue;

            // GLOBAL EVENTS
            if (definition.TargetScope == EventTargetScope.Global)
            {
                if (!CanTriggerGlobalContentEvent(definition, currentDay))
                    continue;

                float globalWeight = GetWeight(definition, null) * GetConfiguredWeightMultiplier(definition, null);

                if (globalWeight <= 0f)
                    continue;

                candidates.Add(new EventCandidate
                {
                    Jeepney = null,
                    EventId = definition.EventId,
                    TargetScope = EventTargetScope.Global,
                    OccurrenceGroup = definition.OccurrenceGroup,
                    Weight = globalWeight
                });

                continue;
            }

            // VEHICLE-TARGETED EVENTS
            if (fleet == null)
                continue;

            foreach (Jeepney target in fleet)
            {
                if (!CanTriggerContentEvent(target, definition, currentDay))
                    continue;

                float weight = GetWeight(definition, target) * GetConfiguredWeightMultiplier(definition, target);

                if (weight <= 0f)
                    continue;

                candidates.Add(new EventCandidate
                {
                    Jeepney = target,
                    EventId = definition.EventId,
                    TargetScope = EventTargetScope.Vehicle,
                    OccurrenceGroup = definition.OccurrenceGroup,
                    Weight = weight
                });
            }
        }

        if (candidates.Count == 0)
        {
            Debug.Log($"[EventManager] No eligible catalog events on day {currentDay}.");

            return false;
        }

        EventCandidate selected = SelectWeightedCandidate(candidates);

        if (selected == null)
            return false;

        if (!eventContentCatalog.TryCreateEventById(selected.EventId, selected.Jeepney, out gameEvent))
        {
            Debug.LogError($"[EventManager] Could not create selected event " + $"'{selected.EventId}'.");

            gameEvent = null;
            return false;
        }

        RecordTriggeredContentEvent(
            selected.Jeepney,
            selected.EventId,
            currentDay,
            selected.TargetScope,
            selected.OccurrenceGroup
        );

        Debug.Log($"[EventManager] Created catalog event: " + $"{selected.EventId}.");

        return true;
    }

    private EventCandidate SelectWeightedCandidate(List<EventCandidate> candidates)
    {
        EventCandidate strongestCandidate = null;
        float strongestWeight = 0f;
        float secondStrongestWeight = 0f;

        foreach (EventCandidate candidate in candidates)
        {
            float weight = Mathf.Max(0f, candidate.Weight);

            if (weight > strongestWeight)
            {
                secondStrongestWeight = strongestWeight;
                strongestWeight = weight;
                strongestCandidate = candidate;
            }
            else if (weight > secondStrongestWeight)
            {
                secondStrongestWeight = weight;
            }
        }

        if (strongestCandidate == null || strongestWeight <= 0f)
            return null;

        if (secondStrongestWeight > 0f &&
            strongestWeight >= secondStrongestWeight * 10f)
        {
            return strongestCandidate;
        }

        float totalWeight = 0f;

        foreach (EventCandidate candidate in candidates)
        {
            totalWeight += Mathf.Max(0f, candidate.Weight);
        }

        float roll = Random.value * totalWeight;

        foreach (EventCandidate candidate in candidates)
        {
            roll -= Mathf.Max(0f, candidate.Weight);

            if (roll <= 0f)
                return candidate;
        }

        return strongestCandidate;
    }

    private bool TryGetGuaranteedEvent(List<Jeepney> fleet, int currentDay, out GameEvent gameEvent)
    {
        gameEvent = null;

        if (!eventCatalogReady)
            return false;

        foreach (EventDefinition definition in eventDefinitions)
        {
            if (!definition.Guaranteed)
                continue;

            if (!IsDefinitionEligible(definition))
                continue;

            if (HasTriggeredGuaranteedEvent(definition))
                continue;

            Jeepney targetJeepney = null;

            if (definition.TargetScope == EventTargetScope.Vehicle)
            {
                if (fleet == null)
                    continue;

                foreach (Jeepney jeepney in fleet)
                {
                    if (jeepney == null || !jeepney.CanOperateToday)
                        continue;

                    targetJeepney = jeepney;
                    break;
                }

                if (targetJeepney == null)
                    continue;
            }

            if (!AreTriggerConditionsSatisfied(definition, targetJeepney))
                continue;

            if (!eventContentCatalog.TryCreateEventById(
                    definition.EventId,
                    targetJeepney,
                    out gameEvent))
            {
                gameEvent = null;

                Debug.LogWarning($"[EventManager] Could not create guaranteed event " + $"'{definition.EventId}'.");

                continue;
            }

            RecordGuaranteedEvent(definition);

            Debug.Log($"[EventManager] Guaranteed event triggered: " + $"{definition.EventId}.");

            return true;
        }

        return false;
    }

    private bool TryGetDueFollowUpEvent(
        List<Jeepney> fleet,
        int currentDay,
        out GameEvent gameEvent)
    {
        gameEvent = null;

        int todayAbsoluteDay = GetAbsoluteDay(currentWeek, currentDay);

        while (true)
        {
            int dueIndex = -1;

            // Select the earliest due group. Preserve insertion order when
            // multiple groups have the same due date.
            for (int i = 0; i < pendingFollowUps.Count; i++)
            {
                PendingFollowUpEvent candidate = pendingFollowUps[i];

                if (candidate.DueAbsoluteDay > todayAbsoluteDay)
                    continue;

                if (dueIndex < 0)
                {
                    dueIndex = i;
                    continue;
                }

                PendingFollowUpEvent current =
                    pendingFollowUps[dueIndex];

                if (candidate.DueAbsoluteDay < current.DueAbsoluteDay ||
                    (candidate.DueAbsoluteDay == current.DueAbsoluteDay &&
                    candidate.Sequence < current.Sequence))
                {
                    dueIndex = i;
                }
            }

            if (dueIndex < 0)
                return false;

            PendingFollowUpEvent due = pendingFollowUps[dueIndex];

            // A branch group is resolved once. It must never produce multiple
            // follow-up events from the same original choice.
            pendingFollowUps.RemoveAt(dueIndex);

            Jeepney target = null;

            if (!string.IsNullOrWhiteSpace(due.TargetJeepneyId))
            {
                if (fleet != null)
                {
                    foreach (Jeepney jeepney in fleet)
                    {
                        if (jeepney != null &&
                            jeepney.Id == due.TargetJeepneyId)
                        {
                            target = jeepney;
                            break;
                        }
                    }
                }

                if (target == null)
                {
                    Debug.LogWarning(
                        $"Discarding follow-up branch group from " +
                        $"'{due.SourceEventId}'. Target jeepney " +
                        $"'{due.TargetJeepneyId}' could not be found."
                    );

                    continue;
                }
            }

            string targetName = target != null ? target.Name : "GLOBAL OPERATION";
            string driverName = target != null && target.AssignedDriver != null ? target.AssignedDriver.Name : "No assigned driver";

            TraceEventChain(
                $"Resolving follow-up for {targetName}. " +
                $"Driver: {driverName} | " +
                $"Driver Resigned: " +
                $"{target != null && target.AssignedDriver != null && target.AssignedDriver.HasResigned} | " +
                $"Vehicle Lost: " +
                $"{target != null && target.IsPermanentlyLost} | " +
                $"Temporarily Unavailable: " +
                $"{target != null && target.IsTemporarilyUnavailable}"
            );

            EventFollowUp selectedFollowUp = null;

            foreach (EventFollowUp alternative in due.Alternatives)
            {
                if (alternative == null)
                    continue;

                string context =
                    $"source '{due.SourceEventId}', " +
                    $"choice '{due.SourceChoiceId}', " +
                    $"candidate '{alternative.EventId}'";

                if (!AreTriggerConditionsSatisfied(alternative.Conditions, target, context))
                    continue;

                TraceEventChain(
                    $"Selected branch '{alternative.EventId}' " +
                    $"from {context}."
                );

                selectedFollowUp = alternative;
                break;
            }

            if (selectedFollowUp == null)
            {
                Debug.LogWarning(
                    $"No follow-up branch matched for source event " +
                    $"'{due.SourceEventId}', choice '{due.SourceChoiceId}'. " +
                    "The branch group was discarded."
                );

                continue;
            }

            if (!eventContentCatalog.TryCreateEventById(
                    selectedFollowUp.EventId,
                    target,
                    out gameEvent))
            {
                Debug.LogWarning(
                    $"Could not create due follow-up " +
                    $"'{selectedFollowUp.EventId}'."
                );

                gameEvent = null;
                continue;
            }

            gameEvent.ChainDepth = due.ChainDepth;

            TraceEventChain(
                $"Created '{selectedFollowUp.EventId}' at depth " +
                $"{gameEvent.ChainDepth}. Source: '{due.SourceEventId}', " +
                $"choice: '{due.SourceChoiceId}'."
            );

            RecordTriggeredContentEvent(
                target,
                selectedFollowUp.EventId,
                currentDay,
                target == null ? EventTargetScope.Global : EventTargetScope.Vehicle,
                GetOccurrenceGroupForEventId(selectedFollowUp.EventId)
            );

            Debug.Log(
                $"Follow-up '{selectedFollowUp.EventId}' selected from " +
                $"'{due.SourceEventId}', choice '{due.SourceChoiceId}'."
            );

            return true;
        }
    }
}

public class EventDefinition
{
    public string EventId;
    public string OccurrenceGroup;

    public EventCategory Category;
    public EventTargetScope TargetScope = EventTargetScope.Vehicle;

    public int MinimumWeek;
    public int MaximumWeek;

    public int MinimumRegulatoryPressure = 0;
    public int MaximumRegulatoryPressure = 100;

    public bool IndependentOnly;
    public bool CooperativeOnly;
    public bool Guaranteed;

    public int MaximumOccurrencesPerWeek;
    public float BaseWeight;

    public List<EventTriggerCondition> TriggerConditions = new List<EventTriggerCondition>();

    public string WeightProperty;
    public float WeightMinimumValue;
    public float WeightMaximumValue = 100f;
    public float WeightAtMinimum = 1f;
    public float WeightAtMaximum = 1f;
}