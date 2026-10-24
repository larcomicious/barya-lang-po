using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EventCatalogFile
{
    public int SchemaVersion = 1;
    public List<EventContentDefinition> Events =
        new List<EventContentDefinition>();
}

[Serializable]
public class EventContentDefinition
{
    public string Id;
    public string Type;
    public string Category;

    public string Title;
    public string Description;

    public bool IsEmergency;
    public bool Enabled = true;
    public float ContentWeight = 1f;

    public List<EventContentChoice> Choices =
        new List<EventContentChoice>();
}

[Serializable]
public class EventContentChoice
{
    public string Text;
    public string Summary;

    public List<EventConsequence> Consequences =
        new List<EventConsequence>();
}

public sealed class EventContentCatalog
{
    private const string ResourcePath = "Events/EventCatalog";

    private readonly Dictionary<GameEventType, List<EventContentDefinition>>
        definitionsByType =
            new Dictionary<GameEventType, List<EventContentDefinition>>();

    private readonly HashSet<string> registeredIds =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public static EventContentCatalog LoadFromResources()
    {
        EventContentCatalog catalog = new EventContentCatalog();

        TextAsset jsonAsset = Resources.Load<TextAsset>(ResourcePath);

        if (jsonAsset == null)
        {
            Debug.LogWarning(
                $"Event catalog not found at Resources/{ResourcePath}.json. " +
                "Existing hardcoded event definitions will remain available."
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
            Debug.LogError(
                $"Failed to read event catalog: {exception.Message}"
            );

            return catalog;
        }

        if (file == null || file.Events == null)
        {
            Debug.LogError(
                "Event catalog is invalid or does not contain an Events list."
            );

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

        foreach (EventContentDefinition definition in file.Events)
        {
            catalog.RegisterDefinition(definition);
        }

        Debug.Log(
            $"Loaded {catalog.registeredIds.Count} event content definition(s)."
        );

        return catalog;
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

        if (!Enum.TryParse<GameEventType>(
                definition.Type,
                true,
                out GameEventType type))
        {
            Debug.LogError(
                $"Event '{definition.Id}' has an unknown Type: " +
                $"'{definition.Type}'."
            );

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
            Debug.LogError(
                $"Event '{definition.Id}' has no title."
            );

            return;
        }

        if (definition.Choices == null ||
            definition.Choices.Count == 0)
        {
            Debug.LogError(
                $"Event '{definition.Id}' has no choices."
            );

            return;
        }

        if (definition.ContentWeight < 0f)
        {
            Debug.LogError(
                $"Event '{definition.Id}' has a negative ContentWeight."
            );

            return;
        }

        foreach (EventContentChoice choice in definition.Choices)
        {
            if (choice == null ||
                string.IsNullOrWhiteSpace(choice.Text))
            {
                Debug.LogError(
                    $"Event '{definition.Id}' contains a choice with no text."
                );

                return;
            }

            if (choice.Consequences == null)
            {
                choice.Consequences = new List<EventConsequence>();
            }
        }

        if (!registeredIds.Add(definition.Id))
        {
            Debug.LogError(
                $"Duplicate event content ID: '{definition.Id}'."
            );

            return;
        }

        if (!definitionsByType.TryGetValue(
                type,
                out List<EventContentDefinition> definitions))
        {
            definitions = new List<EventContentDefinition>();
            definitionsByType.Add(type, definitions);
        }

        definitions.Add(definition);
    }

    public bool HasDefinitionsForType(GameEventType type)
    {
        return definitionsByType.ContainsKey(type);
    }

    public bool HasEnabledContentForType(GameEventType type)
    {
        if (!definitionsByType.TryGetValue(
                type,
                out List<EventContentDefinition> definitions))
        {
            return false;
        }

        foreach (EventContentDefinition definition in definitions)
        {
            if (definition.Enabled && definition.ContentWeight > 0f)
                return true;
        }

        return false;
    }

    public bool TryCreateEvent(
        GameEventType type,
        Jeepney target,
        out GameEvent gameEvent)
    {
        gameEvent = null;

        if (!definitionsByType.TryGetValue(
                type,
                out List<EventContentDefinition> definitions))
        {
            return false;
        }

        List<EventContentDefinition> eligible =
            new List<EventContentDefinition>();

        foreach (EventContentDefinition definition in definitions)
        {
            if (definition.Enabled && definition.ContentWeight > 0f)
                eligible.Add(definition);
        }

        if (eligible.Count == 0)
            return false;

        EventContentDefinition selected = SelectByWeight(eligible);

        if (selected == null)
            return false;

        if (!Enum.TryParse<EventCategory>(
                selected.Category,
                true,
                out EventCategory category))
        {
            return false;
        }

        string targetId = target != null ? target.Id : "global";

        gameEvent = new GameEvent
        {
            Id = $"{selected.Id}_{targetId}",
            Type = type,
            Category = category,
            Title = ApplyTokens(selected.Title, target),
            Description = ApplyTokens(selected.Description, target),
            IsEmergency = selected.IsEmergency,
            TargetJeepney = target,
            Choices = new List<EventChoice>()
        };

        foreach (EventContentChoice contentChoice in selected.Choices)
        {
            EventChoice choice = new EventChoice
            {
                Text = ApplyTokens(contentChoice.Text, target),
                Summary = ApplyTokens(contentChoice.Summary, target),
                Consequences = new List<EventConsequence>()
            };

            foreach (EventConsequence consequence in contentChoice.Consequences)
            {
                if (consequence == null)
                    continue;

                // Copy the data so runtime events don't share mutable
                // consequence objects with the catalog.
                choice.Consequences.Add(new EventConsequence
                {
                    CapitalChange = consequence.CapitalChange,
                    ConditionChange = consequence.ConditionChange,
                    TrustChange = consequence.TrustChange,
                    FatigueChange = consequence.FatigueChange,
                    PermanentlyLoseVehicle =
                        consequence.PermanentlyLoseVehicle,
                    VehicleLossReason = consequence.VehicleLossReason,
                    DriverResigns = consequence.DriverResigns,
                    RegulatoryPressureChange =
                        consequence.RegulatoryPressureChange,
                    ModernizationReadinessChange =
                        consequence.ModernizationReadinessChange
                });
            }

            gameEvent.Choices.Add(choice);
        }

        return true;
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
}