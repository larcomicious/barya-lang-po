using System;
// using System.Runtime.CompilerServices;
using UnityEngine;
public enum JeepCondition
{
    Excellent, 
    Good, 
    Fair, 
    Poor, 
    Critical
}

[Serializable]
public class Jeepney
{
    private string id;
    private string name;
    public string Id => id;
    public string Name => name;
    public int MaintenanceCost;
    public MaintenanceTier MaintenanceTier;
    public float ConditionValue;
    public float ConditionWearMultiplier;
    public Driver AssignedDriver;
    public float EarningsChance;
    public int EarningsVarianceMin;
    public int EarningsVarianceMax;
    public int CurrentEarnings;

    public JeepCondition Condition
    {
        get
        {
            if (ConditionValue > 80f) return JeepCondition.Excellent;
            if (ConditionValue > 60f) return JeepCondition.Good;
            if (ConditionValue > 40f) return JeepCondition.Fair;
            if (ConditionValue > 20f) return JeepCondition.Poor;

            return JeepCondition.Critical;
        }
    }


    public Jeepney(string id, string name)
    {
        this.id = id;
        this.name = name;

        // OperatingBudget = 500;
        SetMaintenanceTier(MaintenanceTier.Standard);

        // Condition = JeepCondition.Good;

        EarningsChance = 1.0f;

        CurrentEarnings = 0;

        ConditionWearMultiplier = 2.5f;

        EarningsVarianceMin = -5;
        EarningsVarianceMax = 5;

        ConditionValue = 100f;
    }

    public void SetDriver(Driver driver)
    {
        AssignedDriver = driver;
    }

    // prototype balancing values
    public void SetMaintenanceTier(MaintenanceTier tier)
    {
        MaintenanceTier = tier;

        switch (tier)
        {
            case MaintenanceTier.Minimal:
                MaintenanceCost = 500;
                ConditionWearMultiplier = 1.5f;
                EarningsVarianceMin = -10;
                EarningsVarianceMax = 10;
                break;

            case MaintenanceTier.Basic:
                MaintenanceCost = 750;
                ConditionWearMultiplier = 1.15f;
                EarningsVarianceMin = -5;
                EarningsVarianceMax = 5;
                break;

            case MaintenanceTier.Standard:
                MaintenanceCost = 1000;
                ConditionWearMultiplier = 0.85f;
                EarningsVarianceMin = 0;
                EarningsVarianceMax = 10;
                break;

            case MaintenanceTier.Preventative:
                MaintenanceCost = 1500;
                ConditionWearMultiplier = 0.6f;
                EarningsVarianceMin = 0;
                EarningsVarianceMax = 5;
                break;
        }
    }

    public string GetMaintenanceTierName()
    {
        switch (MaintenanceTier)
        {
            case MaintenanceTier.Minimal:
                return "Minimal";
            case MaintenanceTier.Basic:
                return "Basic";
            case MaintenanceTier.Standard:
                return "Standard";
            case MaintenanceTier.Preventative:
                return "Preventative";
            default:
                return "Unknown";
        }
    }

    public void GenerateIncome()
    {
        float randomFactor = UnityEngine.Random.Range(0, 10);

        if (randomFactor/10.0f <= EarningsChance)
        {
            CurrentEarnings += 60 + UnityEngine.Random.Range(EarningsVarianceMin, EarningsVarianceMax); // base fare of 60 with some random variation
        }
    }

    public int PayOutEarnings()
    {
        int Earnings = CurrentEarnings;
        CurrentEarnings = 0; 
        
        return Earnings;
    }

    // returns amount of condition lost
    public float DegradeJeep()
    {
        if (ConditionValue <= 0f)
            return 0f;

        float oldValue = ConditionValue;

        float randomRoll = UnityEngine.Random.Range(1f, 5f);

        float damage = randomRoll * ConditionWearMultiplier;

        ConditionValue = UnityEngine.Mathf.Clamp(
            ConditionValue - damage,
            0f,
            100f
        );

        return oldValue - ConditionValue;
    }

    // for events
    public void SetConditionValue(int value)
    {
        ConditionValue = UnityEngine.Mathf.Clamp(value, 0f, 100f);
    }

    public void ChangeConditionBy(float amount)
    {
        ConditionValue = UnityEngine.Mathf.Clamp(ConditionValue + amount, 0f, 100f);
    }
}

[Serializable]
public class JeepneySnapshot
{
    public string Name;
    public float ConditionValue;
    public JeepCondition Condition;
    public string DriverName;
}
