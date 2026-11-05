using System.Collections.Generic;
using UnityEngine;

public class EventManager
{
    private class EventCandidate
    {
        public Jeepney Jeepney;
        public GameEventType Type;
        public string EventId;

        public EventTargetScope TargetScope = EventTargetScope.Vehicle;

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

        List<EventDefinition> loadedDefinitions =
            eventContentCatalog.GetSchedulingDefinitions();

        if (loadedDefinitions.Count > 0)
        {
            eventDefinitions.AddRange(loadedDefinitions);

            Debug.Log(
                $"EventManager loaded {eventDefinitions.Count} " +
                "data-driven scheduling definitions."
            );

            return;
        }

        Debug.LogWarning(
            "No event scheduling definitions were loaded. " +
            "Using the fallback definitions in EventManager."
        );

        InitializeFallbackEventDefinitions();
    }

    private void InitializeFallbackEventDefinitions()
    {
        eventDefinitions.Clear();

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.Drowsiness,
            Category = EventCategory.Driver,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 1f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.Mechanical,
            Category = EventCategory.Mechanical,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 2,

            BaseWeight = 1f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.LTFRBCheckpoint,
            Category = EventCategory.Regulatory,

            MinimumWeek = 2,
            MaximumWeek = 6,

            MinimumRegulatoryPressure = 10,

            // IndependentOnly = true,

            MaximumOccurrencesPerWeek = 2,

            BaseWeight = 1.5f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.DriverRequest,
            Category = EventCategory.Driver,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 3,

            BaseWeight = 1f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.DriverConcern,
            Category = EventCategory.Driver,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 3,

            BaseWeight = 0.8f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.DriverAttrition,
            Category = EventCategory.Driver,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 3,

            BaseWeight = 0.9f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.EngineRoughness,
            Category = EventCategory.Mechanical,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0.8f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.BrakeConcern,
            Category = EventCategory.Mechanical,

            MinimumWeek = 2,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0.6f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.RegulatoryInspection,
            Category = EventCategory.Regulatory,

            MinimumWeek = 2,
            MaximumWeek = 6,

            MinimumRegulatoryPressure = 25,

            // IndependentOnly = true,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 1.1f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.EnforcementWarning,
            Category = EventCategory.Regulatory,

            MinimumWeek = 3,
            MaximumWeek = 6,

            MinimumRegulatoryPressure = 45,

            IndependentOnly = true,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0.8f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.PassengerComplaint,
            Category = EventCategory.Operational,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0.7f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.TrafficDisruption,
            Category = EventCategory.Operational,

            MinimumWeek = 1,
            MaximumWeek = 6,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0.9f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.CooperativeMeeting,
            Category = EventCategory.Cooperative,

            MinimumWeek = 3,
            MaximumWeek = 6,

            CooperativeOnly = true,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 1f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.CooperativeDispatchUpdate,
            Category = EventCategory.Cooperative,

            MinimumWeek = 4,
            MaximumWeek = 6,

            CooperativeOnly = true,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0.8f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.ModernizationNotice,
            Category = EventCategory.Milestone,

            MinimumWeek = 2,
            MaximumWeek = 2,

            Guaranteed = true,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0f
        }
        );

        eventDefinitions.Add(new EventDefinition
        {
            Type = GameEventType.ConsolidationFollowUp,
            Category = EventCategory.Milestone,

            MinimumWeek = 3,
            MaximumWeek = 3,

            Guaranteed = true,

            MaximumOccurrencesPerWeek = 1,

            BaseWeight = 0f
        }
        );
        // eventDefinitions.Add(
        //     new EventDefinition
        //     {
        //         Type = GameEventType.LTFRBCheckpoint,
        //         Category = EventCategory.Regulatory,

        //         MinimumWeek = 2,
        //         MaximumWeek = 6,

        //         MinimumRegulatoryPressure = 10,

        //         IndependentOnly = true,

        //         Guaranteed = false,

        //         MaximumOccurrencesPerWeek = 1,

        //         BaseWeight = 1.5f
        //     }
        // );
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

    private string GetEventKey(
        Jeepney jeepney,
        GameEventType type)
    {
        if (type == GameEventType.CooperativeMeeting)
            return $"{currentWeek}:GLOBAL:{type}";
        return $"{currentWeek}:{jeepney.Id}:{type}";
    }

    private string GetGuaranteedEventKey(EventDefinition definition)
    {
        string identity =
            !string.IsNullOrWhiteSpace(definition.EventId)
                ? $"content:{definition.EventId}"
                : $"type:{definition.Type}";

        return $"{currentWeek}:{identity}";
    }

    private string GetContentEventKey(
        Jeepney jeepney,
        string eventId,
        EventTargetScope targetScope)
    {
        if (targetScope == EventTargetScope.Global)
        {
            return $"{currentWeek}:GLOBAL:content:{eventId}";
        }

        if (jeepney == null)
            return string.Empty;

        return $"{currentWeek}:{jeepney.Id}:content:{eventId}";
    }

    private void RecordTriggeredContentEvent(
        Jeepney jeepney,
        string eventId,
        int currentDay,
        EventTargetScope targetScope)
    {
        if (string.IsNullOrWhiteSpace(eventId))
            return;

        string key;

        if (targetScope == EventTargetScope.Global)
        {
            lastTriggeredDayByGlobalEvent[eventId] = currentDay;

            key = GetContentEventKey(
                null,
                eventId,
                EventTargetScope.Global
            );
        }
        else
        {
            if (jeepney == null)
                return;

            lastTriggeredDayByJeep[jeepney.Id] = currentDay;

            key = GetContentEventKey(
                jeepney,
                eventId,
                EventTargetScope.Vehicle
            );
        }

        if (weeklyTriggerCounts.ContainsKey(key))
        {
            weeklyTriggerCounts[key]++;
        }
        else
        {
            weeklyTriggerCounts[key] = 1;
        }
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

    private int GetWeeklyTriggerCount(
        Jeepney jeepney,
        GameEventType type)
    {
        string key =
            GetEventKey(jeepney, type);

        return weeklyTriggerCounts.TryGetValue(
            key,
            out int count)
            ? count
            : 0;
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

    private void RecordTriggeredEvent(
        Jeepney jeepney,
        GameEventType type,
        int currentDay)
    {
        lastTriggeredDayByJeep[jeepney.Id] =
            currentDay;

        string key =
            GetEventKey(jeepney, type);

        if (weeklyTriggerCounts.ContainsKey(key))
        {
            weeklyTriggerCounts[key]++;
        }
        else
        {
            weeklyTriggerCounts[key] = 1;
        }
    }

    private void RecordGuaranteedEvent(EventDefinition definition)
    {
        triggeredGuaranteedEvents.Add(
            GetGuaranteedEventKey(definition)
        );
    }

    private int GetMaximumWeeklyOccurrences(GameEventType type)
    {
        EventDefinition definition = GetDefinition(type);

        if (definition != null)
        {
            return definition.MaximumOccurrencesPerWeek;
        }

        return 2;
    }

    private EventDefinition GetDefinition(GameEventType type)
    {
        return eventDefinitions.Find(
            definition =>
                definition.HasLegacyType &&
                definition.Type == type
        );
    }

    private bool CanTriggerType(Jeepney jeepney, GameEventType type, int currentDay)
    {
        if (jeepney == null)
        {
            // Debug.Log("why: jeepney null for " + $"{type}");
            return false;
        }

        EventDefinition definition = GetDefinition(type);

        if (definition == null)
        {
            // Debug.Log("why: definition null for " + $"{type}");
            return false;
        }

        if (!IsDefinitionEligible(definition))
        {
            // Debug.Log("why: definition not eligible for " + $"{type}");
            return false;
        }

        if (jeepney.IsPermanentlyLost)
        {
            // Debug.Log("why: jeepney permanently lost for " + $"{type}");
            return false;
        }

        if (jeepney.IsTemporarilyUnavailable)
            return false;

        if (jeepney.AssignedDriver == null)
        {
            // Debug.Log("why: assigned driver null for " + $"{type}");
            return false;
        }

        if (jeepney.AssignedDriver.HasResigned)
        {
            // Debug.Log("why: assigned driver has resigned for " + $"{type}");
            return false;
        }

        if (HasTriggeredToday(
                jeepney,
                currentDay))
        {
            // Debug.Log("jeepney " + $"{jeepney.Name}" + " alr triggered " + $"{type}" + " today");
            return false;
        }

        int occurrences = GetWeeklyTriggerCount(jeepney, type);

        if (occurrences >= GetMaximumWeeklyOccurrences(type))
        {
            // Debug.Log("occurrences exceeded maximum " + $"{type}");
            return false;
        }

        return true;
    }

    private bool CanTriggerContentEvent(
        Jeepney jeepney,
        EventDefinition definition,
        int currentDay)
    {
        if (jeepney == null || definition == null)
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

        if (session.IsFleetSuspended)
            return false;

        if (!jeepney.IsOperational())
            return false;

        if (jeepney.IsTemporarilyUnavailable)
            return false;

        if (jeepney.AssignedDriver == null ||
            jeepney.AssignedDriver.HasResigned)
        {
            return false;
        }

        if (HasTriggeredToday(jeepney, currentDay))
            return false;

        string key = GetContentEventKey(
            jeepney,
            definition.EventId,
            EventTargetScope.Vehicle
        );

        int occurrences = weeklyTriggerCounts.TryGetValue(
            key,
            out int count)
            ? count
            : 0;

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

        string key = GetContentEventKey(
            null,
            definition.EventId,
            EventTargetScope.Global
        );

        int occurrences = weeklyTriggerCounts.TryGetValue(
            key,
            out int count)
            ? count
            : 0;

        if (occurrences >= definition.MaximumOccurrencesPerWeek)
            return false;

        return AreTriggerConditionsSatisfied(
            definition.TriggerConditions,
            null
        );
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
        // new event catalog system
        if (eventContentCatalog.HasDefinitionsForType(definition.Type) &&
            !eventContentCatalog.HasEnabledContentForType(definition.Type))
        {
            return false;
        }


        if (session.CurrentWeek < definition.MinimumWeek)
        {
            // Debug.Log("current week is less than min week of " + $"{definition.Type}");
            return false;
        }

        if (session.CurrentWeek > definition.MaximumWeek)
        {
            // Debug.Log("current week is more than max week of " + $"{definition.Type}");
            return false;
        }

        if (session.RegulatoryPressure < definition.MinimumRegulatoryPressure)
        {
            // Debug.Log("reg pressure is less than " + $"{definition.Type}");
            return false;
        }

        if (session.RegulatoryPressure > definition.MaximumRegulatoryPressure)
        {
            // Debug.Log("reg pressure is more than " + $"{definition.Type}");
            return false;
        }

        if (definition.IndependentOnly && session.ConsolidationStatus != ConsolidationStatus.Independent)
        {
            // Debug.Log("independent only " + $"{definition.Type}");
            return false;
        }

        if (definition.CooperativeOnly && session.ConsolidationStatus != ConsolidationStatus.CooperativeMember)
        {
            // Debug.Log("coop only " + $"{definition.Type}");
            return false;
        }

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
        gameEvent = null;

        // Priority 1: Guaranteed milestones.
        if (TryGetGuaranteedEvent(fleet, currentDay, out gameEvent))
        {
            Debug.Log($"[EventManager] Guaranteed event triggered: " + $"{gameEvent.Type}");

            return true;
        }

        // Priority 2: Due event-chain follow-ups.
        if (TryGetDueFollowUpEvent(fleet, currentDay, out gameEvent))
        {
            Debug.Log($"[EventManager] Follow-up event triggered: " + $"{gameEvent.Type}");

            return true;
        }

        return false;
    }

    public bool TryGetRegularEvent(
        List<Jeepney> fleet,
        int currentDay,
        int difficultyLevel,
        out GameEvent gameEvent)
    {
        Debug.Log(
            $"[EventManager] Getting regular event for day " +  $"{currentDay}, difficulty {difficultyLevel}"
        );

        gameEvent = null;

        List<EventCandidate> candidates = new List<EventCandidate>();

        // DATA-DRIVEN CATALOG EVENTS
        foreach (EventDefinition definition in eventDefinitions)
        {
            if (string.IsNullOrWhiteSpace(definition.EventId))
                continue;

            // Guaranteed events use the priority pathway.
            if (definition.Guaranteed)
                continue;

            // GLOBAL EVENTS
            if (definition.TargetScope == EventTargetScope.Global)
            {
                if (!CanTriggerGlobalContentEvent(definition, currentDay))
                    continue;

                float globalWeight =
                    GetWeight(definition, null) *
                    GetConfiguredWeightMultiplier(definition, null);

                if (globalWeight <= 0f)
                    continue;

                candidates.Add(new EventCandidate
                {
                    Jeepney = null,
                    Type = definition.Type,
                    EventId = definition.EventId,
                    TargetScope = EventTargetScope.Global,
                    Weight = globalWeight
                });

                continue;
            }

            // VEHICLE-TARGETED EVENTS
            foreach (Jeepney target in fleet)
            {
                if (!CanTriggerContentEvent(target, definition, currentDay))
                    continue;

                float weight =
                    GetWeight(definition, target) *
                    GetConfiguredWeightMultiplier(definition, target);

                if (weight <= 0f)
                    continue;

                candidates.Add(new EventCandidate
                {
                    Jeepney = target,
                    Type = definition.Type,
                    EventId = definition.EventId,
                    TargetScope = EventTargetScope.Vehicle,
                    Weight = weight
                });
            }
        }

        foreach (Jeepney jeepney in fleet)
        {
            if (session.IsFleetSuspended)
                break;

            if (jeepney == null)
                continue;

            if (!jeepney.IsOperational())
                continue;

            /*
            * DRIVER DROWSINESS
            */
            Driver driver = jeepney.AssignedDriver;

            EventDefinition drowsinessDefinition =
                GetDefinition(GameEventType.Drowsiness);

            bool drowsinessIsCatalogDriven =
                drowsinessDefinition != null &&
                !string.IsNullOrWhiteSpace(drowsinessDefinition.EventId);

            if (!drowsinessIsCatalogDriven &&
                driver != null &&
                driver.Fatigue >= 60 &&
                CanTriggerType(
                    jeepney,
                    GameEventType.Drowsiness,
                    currentDay))
            {
                float fatigueWeight = Mathf.InverseLerp(
                    60f,
                    100f,
                    driver.Fatigue
                );

                float weight = 0.5f + fatigueWeight * 2f;

                candidates.Add(new EventCandidate
                {
                    Jeepney = jeepney,
                    Type = GameEventType.Drowsiness,
                    Weight = weight
                });

                Debug.Log(
                    $"Added legacy drowsiness candidate for {jeepney.Name} " +
                    $"with weight {weight}"
                );
            }

            /*
            * MECHANICAL TROUBLE
            */
            float condition = jeepney.ConditionValue;

            if (condition <= 40 && CanTriggerType(jeepney, GameEventType.Mechanical, currentDay))
            {
                float conditionWeight = Mathf.InverseLerp(40f, 0f, condition);

                float weight =
                    (0.5f + conditionWeight * 2f) *
                    GetMaintenanceWeightMultiplier(jeepney);

                candidates.Add(new EventCandidate
                {
                    Jeepney = jeepney,
                    Type = GameEventType.Mechanical,
                    Weight = weight
                }
                );
            }

            /*
            * DRIVER ATTRITION
            */
            if (driver != null && driver.Fatigue >= 90 && CanTriggerType(jeepney, GameEventType.DriverAttrition, currentDay))
            {
                candidates.Add(new EventCandidate
                {
                    Jeepney = jeepney,
                    Type = GameEventType.DriverAttrition,
                    Weight = 100f
                }
                );
                Debug.Log("added driver attrition candidate for " + $"{jeepney.Name}" + " with weight 100");
            }

            /*
            * DRIVER REQUEST: REST
            */
            if (driver != null && driver.Fatigue >= 55 && driver.Fatigue < 90 && CanTriggerType(jeepney, GameEventType.DriverRequest, currentDay))
            {
                float fatigueFactor = Mathf.InverseLerp(55f, 90f, driver.Fatigue);

                float weight = GetWeight(GetDefinition(GameEventType.DriverRequest), jeepney) * (0.75f + fatigueFactor);

                candidates.Add(new EventCandidate
                {
                    Jeepney = jeepney,
                    Type = GameEventType.DriverRequest,
                    Weight = weight
                });
                Debug.Log("added driver request candidate for " + $"{jeepney.Name}" + " with weight " + weight);
            }

            /*
            * DRIVER CONCERN
            */
            if (driver != null && driver.Trust <= 30 && CanTriggerType(jeepney,
                    GameEventType.DriverConcern,
                    currentDay))
            {
                float trustFactor =
                    Mathf.InverseLerp(
                        40f,
                        0f,
                        driver.Trust
                    );

                float weight =
                    GetWeight(
                        GetDefinition(
                            GameEventType.DriverConcern),
                        jeepney)
                    * (0.75f + trustFactor);

                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.DriverConcern,
                        Weight = weight
                    });
                Debug.Log("added driver concern candidate for " + $"{jeepney.Name}" + " with weight " + weight);
            }

            /*
            * ENGINE ROUGHNESS
            */
            if (condition > 40f &&
                condition <= 80f &&
                CanTriggerType(
                    jeepney,
                    GameEventType.EngineRoughness,
                    currentDay))
            {
                float conditionFactor =
                    Mathf.InverseLerp(
                        55f,
                        40f,
                        condition
                    );

                float weight =
                    GetWeight(
                        GetDefinition(
                            GameEventType.EngineRoughness),
                        jeepney)
                    * (0.75f + conditionFactor);

                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.EngineRoughness,
                        Weight = weight
                    });
            }

            /*
            * BRAKE CONCERN
            */
            if (condition > 20f &&
                condition <= 60f &&
                CanTriggerType(
                    jeepney,
                    GameEventType.BrakeConcern,
                    currentDay))
            {
                float conditionFactor =
                    Mathf.InverseLerp(
                        35f,
                        20f,
                        condition
                    );

                float weight =
                    GetWeight(
                        GetDefinition(
                            GameEventType.BrakeConcern),
                        jeepney)
                    * (0.75f + conditionFactor);

                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.BrakeConcern,
                        Weight = weight
                    });
            }

            /*
            * LTFRB CHECKPOINT
            */
            if (CanTriggerType(
                    jeepney,
                    GameEventType.LTFRBCheckpoint,
                    currentDay))
            {
                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.LTFRBCheckpoint,
                        Weight =
                            GetWeight(
                                GetDefinition(
                                    GameEventType.LTFRBCheckpoint),
                                jeepney)
                    });
            }

            /*
            * ROUTE INSPECTION
            */
            if (CanTriggerType(
                    jeepney,
                    GameEventType.RegulatoryInspection,
                    currentDay))
            {
                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.RegulatoryInspection,
                        Weight =
                            GetWeight(
                                GetDefinition(
                                    GameEventType.RegulatoryInspection),
                                jeepney)
                    });
            }

            /*
            * ENFORCEMENT WARNING
            */
            if (CanTriggerType(
                    jeepney,
                    GameEventType.EnforcementWarning,
                    currentDay))
            {
                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.EnforcementWarning,
                        Weight =
                            GetWeight(
                                GetDefinition(
                                    GameEventType.EnforcementWarning),
                                jeepney)
                    });
            }

            /*
            * PASSENGER COMPLAINT
            */
            if (CanTriggerType(
                    jeepney,
                    GameEventType.PassengerComplaint,
                    currentDay))
            {
                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.PassengerComplaint,
                        Weight =
                            GetWeight(
                                GetDefinition(
                                    GameEventType.PassengerComplaint),
                                jeepney)
                    });
            }

            /*
            * TRAFFIC DISRUPTION
            */
            if (CanTriggerType(
                    jeepney,
                    GameEventType.TrafficDisruption,
                    currentDay))
            {
                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.TrafficDisruption,
                        Weight =
                            GetWeight(
                                GetDefinition(
                                    GameEventType.TrafficDisruption),
                                jeepney)
                    });
            }

            /*
            * COOPERATIVE MEETING
            */
            if (CanTriggerType(
                    jeepney,
                    GameEventType.CooperativeMeeting,
                    currentDay))
            {
                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.CooperativeMeeting,
                        Weight =
                            GetWeight(
                                GetDefinition(
                                    GameEventType.CooperativeMeeting),
                                jeepney)
                    });
            }

            /*
            * COOPERATIVE DISPATCH UPDATE
            */
            if (CanTriggerType(
                    jeepney,
                    GameEventType.CooperativeDispatchUpdate,
                    currentDay))
            {
                candidates.Add(
                    new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.CooperativeDispatchUpdate,
                        Weight =
                            GetWeight(
                                GetDefinition(
                                    GameEventType.CooperativeDispatchUpdate),
                                jeepney)
                    });
            }
        }

        if (candidates.Count == 0)
        {
            Debug.Log("no eligible candidates for event on day " + currentDay);
            return false;
        }

        EventCandidate selected = SelectWeightedCandidate(candidates);

        if (selected == null)
        {
            Debug.Log("selected is null");
            return false;
        }

        if (!string.IsNullOrWhiteSpace(selected.EventId))
        {
            if (eventContentCatalog == null ||
                !eventContentCatalog.TryCreateEventById(
                    selected.EventId,
                    selected.Jeepney,
                    out gameEvent))
            {
                gameEvent = null;
            }
        }
        else
        {
            gameEvent = CreateEvent(
                selected.Jeepney,
                selected.Type
            );
        }

        if (gameEvent == null)
        {
            Debug.Log(
                $"Could not create selected event: " +
                $"{selected.EventId ?? selected.Type.ToString()}"
            );

            return false;
        }

        if (!string.IsNullOrWhiteSpace(selected.EventId))
        {
            RecordTriggeredContentEvent(
                selected.Jeepney,
                selected.EventId,
                currentDay,
                selected.TargetScope
            );
        }
        else
        {
            RecordTriggeredEvent(
                selected.Jeepney,
                selected.Type,
                currentDay
            );
        }

        Debug.Log(
            $"Event get successful: " +
            $"{selected.EventId ?? selected.Type.ToString()}"
        );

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

    private bool TryGetGuaranteedEvent(
        List<Jeepney> fleet,
        int currentDay,
        out GameEvent gameEvent)
    {
        gameEvent = null;

        foreach (EventDefinition definition in eventDefinitions)
        {
            if (!definition.Guaranteed)
                continue;

            if (!IsDefinitionEligible(definition))
                continue;

            if (HasTriggeredGuaranteedEvent(definition))
                continue;

            Jeepney targetJeepney = null;

            // Vehicle-targeted guaranteed event.
            if (definition.TargetScope == EventTargetScope.Vehicle)
            {
                foreach (Jeepney jeepney in fleet)
                {
                    if (jeepney == null)
                        continue;

                    if (!jeepney.IsOperational())
                        continue;

                    targetJeepney = jeepney;
                    break;
                }

                // No eligible vehicle means the event cannot be created yet.
                if (targetJeepney == null)
                    continue;
            }

            // Global guaranteed events must use catalog EventIds.
            if (definition.TargetScope == EventTargetScope.Global &&
                string.IsNullOrWhiteSpace(definition.EventId))
            {
                Debug.LogError(
                    "A guaranteed global event must have a catalog EventId."
                );

                continue;
            }

            bool created;

            if (!string.IsNullOrWhiteSpace(definition.EventId))
            {
                created =
                    eventContentCatalog != null &&
                    eventContentCatalog.TryCreateEventById(
                        definition.EventId,
                        targetJeepney,
                        out gameEvent
                    );
            }
            else
            {
                gameEvent = CreateEvent(
                    targetJeepney,
                    definition.Type
                );

                created = gameEvent != null;
            }

            if (!created || gameEvent == null)
                continue;

            RecordGuaranteedEvent(definition);

            Debug.Log(
                $"Guaranteed event triggered: " +
                $"{gameEvent.Title} | Week {currentWeek}"
            );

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
                target == null
                    ? EventTargetScope.Global
                    : EventTargetScope.Vehicle
            );

            Debug.Log(
                $"Follow-up '{selectedFollowUp.EventId}' selected from " +
                $"'{due.SourceEventId}', choice '{due.SourceChoiceId}'."
            );

            return true;
        }
    }

    // 1. Add event type
    // 2. Add definition
    // 3. Write CreateXEvent()
    // 4. Add one factory switch case
    private GameEvent CreateEvent(Jeepney jeepney, GameEventType type)
    {
        // event catalog system
        if (eventContentCatalog.HasDefinitionsForType(type))
        {
            if (eventContentCatalog.TryCreateEvent(
                    type,
                    jeepney,
                    out GameEvent catalogEvent))
            {
                return catalogEvent;
            }

            Debug.LogWarning(
                $"Event content for '{type}' exists, but no enabled definition " +
                "could be created."
            );

            return null;
        }


        switch (type)
        {
            case GameEventType.Drowsiness:
                return CreateDrowsinessEvent(jeepney);

            case GameEventType.Mechanical:
                return CreateMechanicalEvent(jeepney);

            case GameEventType.DriverAttrition:
                return CreateDriverResignationEvent(jeepney);

            case GameEventType.LTFRBCheckpoint:
                return CreateLTFRBCheckpointEvent(jeepney);

            case GameEventType.DriverRequest:
                return CreateDriverRequestRestEvent(jeepney);

            case GameEventType.DriverConcern:
                return CreateDriverConcernEvent(jeepney);

            case GameEventType.EngineRoughness:
                return CreateEngineRoughnessEvent(jeepney);

            case GameEventType.BrakeConcern:
                return CreateBrakeConcernEvent(jeepney);

            case GameEventType.RegulatoryInspection:
                return CreateRegulatoryInspectionEvent(jeepney);

            case GameEventType.EnforcementWarning:
                return CreateEnforcementWarningEvent(jeepney);

            case GameEventType.PassengerComplaint:
                return CreatePassengerComplaintEvent(jeepney);

            case GameEventType.TrafficDisruption:
                return CreateTrafficDisruptionEvent(jeepney);

            case GameEventType.CooperativeMeeting:
                return CreateCooperativeMeetingEvent(jeepney);

            case GameEventType.CooperativeDispatchUpdate:
                return CreateCooperativeDispatchUpdateEvent(jeepney);

            case GameEventType.ModernizationNotice:
                return CreateModernizationNoticeEvent(jeepney);

            case GameEventType.ConsolidationFollowUp:
                return CreateConsolidationFollowUpEvent(jeepney);

            default:
                return null;
        }
    }

    private GameEvent CreateDrowsinessEvent(Jeepney jeepney)
    {
        GameEvent gameEvent = new GameEvent
        {
            Id = $"driver_drowsiness_{jeepney.Id}",

            Type = GameEventType.Drowsiness,

            Title = "Driver Drowsiness",

            Description = $"{jeepney.AssignedDriver.Name} " + $"reports feeling dangerously tired " + $"while operating {jeepney.Name}.",

            TargetJeepney = jeepney,


            Choices = new List<EventChoice>
                {
                    new EventChoice
                    {
                        Text = "Pull Over and Rest",

                        Summary = $"{jeepney.AssignedDriver.Name} " + "was allowed to rest.",

                        Consequences =
                            new List<EventConsequence>
                            {
                                new EventConsequence
                                {
                                    CapitalChange = -700,
                                    FatigueChange = -25,
                                    TrustChange = 5
                                }
                            }
                    },

                    new EventChoice
                    {
                        Text =
                            "Keep Running",

                        Summary = $"{jeepney.Name} continued operating " + "despite the driver's fatigue.",

                        Consequences =
                            new List<EventConsequence>
                            {
                                new EventConsequence
                                {
                                    FatigueChange = 15,
                                    ConditionChange = -5,
                                    TrustChange = -5
                                }
                            }
                    }
                }
        };

        return gameEvent;
    }

    private GameEvent CreateMechanicalEvent(Jeepney jeepney)
    {
        bool severe = jeepney.ConditionValue <= 20;
        EventConsequence keepOperating = new EventConsequence();

        if (severe)
        {

            keepOperating.ConditionChange = -20;
            keepOperating.FatigueChange = 5;
            keepOperating.PermanentlyLoseVehicle = true;
        }
        else
        {
            keepOperating.ConditionChange = -10;
            keepOperating.FatigueChange = 5;
        }

        GameEvent gameEvent = new GameEvent
        {
            Id = $"mechanical_trouble_{jeepney.Id}",

            Type = GameEventType.Mechanical,

            Title = "Mechanical Trouble",

            Description = $"{jeepney.Name} is showing signs of " + "serious mechanical trouble.",

            TargetJeepney = jeepney,


            Choices = new List<EventChoice>
                {
                    new EventChoice
                    {
                        Text = "Pay for Emergency Repair",

                        Summary = $"{jeepney.Name} received an emergency repair.",

                        Consequences = new List<EventConsequence>
                            {
                                new EventConsequence
                                {
                                    CapitalChange = -2000,
                                    ConditionChange = 50
                                }
                            }
                    },

                    new EventChoice
                    {
                        Text = "Keep Operating",

                        Summary = severe ? $"{jeepney.Name} suffered a severe breakdown." : $"{jeepney.Name} continued operating.",

                        Consequences = new List<EventConsequence>
                            {
                                keepOperating
                            }
                    }
                }
        };

        return gameEvent;
    }

    private GameEvent CreateDriverResignationEvent(Jeepney jeepney)
    {
        bool severe = jeepney.AssignedDriver.Trust <= 10;
        EventConsequence keepOperating = new EventConsequence();

        if (severe)
        {
            keepOperating.DriverResigns = true;
        }
        else
        {
            keepOperating.TrustChange = -30;
            keepOperating.FatigueChange = 30;
        }

        Driver driver = jeepney.AssignedDriver;

        GameEvent gameEvent =
            new GameEvent
            {
                Id = severe ? $"driver_resignation_{jeepney.Id}" : $"driver_fatigue_buildup_{jeepney.Id}",

                Type = GameEventType.DriverAttrition,

                Title = severe ? "Driver Resignation" : "Driver Fatigue Buildup",

                Description = severe ? $"{driver.Name} says they can no longer " + "continue under the current working conditions." : $"{driver.Name} says they need a break. Fatigue is catching up",

                TargetJeepney = jeepney,


                Choices = new List<EventChoice>
                {
                    new EventChoice
                    {
                        Text =
                            "Let the Driver Rest",

                        Summary = $"{driver.Name} was given time away " + "from the route.",

                        Consequences =
                            new List<EventConsequence>
                            {
                                new EventConsequence
                                {
                                    FatigueChange = -30,
                                    TrustChange = 10,
                                    CapitalChange = SimulationBalance.GetBaseDailyIncome() * -2 // lose 2 days worth of capital for not riding
                                }
                            }
                    },

                    new EventChoice
                    {
                        Text =
                            "Insist They Continue",

                        Summary =
                            $"{driver.Name} was pushed to continue " +
                            "despite their concerns.",

                        Consequences =
                            new List<EventConsequence>
                            {
                                keepOperating
                            }
                    }
                }
            };

        return gameEvent;
    }

    private GameEvent CreateDriverRequestRestEvent(
    Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"driver_request_rest_{jeepney.Id}",

            Type = GameEventType.DriverRequest,

            Title = "Driver Requests Rest",

            Description =
                $"{driver.Name} says they are getting tired " +
                $"and asks for a short break before continuing.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Let Them Rest",

                Summary =
                    $"{driver.Name} was allowed to rest.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -400,
                        FatigueChange = -20,
                        TrustChange = 5
                    }
                }
            },

            new EventChoice
            {
                Text = "Ask Them to Continue",

                Summary =
                    $"{driver.Name} continued despite asking for rest.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        FatigueChange = 10,
                        TrustChange = -5
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateDriverConcernEvent(
        Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"driver_concern_{jeepney.Id}",

            Type = GameEventType.DriverConcern,

            Title = "Driver Concern",

            Description =
                $"{driver.Name} raises concerns about the current " +
                $"working conditions and asks whether things can be adjusted.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Hear Them Out",

                Summary =
                    $"{driver.Name}'s concerns were acknowledged.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -150,
                        TrustChange = 8
                    }
                }
            },

            new EventChoice
            {
                Text = "Dismiss the Concern",

                Summary =
                    $"{driver.Name}'s concerns were dismissed.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        TrustChange = -8,
                        FatigueChange = 5
                    }
                }
            }
        }
        };
    }


    private GameEvent CreateEngineRoughnessEvent(
        Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"engine_roughness_{jeepney.Id}",

            Type = GameEventType.EngineRoughness,

            Title = "Engine Roughness",

            Description =
                $"{driver.Name} reports that {jeepney.Name} " +
                $"has been making an unusual engine sound.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Have It Checked",

                Summary =
                    $"{jeepney.Name} was checked before continuing.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -600,
                        ConditionChange = 15,
                        FatigueChange = -5
                    }
                }
            },

            new EventChoice
            {
                Text = "Keep Running",

                Summary =
                    $"{jeepney.Name} continued despite the rough engine sound.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        ConditionChange = -8,
                        FatigueChange = 5,
                        TrustChange = -3
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateBrakeConcernEvent(
        Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"brake_concern_{jeepney.Id}",

            Type = GameEventType.BrakeConcern,

            Title = "Brake Concern",

            Description =
                $"{driver.Name} reports that the brakes on " +
                $"{jeepney.Name} do not feel right.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Pay for Brake Repair",

                Summary =
                    $"{jeepney.Name} received brake repairs.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -1000,
                        ConditionChange = 20
                    }
                }
            },

            new EventChoice
            {
                Text = "Continue Carefully",

                Summary =
                    $"{jeepney.Name} continued operating with the brake issue.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        ConditionChange = -5,
                        FatigueChange = 5
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateRegulatoryInspectionEvent(
        Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"route_inspection_{jeepney.Id}",

            Type = GameEventType.RegulatoryInspection,

            Title = "Route Inspection",

            Description =
                $"{jeepney.Name} has been selected for a regulatory " +
                $"inspection while operating along the route.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Cooperate",

                Summary =
                    $"{driver.Name} cooperated with the inspection.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -300,
                        FatigueChange = 5,
                        RegulatoryPressureChange = -3
                    }
                }
            },

            new EventChoice
            {
                Text = "Dispute the Inspection",

                Summary =
                    $"{driver.Name} disputed the route inspection.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -100,
                        TrustChange = -5,
                        RegulatoryPressureChange = 5
                    }
                }
            }
        }
        };
    }


    private GameEvent CreateEnforcementWarningEvent(
        Jeepney jeepney)
    {
        return new GameEvent
        {
            Id = $"enforcement_warning_{jeepney.Id}",

            Type = GameEventType.EnforcementWarning,

            Title = "Enforcement Warning",

            Description =
                "A formal warning has been issued regarding " +
                "the operation's continuing regulatory exposure.",

            TargetJeepney = null,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Address the Warning",

                Summary =
                    "The operation addressed the regulatory warning.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -400,
                        RegulatoryPressureChange = -8,
                        ModernizationReadinessChange = 5
                    }
                }
            },

            new EventChoice
            {
                Text = "Delay Action",

                Summary =
                    "The regulatory warning was delayed.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -100,
                        RegulatoryPressureChange = 8,
                        // TrustChange = -3
                    }
                }
            }
        }
        };
    }

    private GameEvent CreatePassengerComplaintEvent(
        Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"passenger_complaint_{jeepney.Id}",

            Type = GameEventType.PassengerComplaint,

            Title = "Passenger Complaint",

            Description =
                $"A passenger has raised a complaint regarding " +
                $"an incident involving {jeepney.Name}.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Address the Complaint",

                Summary =
                    $"{driver.Name} was instructed to address the complaint.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -150,
                        TrustChange = 5,
                        RegulatoryPressureChange = -1
                    }
                }
            },

            new EventChoice
            {
                Text = "Dismiss It",

                Summary =
                    "The passenger complaint was dismissed.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        TrustChange = -5,
                        RegulatoryPressureChange = 2
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateTrafficDisruptionEvent(
        Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"traffic_disruption_{jeepney.Id}",

            Type = GameEventType.TrafficDisruption,

            Title = "Traffic Disruption",

            Description =
                $"{driver.Name} reports severe traffic along " +
                $"the route. The delay may affect today's collections.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Wait It Out",

                Summary =
                    $"{jeepney.Name} stayed on the current route despite the delay.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -50,
                        FatigueChange = 5
                    }
                }
            },

            new EventChoice
            {
                Text = "Reroute",

                Summary =
                    $"{jeepney.Name} was rerouted around the disruption.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -100,
                        FatigueChange = 2,
                        ConditionChange = -2
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateCooperativeMeetingEvent(
        Jeepney jeepney)
    {
        return new GameEvent
        {
            Id = $"cooperative_meeting_{jeepney.Id}",

            Type = GameEventType.CooperativeMeeting,

            Title = "Cooperative Meeting",

            Description =
                "The cooperative is holding a meeting regarding " +
                "modernization plans and upcoming obligations.",

            TargetJeepney = null,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Attend",

                Summary =
                    "The operator attended the cooperative meeting.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -150,
                        ModernizationReadinessChange = 5,
                        RegulatoryPressureChange = -2
                    }
                }
            },

            new EventChoice
            {
                Text = "Skip the Meeting",

                Summary =
                    "The operator skipped the cooperative meeting.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        RegulatoryPressureChange = 2
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateCooperativeDispatchUpdateEvent(
        Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"cooperative_dispatch_{jeepney.Id}",

            Type = GameEventType.CooperativeDispatchUpdate,

            Title = "Cooperative Dispatch Update",

            Description =
                "The cooperative has issued a change to the " +
                "current dispatch arrangement.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Follow the New Arrangement",

                Summary =
                    $"{driver.Name} followed the cooperative's dispatch update.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        CapitalChange = -100,
                        FatigueChange = -5,
                        TrustChange = 2,
                        ModernizationReadinessChange = 3
                    }
                }
            },

            new EventChoice
            {
                Text = "Keep the Current Arrangement",

                Summary =
                    $"{driver.Name} continued under the existing arrangement.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        FatigueChange = 5,
                        RegulatoryPressureChange = 2
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateModernizationNoticeEvent(
        Jeepney jeepney)
    {
        return new GameEvent
        {
            Id = "week2_modernization_notice",

            Type = GameEventType.ModernizationNotice,

            Title = "Modernization Notice",

            Description =
                "A formal notice has arrived regarding the continuing " +
                "modernization process. The operator is reminded that " +
                "future operation will increasingly depend on compliance " +
                "with the changing transport system.",

            TargetJeepney = null,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Acknowledge the Notice",

                Summary =
                    "The operator acknowledged the modernization notice.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        ModernizationReadinessChange = 5,
                        RegulatoryPressureChange = 2
                    }
                }
            },

            new EventChoice
            {
                Text = "Set It Aside for Now",

                Summary =
                    "The modernization notice was deferred for now.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        RegulatoryPressureChange = 5
                    }
                }
            }
        }
        };
    }

    private GameEvent CreateConsolidationFollowUpEvent(
        Jeepney jeepney)
    {
        bool cooperative =
            session.ConsolidationStatus ==
            ConsolidationStatus.CooperativeMember;

        if (cooperative)
        {
            return new GameEvent
            {
                Id = "week3_consolidation_followup_cooperative",

                Type = GameEventType.ConsolidationFollowUp,

                Title = "Consolidation Follow-up",

                Description =
                    "The cooperative has provided follow-up information " +
                    "regarding its modernization pathway and upcoming obligations.",

                TargetJeepney = null,

                 

                Choices = new List<EventChoice>
            {
                new EventChoice
                {
                    Text = "Attend the Orientation",

                    Summary =
                        "The operator attended the cooperative orientation.",

                    Consequences = new List<EventConsequence>
                    {
                        new EventConsequence
                        {
                            ModernizationReadinessChange = 5,
                            RegulatoryPressureChange = -2
                        }
                    }
                },

                new EventChoice
                {
                    Text = "Skip the Orientation",

                    Summary =
                        "The operator skipped the cooperative orientation.",

                    Consequences = new List<EventConsequence>
                    {
                        new EventConsequence
                        {
                            RegulatoryPressureChange = 2
                        }
                    }
                }
            }
            };
        }

        return new GameEvent
        {
            Id = "week3_consolidation_followup_independent",

            Type = GameEventType.ConsolidationFollowUp,

            Title = "Consolidation Follow-up",

            Description =
                "The operator receives additional information about " +
                "the consolidation pathway while continuing independently.",

            TargetJeepney = null,

             

            Choices = new List<EventChoice>
        {
            new EventChoice
            {
                Text = "Review the Information",

                Summary =
                    "The operator reviewed the consolidation information.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        ModernizationReadinessChange = 5
                    }
                }
            },

            new EventChoice
            {
                Text = "Continue Independently",

                Summary =
                    "The operator continued operating independently.",

                Consequences = new List<EventConsequence>
                {
                    new EventConsequence
                    {
                        RegulatoryPressureChange = 5
                    }
                }
            }
        }
        };
    }


    private GameEvent CreateLTFRBCheckpointEvent(Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"ltfrb_checkpoint_{jeepney.Id}",

            Type = GameEventType.LTFRBCheckpoint,

            Title = "LTFRB Checkpoint",

            Description =
                $"An LTFRB checkpoint is being conducted along the route. " +
                $"{jeepney.Name}, operated by {driver.Name}, has been flagged for inspection.",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
            {
                new EventChoice
                {
                    Text = "Present the Vehicle",

                    Summary =
                        $"{jeepney.Name} was presented for inspection.",

                    Consequences = new List<EventConsequence>
                    {
                        new EventConsequence
                        {
                            CapitalChange = -500,
                            FatigueChange = 5,
                            RegulatoryPressureChange = -2
                        }
                    }
                },

                new EventChoice
                {
                    Text = "Dispute the Inspection",

                    Summary =
                        $"{driver.Name} disputed the checkpoint inspection.",

                    Consequences = new List<EventConsequence>
                    {
                        new EventConsequence
                        {
                            CapitalChange = -100,
                            TrustChange = -5,
                            RegulatoryPressureChange = 5
                        }
                    }
                }
            }
        };
    }

    // template
    private GameEvent CreateYOUR_EVENT_NAME(Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return new GameEvent
        {
            Id = $"your_event_id_{jeepney.Id}",

            Type = GameEventType.Mechanical,

            Title = "YOUR EVENT TITLE",

            Description =
                $"YOUR EVENT DESCRIPTION",

            TargetJeepney = jeepney,

             

            Choices = new List<EventChoice>
            {
                new EventChoice
                {
                    Text = "CHOICE ONE",

                    Summary =
                        "WHAT HAPPENED AFTER CHOICE ONE.",

                    Consequences = new List<EventConsequence>
                    {
                        new EventConsequence
                        {
                            CapitalChange = 0,
                            TrustChange = 0,
                            FatigueChange = 0,
                            ConditionChange = 0,
                            RegulatoryPressureChange = 0,
                            ModernizationReadinessChange = 0
                        }
                    }
                },

                new EventChoice
                {
                    Text = "CHOICE TWO",

                    Summary =
                        "WHAT HAPPENED AFTER CHOICE TWO.",

                    Consequences = new List<EventConsequence>
                    {
                        new EventConsequence
                        {
                            CapitalChange = 0,
                            TrustChange = 0,
                            FatigueChange = 0,
                            ConditionChange = 0,
                            RegulatoryPressureChange = 0,
                            ModernizationReadinessChange = 0
                        }
                    }
                }
            }
        };
    }
}

public class EventDefinition
{
    public GameEventType Type = GameEventType.Generic;

    // Defaults to true so existing hardcoded fallback definitions
    // continue to behave as legacy event types.
    public bool HasLegacyType = true;

    // Empty for events using only the legacy factory.
    public string EventId;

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

    public List<EventTriggerCondition> TriggerConditions =
        new List<EventTriggerCondition>();

    public string WeightProperty;
    public float WeightMinimumValue;
    public float WeightMaximumValue = 100f;
    public float WeightAtMinimum = 1f;
    public float WeightAtMaximum = 1f;
}
