using System.Collections.Generic;
using UnityEngine;

public class EventManager
{
    private readonly Dictionary<string, int> lastTriggeredDay = new();

    public bool TryGetReactiveEvent(Jeepney jeepney, int currentDay, out GameEvent gameEvent)
    {
        gameEvent = null;

        if (jeepney == null || jeepney.AssignedDriver == null)
            return false;
        
        string key = jeepney.Id;

        if (lastTriggeredDay.TryGetValue(key, out int lastDay))
        {
            if (lastDay == currentDay)
                return false;
        }

        int fatigue = jeepney.AssignedDriver.Fatigue;
        float drowsinessChance = 0f;

        if (fatigue >= 80)
        {
            drowsinessChance = 0.40f;
        }
        else if (fatigue >= 60)
        {
            drowsinessChance = 0.25f;
        }

        if (drowsinessChance > 0f && Random.value < drowsinessChance)
        {
            gameEvent = CreateDrowsinessEvent(jeepney);

            lastTriggeredDay[key] = currentDay;

            return true;
        }
        
        float mechanicalChance = 0f;

        float condition = jeepney.ConditionValue;

        if (condition <= 20)
        {
            mechanicalChance = 0.35f;
        }
        else if (condition <= 40)
        {
            mechanicalChance = 0.20f;
        }

        if (mechanicalChance > 0f && Random.value < mechanicalChance)
        {
            gameEvent = CreateMechanicalEvent(jeepney);

            lastTriggeredDay[key] = currentDay;

            return true;
        }

        return false;
    }

    private GameEvent CreateDrowsinessEvent(Jeepney jeepney)
    {
        GameEvent gameEvent = new GameEvent
        {
            Id = $"driver_drowsiness_{jeepney.Id}",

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

    private bool ShouldResign(Jeepney jeepney)
    {
        Driver driver = jeepney.AssignedDriver;

        return driver.Fatigue >= 90 && driver.Trust <= 10;
    }

    public bool TryGetDriverAttritionEvent(Jeepney jeepney,int currentDay,out GameEvent gameEvent)
    {
        gameEvent = null;

        if (jeepney == null)
            return false;

        if (jeepney.IsPermanentlyLost)
            return false;

        if (jeepney.AssignedDriver == null)
            return false;

        Driver driver = jeepney.AssignedDriver;

        if (driver.HasResigned)
            return false;

        if (lastTriggeredDay.TryGetValue(jeepney.Id + "_driver",out int lastDay))
        {
            if (lastDay == currentDay)
                return false;
        }

        if (driver.Fatigue < 90)
            return false;

        if (driver.Trust > 10)
            return false;

        gameEvent = CreateDriverResignationEvent(jeepney);

        lastTriggeredDay[jeepney.Id + "_driver"] = currentDay;

        return true;
    }
}