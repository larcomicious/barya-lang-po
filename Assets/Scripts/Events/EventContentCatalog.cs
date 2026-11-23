using System;
using System.Collections.Generic;
using UnityEngine;

public enum EventTargetScope
{
    Vehicle,
    Global
}

[Serializable]
public class EventCatalogFile
{
    public int SchemaVersion = 1;
    public List<EventContentDefinition> Events = new List<EventContentDefinition>();
    public List<EventScheduleContentDefinition> Schedules = new List<EventScheduleContentDefinition>();
}

[Serializable]
public class EventContentDefinition
{
    public string Id;
    public string Category;
    public string Urgency = "Normal";
    public int ResponseWindowMinutes;
    public List<EventConsequence> TimeoutConsequences = new List<EventConsequence>();
    
    public string Title;
    public string Description;
    public bool Enabled = true;
    public float ContentWeight = 1f;

    public List<EventContentChoice> Choices = new List<EventContentChoice>();

}

[Serializable]
public class EventContentChoice
{
    public string ChoiceId;
    public string Text;
    public string Summary;
    public int HandlingTimeMinutes;

    public List<EventConsequence> Consequences = new List<EventConsequence>();

    // Legacy single-follow-up format.
    public string FollowUpEventId;
    public int FollowUpDelayDays = 1;

    // New conditional branch format.
    public List<EventFollowUpContentDefinition> FollowUps = new List<EventFollowUpContentDefinition>();
}

[Serializable]
public class EventFollowUpContentDefinition
{
    public string EventId;

    public List<EventTriggerCondition> Conditions = new List<EventTriggerCondition>();
}

[Serializable]
public class EventScheduleContentDefinition
{
    public string EventId;
    public string Category;
    public string TargetScope = "Vehicle";

    public int MinimumWeek = 1;
    public int MaximumWeek = 6;

    public int MinimumRegulatoryPressure = 0;
    public int MaximumRegulatoryPressure = 100;

    public bool IndependentOnly;
    public bool CooperativeOnly;
    public bool Guaranteed;

    public int MaximumOccurrencesPerWeek = 1;

    // Schedules with the same group share a weekly occurrence cap.
    public string OccurrenceGroup;
    public float BaseWeight = 1f;

    // All trigger conditions must be satisfied.
    public List<EventTriggerCondition> TriggerConditions =
        new List<EventTriggerCondition>();

    // Optional state-based weight scaling.
    public string WeightProperty;
    public float WeightMinimumValue = 0f;
    public float WeightMaximumValue = 100f;
    public float WeightAtMinimum = 1f;
    public float WeightAtMaximum = 1f;
}

[Serializable]
public class EventTriggerCondition
{
    public string Property;
    public string Operator;
    public float Value;
}

public enum EventConditionOperator
{
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    Equal,
    NotEqual
}

public sealed class EventContentCatalog
{
    private sealed class FollowUpEdge
    {
        public EventContentDefinition Source;
        public EventContentChoice Choice;

        public EventFollowUpContentDefinition FollowUp;
        public string TargetId;

        public bool IsLegacy;
    }
    private const string ResourcePath = "Events/EventCatalog";

    private readonly Dictionary<string, EventContentDefinition>
        definitionsById =
            new Dictionary<string, EventContentDefinition>(
                StringComparer.OrdinalIgnoreCase
            );
    private readonly HashSet<string> registeredIds =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private readonly List<EventDefinition> schedulingDefinitions =
        new List<EventDefinition>();

    public bool IsValid { get; private set; }

