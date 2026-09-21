using System.Collections.Generic;
using UnityEngine;

public class EventManager
{
    private class EventCandidate
    {
        public Jeepney Jeepney;
        public GameEventType Type;
        public float Weight;
    }
    private readonly Dictionary<string, int> lastTriggeredDayByJeep = new();

    private readonly Dictionary<string, int> weeklyTriggerCounts = new();

    private int currentWeek;

    private readonly List<EventDefinition> eventDefinitions = new();

    private GameSessionData session;

    public EventManager(GameSessionData gameSession)
    {
        session = gameSession;

        InitializeEventDefinitions();
    }

    private void InitializeEventDefinitions()
    {
        eventDefinitions.Clear();

        eventDefinitions.Add(
            new EventDefinition
            {
                Type = GameEventType.Drowsiness,
                Category = EventCategory.Driver,

                MinimumWeek = 1,
                MaximumWeek = 6,

                MaximumOccurrencesPerWeek = 1,

                BaseWeight = 1f
            }
        );

        eventDefinitions.Add(
            new EventDefinition
            {
                Type = GameEventType.Mechanical,
                Category = EventCategory.Mechanical,

                MinimumWeek = 1,
                MaximumWeek = 6,

                MaximumOccurrencesPerWeek = 2,

                BaseWeight = 1f
            }
        );

        eventDefinitions.Add(
            new EventDefinition
            {
                Type = GameEventType.LTFRBCheckpoint,
                Category = EventCategory.Regulatory,

                MinimumWeek = 2,
                MaximumWeek = 6,

                MinimumRegulatoryPressure = 10,

                IndependentOnly = true,

                MaximumOccurrencesPerWeek = 2,

                BaseWeight = 1.5f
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
    public void BeginWeek(int week)
    {
        currentWeek = week;

        lastTriggeredDayByJeep.Clear();
        weeklyTriggerCounts.Clear();
    }

    private string GetEventKey(
        Jeepney jeepney,
        GameEventType type)
    {
        return $"{currentWeek}:{jeepney.Id}:{type}";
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

    private int GetMaximumWeeklyOccurrences(
        GameEventType type)
    {
        switch (type)
        {
            case GameEventType.Drowsiness:
                return 1;

            case GameEventType.DriverAttrition:
                return 1;

            case GameEventType.Mechanical:
                return 2;

            default:
                return 2;
        }
    }

    private bool CanTriggerType(
        Jeepney jeepney,
        GameEventType type,
        int currentDay)
    {
        if (jeepney == null)
            return false;

        if (jeepney.IsPermanentlyLost)
            return false;

        if (jeepney.AssignedDriver == null)
            return false;

        if (jeepney.AssignedDriver.HasResigned)
            return false;

        if (HasTriggeredToday(
                jeepney,
                currentDay))
        {
            return false;
        }

        int occurrences =
            GetWeeklyTriggerCount(
                jeepney,
                type);

        if (occurrences >=
            GetMaximumWeeklyOccurrences(type))
        {
            return false;
        }

        return true;
    }

    private bool IsDefinitionEligible(EventDefinition definition)
    {
        if (session.CurrentWeek < definition.MinimumWeek)
        {
            return false;
        }

        if (session.CurrentWeek > definition.MaximumWeek)
        {
            return false;
        }

        if (session.RegulatoryPressure <definition.MinimumRegulatoryPressure)
        {
            return false;
        }

        if (session.RegulatoryPressure > definition.MaximumRegulatoryPressure)
        {
            return false;
        }

        if (definition.IndependentOnly && session.ConsolidationStatus != ConsolidationStatus.Independent)
        {
            return false;
        }

        if (definition.CooperativeOnly && session.ConsolidationStatus != ConsolidationStatus.CooperativeMember)
        {
            return false;
        }

        return true;
    }

    private float GetWeight(EventDefinition definition) // for regulatory events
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

        return weight;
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

    public bool TryGetEvent(List<Jeepney> fleet,int currentDay,int difficultyLevel,out GameEvent gameEvent)
    {
        gameEvent = null;

        List<EventCandidate> candidates = new List<EventCandidate>();

        foreach (Jeepney jeepney in fleet)
        {
            if (jeepney == null)
                continue;

            if (!jeepney.IsOperational())
                continue;

            /*
            * DRIVER DROWSINESS
            */
            Driver driver = jeepney.AssignedDriver;

            if (driver != null && driver.Fatigue >= 60 && CanTriggerType(jeepney,GameEventType.Drowsiness,currentDay))
            {
                float fatigueWeight = Mathf.InverseLerp(60f, 100f,
                        driver.Fatigue
                    );

                float weight =
                    0.5f +
                    fatigueWeight * 2f;

                candidates.Add(new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.Drowsiness,
                        Weight = weight
                    }
                );
            }

            /*
            * MECHANICAL TROUBLE
            */
            float condition = jeepney.ConditionValue;

            if (condition <= 40 && CanTriggerType(jeepney, GameEventType.Mechanical, currentDay))
            {
                float conditionWeight = Mathf.InverseLerp(40f,0f,condition);

                float weight = 0.5f + conditionWeight * 2f;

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
            if (driver != null && driver.Fatigue >= 90 && driver.Trust <= 10 && CanTriggerType(jeepney, GameEventType.DriverAttrition, currentDay))
            {
                candidates.Add(new EventCandidate
                    {
                        Jeepney = jeepney,
                        Type = GameEventType.DriverAttrition,
                        Weight = 100f
                    }
                );
            }
        }

        if (candidates.Count == 0)
            return false;

        EventCandidate selected = SelectWeightedCandidate(candidates);

        if (selected == null)
            return false;

        gameEvent = CreateEvent(selected.Jeepney, selected.Type);

        if (gameEvent == null)
            return false;

        RecordTriggeredEvent(selected.Jeepney, selected.Type, currentDay);

        return true;
    }

    private EventCandidate SelectWeightedCandidate(List<EventCandidate> candidates)
    {
        float totalWeight = 0f;

        foreach (EventCandidate candidate in candidates)
        {
            totalWeight += Mathf.Max(0f, candidate.Weight);
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;

        foreach (EventCandidate candidate in candidates)
        {
            roll -= candidate.Weight;

            if (roll <= 0f)
                return candidate;
        }

        return candidates[candidates.Count - 1];
    }

    // 1. Add event type
    // 2. Add definition
    // 3. Write CreateXEvent()
    // 4. Add one factory switch case
    private GameEvent CreateEvent(Jeepney jeepney, GameEventType type)
    {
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

            IsEmergency = true,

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

            IsEmergency = true,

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
                Id = $"driver_resignation_{jeepney.Id}",

                Type = GameEventType.DriverAttrition,
                
                Title = "Driver Resignation",

                Description = severe ? $"{driver.Name} says they can no longer " + "continue under the current working conditions." : $"{driver.Name} says they need a break. Fatigue is catching up",

                TargetJeepney = jeepney,

                IsEmergency = false,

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

            IsEmergency = false,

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

            IsEmergency = false,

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
    public GameEventType Type;
    public EventCategory Category;

    public int MinimumWeek;
    public int MaximumWeek;

    public int MinimumRegulatoryPressure;
    public int MaximumRegulatoryPressure;

    public bool IndependentOnly;
    public bool CooperativeOnly;

    public bool Guaranteed;
    
    public int MaximumOccurrencesPerWeek;

    public float BaseWeight;
}
