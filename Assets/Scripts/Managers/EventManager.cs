using System.Collections.Generic;
using UnityEngine;

public class EventManager
{
    private readonly Dictionary<string, int>
        lastTriggeredDay = new();

    public bool TryGetReactiveEvent(
        Jeepney jeepney,
        int currentDay,
        out GameEvent gameEvent)
    {
        gameEvent = null;

        if (jeepney == null ||
            jeepney.AssignedDriver == null)
        {
            return false;
        }

        string key =
            jeepney.Id;

        if (lastTriggeredDay.TryGetValue(
                key,
                out int lastDay))
        {
            if (lastDay == currentDay)
                return false;
        }

        int fatigue =
            jeepney.AssignedDriver.Fatigue;

        float drowsinessChance = 0f;

        if (fatigue >= 85)
        {
            drowsinessChance = 0.40f;
        }
        else if (fatigue >= 70)
        {
            drowsinessChance = 0.25f;
        }

        if (drowsinessChance > 0f &&
            Random.value < drowsinessChance)
        {
            gameEvent =
                CreateDrowsinessEvent(
                    jeepney
                );

            lastTriggeredDay[key] =
                currentDay;

            return true;
        }

        float mechanicalChance = 0f;

        float condition =
            jeepney.ConditionValue;

        if (condition <= 25)
        {
            mechanicalChance = 0.35f;
        }
        else if (condition <= 40)
        {
            mechanicalChance = 0.20f;
        }

        if (mechanicalChance > 0f &&
            Random.value < mechanicalChance)
        {
            gameEvent =
                CreateMechanicalEvent(
                    jeepney
                );

            lastTriggeredDay[key] =
                currentDay;

            return true;
        }

        return false;
    }

    private GameEvent CreateDrowsinessEvent(
        Jeepney jeepney)
    {
        GameEvent gameEvent =
            new GameEvent();

        gameEvent.Id =
            $"driver_drowsiness_{jeepney.Id}";

        gameEvent.Title =
            "Driver Drowsiness";

        gameEvent.Description =
            $"{jeepney.AssignedDriver.Name} " +
            $"reports feeling dangerously tired " +
            $"while operating {jeepney.Name}.";

        gameEvent.TargetJeepney =
            jeepney;

        gameEvent.IsEmergency =
            true;

        gameEvent.Choices =
            new List<EventChoice>
            {
                new EventChoice
                {
                    Text =
                        "Pull Over and Rest",

                    Summary =
                        $"{jeepney.AssignedDriver.Name} " +
                        "was allowed to rest.",

                    Consequences =
                        new List<EventConsequence>
                        {
                            new EventConsequence
                            {
                                CapitalChange = -300,
                                FatigueChange = -25,
                                TrustChange = 5
                            }
                        }
                },

                new EventChoice
                {
                    Text =
                        "Keep Running",

                    Summary =
                        $"{jeepney.Name} continued operating " +
                        "despite the driver's fatigue.",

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
            };

        return gameEvent;
    }

    private GameEvent CreateMechanicalEvent(
        Jeepney jeepney)
    {
        GameEvent gameEvent =
            new GameEvent();

        gameEvent.Id =
            $"mechanical_trouble_{jeepney.Id}";

        gameEvent.Title =
            "Mechanical Trouble";

        gameEvent.Description =
            $"{jeepney.Name} is showing signs of " +
            "serious mechanical trouble.";

        gameEvent.TargetJeepney =
            jeepney;

        gameEvent.IsEmergency =
            true;

        gameEvent.Choices =
            new List<EventChoice>
            {
                new EventChoice
                {
                    Text =
                        "Pay for Emergency Repair",

                    Summary =
                        $"{jeepney.Name} received an emergency repair.",

                    Consequences =
                        new List<EventConsequence>
                        {
                            new EventConsequence
                            {
                                CapitalChange = -600,
                                ConditionChange = 15
                            }
                        }
                },

                new EventChoice
                {
                    Text =
                        "Keep Operating",

                    Summary =
                        $"{jeepney.Name} continued operating " +
                        "despite the mechanical problem.",

                    Consequences =
                        new List<EventConsequence>
                        {
                            new EventConsequence
                            {
                                ConditionChange = -10,
                                FatigueChange = 5
                            }
                        }
                }
            };

        return gameEvent;
    }
}