    public static EventContentCatalog LoadFromResources()
    {
        EventContentCatalog catalog = new EventContentCatalog();

        TextAsset jsonAsset = Resources.Load<TextAsset>(ResourcePath);

        if (jsonAsset == null)
        {
            Debug.LogError(
                $"[EventCatalog] Event catalog not found at " +
                $"Resources/{ResourcePath}.json."
            );

            return catalog;
        }

        EventCatalogFile file;

        try
        {
            file = JsonUtility.FromJson<EventCatalogFile>(jsonAsset.text);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Failed to read event catalog: {exception.Message}");
            return catalog;
        }

        if (file == null || file.Events == null || file.Schedules == null)
        {
            Debug.LogError("[EventCatalog] Invalid catalog. Events and Schedules lists are required.");

            return catalog;
        }

        if (file.SchemaVersion != 1)
        {
            Debug.LogError(
                $"Unsupported event catalog schema version: " +
                $"{file.SchemaVersion}. Expected version 1."
            );

            return catalog;
        }

        if (file.Events != null)
        {
            foreach (EventContentDefinition definition in file.Events)
            {
                catalog.RegisterDefinition(definition);
            }
        }

        if (file.Schedules != null)
        {
            foreach (EventScheduleContentDefinition schedule in file.Schedules)
            {
                catalog.RegisterScheduleDefinition(schedule);
            }
        }

        catalog.ValidateFollowUpReferences();

        catalog.IsValid = catalog.registeredIds.Count == file.Events.Count && catalog.schedulingDefinitions.Count == file.Schedules.Count;

        if (!catalog.IsValid)
        {
            Debug.LogError(
                "[EventCatalog] Catalog validation failed. " +
                $"Registered {catalog.registeredIds.Count}/{file.Events.Count} events " +
                $"and {catalog.schedulingDefinitions.Count}/{file.Schedules.Count} schedules."
            );
        }

        Debug.Log($"Loaded {catalog.registeredIds.Count} event content definition(s) " + $"and {catalog.schedulingDefinitions.Count} scheduling definition(s).");

        return catalog;
    }

    private void RegisterScheduleDefinition(EventScheduleContentDefinition schedule)
    {
        if (schedule == null)
        {
            Debug.LogError("Event catalog contains a null schedule.");
            return;
        }

        string targetScopeName = string.IsNullOrWhiteSpace(schedule.TargetScope)
                ? "Vehicle"
                : schedule.TargetScope.Trim();

        if (!Enum.TryParse<EventTargetScope>(
                targetScopeName,
                true,
                out EventTargetScope targetScope) ||
            !Enum.IsDefined(typeof(EventTargetScope), targetScope))
        {
            Debug.LogError(
                $"Schedule has an unknown TargetScope: '{targetScopeName}'."
            );

            return;
        }

        if (string.IsNullOrWhiteSpace(schedule.EventId))
        {
            Debug.LogError("A schedule must specify an EventId.");
            return;
        }

        if (!registeredIds.Contains(schedule.EventId))
        {
            Debug.LogError($"Schedule references unknown EventId '{schedule.EventId}'.");

            return;
        }

        if (!Enum.TryParse<EventCategory>(
                schedule.Category,
                true,
                out EventCategory category))
        {
            Debug.LogError(
                $"Schedule has an unknown Category: '{schedule.Category}'."
            );
            return;
        }

        if (!string.IsNullOrWhiteSpace(schedule.EventId) &&
            !registeredIds.Contains(schedule.EventId))
        {
            Debug.LogError(
                $"Schedule references unknown EventId '{schedule.EventId}'."
            );
            return;
        }

        if (targetScope == EventTargetScope.Global && string.IsNullOrWhiteSpace(schedule.EventId))
        {
            Debug.LogError(
                "Global schedules must use a catalog EventId. " +
                "Legacy Type-only schedules cannot use Global scope."
            );

            return;
        }

        if (schedule.MinimumWeek < 1 ||
            schedule.MaximumWeek < schedule.MinimumWeek)
        {
            Debug.LogError(
                $"Schedule for '{schedule.EventId}' " +
                "has an invalid week range."
            );
            return;
        }

        if (schedule.MinimumRegulatoryPressure < 0 ||
            schedule.MaximumRegulatoryPressure > 100 ||
            schedule.MaximumRegulatoryPressure <
                schedule.MinimumRegulatoryPressure)
        {
            Debug.LogError(
                $"Schedule for '{schedule.EventId}' " +
                "has an invalid regulatory-pressure range."
            );
            return;
        }

        if (schedule.MaximumOccurrencesPerWeek < 1)
        {
            Debug.LogError(
                $"Schedule for '{schedule.EventId}' " +
                "must allow at least one occurrence per week."
            );
            return;
        }

        if (schedule.BaseWeight < 0f)
        {
            Debug.LogError(
                $"Schedule for '{schedule.EventId}' " +
                "has a negative BaseWeight."
            );
            return;
        }

        if (schedule.IndependentOnly && schedule.CooperativeOnly)
        {
            Debug.LogError(
                $"Schedule for '{schedule.EventId}' " +
                "cannot be both IndependentOnly and CooperativeOnly."
            );
            return;
        }

        if (schedule.TriggerConditions == null)
        {
            schedule.TriggerConditions =
                new List<EventTriggerCondition>();
        }

        foreach (EventTriggerCondition condition in schedule.TriggerConditions)
        {
            if (condition == null ||
                !IsSupportedNumericProperty(condition.Property) ||
                (targetScope == EventTargetScope.Global &&
                !IsCampaignLevelNumericProperty(condition.Property)))
            {
                Debug.LogError(
                    $"Schedule for '{schedule.EventId}' " +
                    "contains an unsupported trigger property."
                );
                return;
            }

            if (!Enum.TryParse<EventConditionOperator>(
                    condition.Operator,
                    true,
                    out _))
            {
                Debug.LogError(
                    $"Schedule for '{schedule.EventId}' " +
                    $"contains an unknown comparison operator: " +
                    $"'{condition.Operator}'."
                );
                return;
            }
        }

        if (!string.IsNullOrWhiteSpace(schedule.WeightProperty))
        {
            if (!IsSupportedNumericProperty(schedule.WeightProperty) ||
                (targetScope == EventTargetScope.Global &&
                !IsCampaignLevelNumericProperty(schedule.WeightProperty)) ||
                schedule.WeightMaximumValue <= schedule.WeightMinimumValue ||
                schedule.WeightAtMinimum < 0f ||
                schedule.WeightAtMaximum < 0f)
            {
                Debug.LogError(
                    $"Schedule for '{schedule.EventId}' " +
                    "has invalid weight-scaling settings."
                );
                return;
            }
        }

        foreach (EventDefinition existing in schedulingDefinitions)
        {
            if (string.Equals(existing.EventId, schedule.EventId, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError($"Duplicate scheduling definition for '{schedule.EventId}'.");
                return;
            }
        }

        schedulingDefinitions.Add(new EventDefinition
        {
            EventId = schedule.EventId,
            OccurrenceGroup = schedule.OccurrenceGroup,
            Category = category,
            TargetScope = targetScope,

            MinimumWeek = schedule.MinimumWeek,
            MaximumWeek = schedule.MaximumWeek,

            MinimumRegulatoryPressure =
                schedule.MinimumRegulatoryPressure,

            MaximumRegulatoryPressure =
                schedule.MaximumRegulatoryPressure,

            IndependentOnly = schedule.IndependentOnly,
            CooperativeOnly = schedule.CooperativeOnly,
            Guaranteed = schedule.Guaranteed,

            MaximumOccurrencesPerWeek =
                schedule.MaximumOccurrencesPerWeek,

            BaseWeight = schedule.BaseWeight,
            TriggerConditions = schedule.TriggerConditions,

            WeightProperty = schedule.WeightProperty,
            WeightMinimumValue = schedule.WeightMinimumValue,
            WeightMaximumValue = schedule.WeightMaximumValue,
            WeightAtMinimum = schedule.WeightAtMinimum,
            WeightAtMaximum = schedule.WeightAtMaximum
        });
    }

    private static bool IsSupportedNumericProperty(string property)
    {
        switch (property)
        {
            case "DriverFatigue":
            case "DriverTrust":
            case "VehicleCondition":
            case "RegulatoryPressure":
            case "ModernizationReadiness":
            case "Capital":
            case "CurrentWeek":

            // Target lifecycle conditions
            case "DriverPresent":
            case "DriverResigned":
            case "DriverAvailable":
            case "VehiclePermanentlyLost":
            case "VehicleTemporarilyUnavailable":
            case "FleetSuspensionDaysRemaining":
            case "AverageDriverTrust":
                return true;

            default:
                return false;
        }
    }

    private static bool IsCampaignLevelNumericProperty(string property)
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

    public List<EventDefinition> GetSchedulingDefinitions()
    {
        return new List<EventDefinition>(schedulingDefinitions);
    }

    private void RegisterDefinition(EventContentDefinition definition)
    {
        if (definition == null)
        {
            Debug.LogError("Event catalog contains a null definition.");
            return;
        }

        if (string.IsNullOrWhiteSpace(definition.Id))
        {
            Debug.LogError("Event catalog contains an event with no ID.");
            return;
        }

        if (!Enum.TryParse<EventCategory>(
                definition.Category,
                true,
                out EventCategory category))
        {
            Debug.LogError(
                $"Event '{definition.Id}' has an unknown Category: " +
                $"'{definition.Category}'."
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(definition.Title))
        {
            Debug.LogError($"Event '{definition.Id}' has no title.");
            return;
        }

        if (definition.Choices == null || definition.Choices.Count == 0)
        {
            Debug.LogError($"Event '{definition.Id}' has no choices.");
            return;
        }

        if (definition.ContentWeight < 0f)
        {
            Debug.LogError(
                $"Event '{definition.Id}' has a negative ContentWeight."
            );
            return;
        }


        // event chain 
        HashSet<string> choiceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < definition.Choices.Count; i++)
        {
            EventContentChoice choice = definition.Choices[i];

            if (choice == null || string.IsNullOrWhiteSpace(choice.Text))
            {
                Debug.LogError(
                    $"Event '{definition.Id}' contains a choice with no text."
                );
                return;
            }

            // Existing events do not need to be manually updated immediately.
            // Generate a stable default based on the event ID and list position.
            if (string.IsNullOrWhiteSpace(choice.ChoiceId))
            {
                choice.ChoiceId = $"{definition.Id}_choice_{i + 1}";
            }

            if (!choiceIds.Add(choice.ChoiceId))
            {
                Debug.LogError(
                    $"Event '{definition.Id}' has duplicate ChoiceId " +
                    $"'{choice.ChoiceId}'."
                );
                return;
            }

            if (!string.IsNullOrWhiteSpace(choice.FollowUpEventId) &&
                choice.FollowUpDelayDays < 1)
            {
                Debug.LogError(
                    $"Choice '{choice.ChoiceId}' must delay its follow-up " +
                    "by at least one operating day."
                );
                return;
            }

            if (choice.Consequences == null)
            {
                choice.Consequences = new List<EventConsequence>();
            }

            if (choice.FollowUps == null)
            {
                choice.FollowUps = new List<EventFollowUpContentDefinition>();
            }

            if (choice.FollowUps.Count > 0 && choice.FollowUpDelayDays < 1)
            {
                Debug.LogError($"Choice '{choice.ChoiceId}' must have a follow-up delay " +
                    "of at least one operating day."
                );

                return;
            }

            for (int j = 0; j < choice.FollowUps.Count; j++)
            {
                EventFollowUpContentDefinition followUp = choice.FollowUps[j];

                if (followUp == null || string.IsNullOrWhiteSpace(followUp.EventId))
                {
                    Debug.LogError(
                        $"Choice '{choice.ChoiceId}' contains a follow-up " +
                        "without an EventId."
                    );

                    return;
                }

                if (followUp.Conditions == null)
                {
                    followUp.Conditions = new List<EventTriggerCondition>();
                }

                // An empty condition list is a fallback branch. It must be last,
                // or it would always match before later conditional branches.
                if (followUp.Conditions.Count == 0 && j != choice.FollowUps.Count - 1)
                {
                    Debug.LogError(
                        $"Choice '{choice.ChoiceId}' has a fallback branch " +
                        "before the end of its FollowUps list."
                    );

                    return;
                }

                foreach (EventTriggerCondition condition in followUp.Conditions)
                {
                    if (condition == null ||
                        !IsSupportedNumericProperty(condition.Property))
                    {
                        Debug.LogError(
                            $"Follow-up '{followUp.EventId}' on choice " +
                            $"'{choice.ChoiceId}' has an unsupported condition property."
                        );

                        return;
                    }

                    if (!Enum.TryParse<EventConditionOperator>(
                            condition.Operator,
                            true,
                            out _))
                    {
                        Debug.LogError(
                            $"Follow-up '{followUp.EventId}' on choice " +
                            $"'{choice.ChoiceId}' has an invalid condition operator."
                        );

                        return;
                    }
                }
            }
        }

        if (!registeredIds.Add(definition.Id))
        {
            Debug.LogError(
                $"Duplicate event content ID: '{definition.Id}'."
            );
            return;
        }

        definitionsById.Add(definition.Id, definition);
    }

    public bool HasEnabledContentForId(string eventId)
    {
        return !string.IsNullOrWhiteSpace(eventId) && definitionsById.TryGetValue(eventId, out EventContentDefinition definition) && definition.Enabled;
    }

    public void ValidateFollowUpReferences()
    {
        RemoveInvalidFollowUpReferences();

        List<FollowUpEdge> edges = CollectFollowUpEdges();

        Dictionary<string, List<FollowUpEdge>> graph = BuildFollowUpGraph(edges);

        Dictionary<string, int> visitState = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        List<FollowUpEdge> cyclicEdges = new List<FollowUpEdge>();

        // Visit every event, including events that aren't currently scheduled.
        foreach (string eventId in definitionsById.Keys)
        {
            if (!visitState.ContainsKey(eventId))
            {
                FindCycleEdges(eventId, graph, visitState, cyclicEdges);
            }
        }

        // Remove only the edges that close cycles. Other valid branches
        // remain usable.
        foreach (FollowUpEdge edge in cyclicEdges)
        {
            Debug.LogError(
                $"[EventCatalog] Circular event chain detected: " +
                $"'{edge.Source.Id}' -> '{edge.TargetId}'. " +
                "This follow-up link has been disabled."
            );

            RemoveFollowUpEdge(edge);
        }

        // Rebuild the graph after the invalid links have been removed.
        edges = CollectFollowUpEdges();
        graph = BuildFollowUpGraph(edges);

        WarnAboutUnreachableEvents(graph);
    }

    private void RemoveInvalidFollowUpReferences()
    {
        foreach (EventContentDefinition definition in definitionsById.Values)
        {
            if (definition.Choices == null)
                continue;

            foreach (EventContentChoice choice in definition.Choices)
            {
                if (choice.FollowUps != null &&
                    choice.FollowUps.Count > 0)
                {
                    for (int i = choice.FollowUps.Count - 1; i >= 0; i--)
                    {
                        EventFollowUpContentDefinition followUp = choice.FollowUps[i];

                        if (followUp == null ||
                            string.IsNullOrWhiteSpace(followUp.EventId))
                        {
                            Debug.LogError(
                                $"[EventCatalog] Event '{definition.Id}', " +
                                $"choice '{choice.ChoiceId}', contains an " +
                                "invalid follow-up entry. It has been removed."
                            );

                            choice.FollowUps.RemoveAt(i);
                            continue;
                        }

                        if (!definitionsById.TryGetValue(
                                followUp.EventId,
                                out EventContentDefinition target))
                        {
                            Debug.LogError(
                                $"[EventCatalog] Event '{definition.Id}', " +
                                $"choice '{choice.ChoiceId}', references " +
                                $"missing event '{followUp.EventId}'. " +
                                "That branch has been removed."
                            );

                            choice.FollowUps.RemoveAt(i);
                            continue;
                        }

                        if (!target.Enabled)
                        {
                            Debug.LogWarning(
                                $"[EventCatalog] Event '{definition.Id}', " +
                                $"choice '{choice.ChoiceId}', references " +
                                $"disabled event '{followUp.EventId}'. " +
                                "That branch has been removed."
                            );

                            choice.FollowUps.RemoveAt(i);
                        }
                    }

                    // The runtime prioritizes FollowUps when the list is
                    // populated. Do not accidentally activate a legacy
                    // FollowUpEventId if all new-format branches were removed.
                    if (choice.FollowUps.Count == 0)
                    {
                        choice.FollowUpEventId = string.Empty;
                    }
                }
                else if (!string.IsNullOrWhiteSpace(choice.FollowUpEventId))
                {
                    if (!definitionsById.TryGetValue(
                            choice.FollowUpEventId,
                            out EventContentDefinition target))
                    {
                        Debug.LogError(
                            $"[EventCatalog] Event '{definition.Id}', " +
                            $"choice '{choice.ChoiceId}', references missing " +
                            $"event '{choice.FollowUpEventId}'. " +
                            "That follow-up has been removed."
                        );

                        choice.FollowUpEventId = string.Empty;
                    }
                    else if (!target.Enabled)
                    {
                        Debug.LogWarning(
                            $"[EventCatalog] Event '{definition.Id}', " +
                            $"choice '{choice.ChoiceId}', references disabled " +
                            $"event '{choice.FollowUpEventId}'. " +
                            "That follow-up has been removed."
                        );

                        choice.FollowUpEventId = string.Empty;
                    }
                }
            }
        }
    }

    private List<FollowUpEdge> CollectFollowUpEdges()
    {
        List<FollowUpEdge> edges = new List<FollowUpEdge>();

        foreach (EventContentDefinition definition in definitionsById.Values)
        {
            if (definition.Choices == null)
                continue;

            foreach (EventContentChoice choice in definition.Choices)
            {
                if (choice == null)
                    continue;

                if (choice.FollowUps != null &&
                    choice.FollowUps.Count > 0)
                {
                    foreach (EventFollowUpContentDefinition followUp
                            in choice.FollowUps)
                    {
                        if (followUp == null ||
                            string.IsNullOrWhiteSpace(followUp.EventId))
                        {
                            continue;
                        }

                        edges.Add(new FollowUpEdge
                        {
                            Source = definition,
                            Choice = choice,
                            FollowUp = followUp,
                            TargetId = followUp.EventId,
                            IsLegacy = false
                        });
                    }
                }
                else if (!string.IsNullOrWhiteSpace(choice.FollowUpEventId))
                {
                    edges.Add(new FollowUpEdge
                    {
                        Source = definition,
                        Choice = choice,
                        TargetId = choice.FollowUpEventId,
                        IsLegacy = true
                    });
                }
            }
        }

        return edges;
    }

    private Dictionary<string, List<FollowUpEdge>> BuildFollowUpGraph(
        List<FollowUpEdge> edges)
    {
        Dictionary<string, List<FollowUpEdge>> graph =
            new Dictionary<string, List<FollowUpEdge>>(
                StringComparer.OrdinalIgnoreCase
            );

        foreach (FollowUpEdge edge in edges)
        {
            if (!graph.TryGetValue(
                    edge.Source.Id,
                    out List<FollowUpEdge> outgoing))
            {
                outgoing = new List<FollowUpEdge>();
                graph.Add(edge.Source.Id, outgoing);
            }

            outgoing.Add(edge);
        }

        return graph;
    }

    private void FindCycleEdges(
        string eventId,
        Dictionary<string, List<FollowUpEdge>> graph,
        Dictionary<string, int> visitState,
        List<FollowUpEdge> cyclicEdges)
    {
        // 1 = currently visiting, 2 = fully visited.
        visitState[eventId] = 1;

        if (graph.TryGetValue(
                eventId,
                out List<FollowUpEdge> outgoing))
        {
            foreach (FollowUpEdge edge in outgoing)
            {
                if (!definitionsById.ContainsKey(edge.TargetId))
                    continue;

                if (!visitState.TryGetValue(
                        edge.TargetId,
                        out int targetState))
                {
                    FindCycleEdges(
                        edge.TargetId,
                        graph,
                        visitState,
                        cyclicEdges
                    );
                }
                else if (targetState == 1)
                {
                    // This edge points back into the active traversal path.
                    cyclicEdges.Add(edge);
                }
            }
        }

        visitState[eventId] = 2;
    }

    private void RemoveFollowUpEdge(FollowUpEdge edge)
    {
        if (edge.IsLegacy)
        {
            if (edge.Choice.FollowUpEventId == edge.TargetId)
            {
                edge.Choice.FollowUpEventId = string.Empty;
            }

            return;
        }

        if (edge.Choice.FollowUps == null)
            return;

        edge.Choice.FollowUps.Remove(edge.FollowUp);

        if (edge.Choice.FollowUps.Count == 0)
        {
            edge.Choice.FollowUpEventId = string.Empty;
        }
    }

    private void WarnAboutUnreachableEvents(
        Dictionary<string, List<FollowUpEdge>> graph)
    {
        HashSet<string> reachable =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Queue<string> queue = new Queue<string>();

        // Seed the traversal with events that can be started by a schedule.
        foreach (EventDefinition schedule in schedulingDefinitions)
        {
            if (!string.IsNullOrWhiteSpace(schedule.EventId) &&
                definitionsById.TryGetValue(
                    schedule.EventId,
                    out EventContentDefinition directlyScheduled) &&
                directlyScheduled.Enabled &&
                reachable.Add(directlyScheduled.Id))
            {
                queue.Enqueue(directlyScheduled.Id);
            }
        }

        // Follow the graph from scheduled roots.
        while (queue.Count > 0)
        {
            string sourceId = queue.Dequeue();

            if (!graph.TryGetValue(
                    sourceId,
                    out List<FollowUpEdge> outgoing))
            {
                continue;
            }

            foreach (FollowUpEdge edge in outgoing)
            {
                if (definitionsById.TryGetValue(
                        edge.TargetId,
                        out EventContentDefinition target) &&
                    target.Enabled &&
                    reachable.Add(target.Id))
                {
                    queue.Enqueue(target.Id);
                }
            }
        }

        foreach (EventContentDefinition definition in definitionsById.Values)
        {
            if (definition.Enabled && !reachable.Contains(definition.Id))
            {
                Debug.LogWarning(
                    $"[EventCatalog] Event '{definition.Id}' is enabled " +
                    "but has no path from a schedule. It may be unused content."
                );
            }
        }
    }


    public bool TryCreateEventById(
        string eventId,
        Jeepney target,
        out GameEvent gameEvent)
    {
        gameEvent = null;

        if (string.IsNullOrWhiteSpace(eventId) ||
            !definitionsById.TryGetValue(
                eventId,
                out EventContentDefinition definition) ||
            !definition.Enabled)
        {
            return false;
        }

        return TryBuildGameEvent(definition, target, out gameEvent);
    }

    private bool TryBuildGameEvent(EventContentDefinition definition, Jeepney target, out GameEvent gameEvent)
    {
        gameEvent = null;

        if (!Enum.TryParse<EventCategory>(
                definition.Category,
                true,
                out EventCategory category))
        {
            return false;
        }

        string targetId = target != null ? target.Id : "global";

        EventUrgency urgency;

        if (!Enum.TryParse(definition.Urgency, true, out urgency))
            urgency = EventUrgency.Normal;

        gameEvent = new GameEvent
        {
            Id = $"{definition.Id}_{targetId}",
            Category = category,
            Title = ApplyTokens(definition.Title, target),
            Description = ApplyTokens(definition.Description, target),
            TargetJeepney = target,
            Choices = new List<EventChoice>(),
            Urgency = urgency,
            ResponseWindowMinutes = Mathf.Max(0, definition.ResponseWindowMinutes),
            TimeoutConsequences = new List<EventConsequence>()
        };

        if (definition.TimeoutConsequences != null)
        {
            foreach (EventConsequence consequence in definition.TimeoutConsequences)
            {
                if (consequence == null)
                    continue;

                gameEvent.TimeoutConsequences.Add(CloneConsequence(consequence));
            }
        }

        foreach (EventContentChoice contentChoice in definition.Choices)
        {
            EventChoice choice = new EventChoice
            {
                ChoiceId = contentChoice.ChoiceId,
                Text = ApplyTokens(contentChoice.Text, target),
                Summary = ApplyTokens(contentChoice.Summary, target),
                HandlingTimeMinutes = Mathf.Max(0, contentChoice.HandlingTimeMinutes),

                FollowUpEventId = contentChoice.FollowUpEventId,
                FollowUpDelayDays = contentChoice.FollowUpDelayDays,

                Consequences = new List<EventConsequence>(),
                FollowUps = new List<EventFollowUp>(),
            };

            if (contentChoice.FollowUps != null && contentChoice.FollowUps.Count > 0)
            {
                foreach (EventFollowUpContentDefinition contentFollowUp in contentChoice.FollowUps)
                {
                    EventFollowUp runtimeFollowUp = new EventFollowUp
                    {
                        EventId = contentFollowUp.EventId,
                        Conditions = new List<EventTriggerCondition>()
                    };

                    if (contentFollowUp.Conditions != null)
                    {
                        foreach (EventTriggerCondition condition
                                in contentFollowUp.Conditions)
                        {
                            runtimeFollowUp.Conditions.Add(
                                new EventTriggerCondition
                                {
                                    Property = condition.Property,
                                    Operator = condition.Operator,
                                    Value = condition.Value
                                }
                            );
                        }
                    }

                    choice.FollowUps.Add(runtimeFollowUp);
                }
            }
            else if (!string.IsNullOrWhiteSpace(contentChoice.FollowUpEventId))
            {
                // Convert old single-follow-up content into the new runtime format.
                choice.FollowUps.Add(new EventFollowUp
                {
                    EventId = contentChoice.FollowUpEventId,
                    Conditions = new List<EventTriggerCondition>()
                });
            }
            
            foreach (EventConsequence consequence in contentChoice.Consequences)
            {
                if (consequence == null)
                    continue;
                
                if (target == null && HasVehicleSpecificConsequence(consequence))
                {
                    Debug.LogError(
                        $"Global event '{definition.Id}' contains a " +
                        "vehicle-specific consequence. Use a campaign-level " +
                        "consequence instead."
                    );

                    gameEvent = null;
                    return false;
                }

                choice.Consequences.Add(new EventConsequence {
                    CapitalChange = consequence.CapitalChange,
                    ConditionChange = consequence.ConditionChange,
                    TrustChange = consequence.TrustChange,
                    FleetDriverTrustChange = consequence.FleetDriverTrustChange,
                    FatigueChange = consequence.FatigueChange,
                    PermanentlyLoseVehicle = consequence.PermanentlyLoseVehicle,
                    VehicleLossReason = consequence.VehicleLossReason,
                    DriverResigns = consequence.DriverResigns,
                    TemporaryUnavailableDays = consequence.TemporaryUnavailableDays,
                    TemporaryUnavailableActivationDelayDays = consequence.TemporaryUnavailableActivationDelayDays,
                    TemporaryUnavailableReason = consequence.TemporaryUnavailableReason,
                    FleetSuspensionDays = consequence.FleetSuspensionDays,
                    FleetSuspensionReason = consequence.FleetSuspensionReason,
                    RegulatoryPressureChange = consequence.RegulatoryPressureChange,
                    ModernizationReadinessChange = consequence.ModernizationReadinessChange
                });
            }

            gameEvent.Choices.Add(choice);
        }

        return gameEvent.Choices.Count > 0;
    }

    private static EventConsequence CloneConsequence(EventConsequence consequence)
    {
        return new EventConsequence
        {
            CapitalChange = consequence.CapitalChange,
            ConditionChange = consequence.ConditionChange,
            TrustChange = consequence.TrustChange,
            FleetDriverTrustChange = consequence.FleetDriverTrustChange,
            FatigueChange = consequence.FatigueChange,

            PermanentlyLoseVehicle = consequence.PermanentlyLoseVehicle,
            VehicleLossReason = consequence.VehicleLossReason,
            DriverResigns = consequence.DriverResigns,

            TemporaryUnavailableDays = consequence.TemporaryUnavailableDays,
            TemporaryUnavailableActivationDelayDays = consequence.TemporaryUnavailableActivationDelayDays,
            TemporaryUnavailableReason = consequence.TemporaryUnavailableReason,

            FleetSuspensionDays = consequence.FleetSuspensionDays,
            FleetSuspensionReason = consequence.FleetSuspensionReason,
            RegulatoryPressureChange = consequence.RegulatoryPressureChange,
            ModernizationReadinessChange = consequence.ModernizationReadinessChange
        };
    }

    private static EventContentDefinition SelectByWeight(
        List<EventContentDefinition> definitions)
    {
        float totalWeight = 0f;

        foreach (EventContentDefinition definition in definitions)
            totalWeight += definition.ContentWeight;

        if (totalWeight <= 0f)
            return null;

        float roll = UnityEngine.Random.value * totalWeight;

        foreach (EventContentDefinition definition in definitions)
        {
            roll -= definition.ContentWeight;

            if (roll <= 0f)
                return definition;
        }

        // Protect against floating-point edge cases.
        return definitions[definitions.Count - 1];
    }

    private static string ApplyTokens(string text, Jeepney target)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        string driverName =
            target != null && target.AssignedDriver != null
                ? target.AssignedDriver.Name
                : "the driver";

        string jeepneyName =
            target != null
                ? target.Name
                : "the jeepney";

        return text
            .Replace("{DriverName}", driverName)
            .Replace("{JeepneyName}", jeepneyName);
    }

    private static bool HasVehicleSpecificConsequence(EventConsequence consequence)
    {
        return
            consequence.ConditionChange != 0 ||
            consequence.TrustChange != 0 ||
            consequence.FatigueChange != 0 ||
            consequence.PermanentlyLoseVehicle ||
            consequence.DriverResigns ||
            consequence.TemporaryUnavailableDays > 0;
    }
}