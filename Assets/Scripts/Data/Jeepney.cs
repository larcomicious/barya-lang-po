using System;
using System.Runtime.CompilerServices;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;
public enum JeepCondition
{
    Excellent, 
    Good, 
    Fair, 
    Poor, 
    Critical
}

[Serializable]
public class Jeepney : INotifyBindablePropertyChanged
{
    private string id;
    private string name;
    // public int OperatingBudget;
    private int maintenanceCost;
    private MaintenanceTier maintenanceTier;
    private float conditionValue;
    public float ConditionWearMultiplier;
    private Driver assignedDriver;
    public float EarningsChance;
    public int EarningsVarianceMin;
    public int EarningsVarianceMax;
    private int currentEarnings;

    public event EventHandler<BindablePropertyChangedEventArgs> propertyChanged;

    [CreateProperty]
    public string Name
    {
        get => name;
        set => name = value;
    }

    [CreateProperty]
    public float ConditionValue
    {
        get => conditionValue;
        private set
        {
            if (Mathf.Approximately(conditionValue, value))
                return;

            conditionValue = value;
            Notify();
            Notify(nameof(Condition));
        }
    }
    [CreateProperty]
    public int MaintenanceCost
    {
        get => maintenanceCost;
        private set
        {
            if (maintenanceCost == value)
                return;

            maintenanceCost = value;
            Notify();
        }
    }
    [CreateProperty]
    public MaintenanceTier MaintenanceTier
    {
        get => maintenanceTier;
        private set
        {
            if (maintenanceTier == value)
                return;

            maintenanceTier = value;
            Notify();
        }
    }
    [CreateProperty]
    public int CurrentEarnings
    {
        get => currentEarnings;
        private set
        {
            if (currentEarnings == value)
                return;

            currentEarnings = value;
            Notify();
        }
    }

    [CreateProperty]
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
    [CreateProperty]
    public Driver AssignedDriver
    {
        get => assignedDriver;
        private set
        {
            if (assignedDriver == value)
                return;

            assignedDriver = value;
            Notify();
        }
    }

    private void Notify(
        [CallerMemberName] string property = "")
    {
        propertyChanged?.Invoke(
            this,
            new BindablePropertyChangedEventArgs(property)
        );
    }

    public Jeepney(string id, string name)
    {
        this.id = id;
        this.name = name;

        // OperatingBudget = 500;
        SetMaintenanceTier(MaintenanceTier.Standard);

        // Condition = JeepCondition.Good;

        EarningsChance = 1.0f;

        currentEarnings = 0;

        ConditionWearMultiplier = 2.5f;

        EarningsVarianceMin = -5;
        EarningsVarianceMax = 5;

        conditionValue = 100f;
    }

    public void SetDriver(Driver driver)
    {
        assignedDriver = driver;
    }

    // prototype balancing values
    public void SetMaintenanceTier(MaintenanceTier tier)
    {
        MaintenanceTier = tier;

        switch (tier)
        {
            case MaintenanceTier.Minimal:
                maintenanceCost = 500;
                ConditionWearMultiplier = 1.5f;
                EarningsVarianceMin = -10;
                EarningsVarianceMax = 10;
                break;

            case MaintenanceTier.Basic:
                maintenanceCost = 750;
                ConditionWearMultiplier = 1.15f;
                EarningsVarianceMin = -5;
                EarningsVarianceMax = 5;
                break;

            case MaintenanceTier.Standard:
                maintenanceCost = 1000;
                ConditionWearMultiplier = 0.85f;
                EarningsVarianceMin = 0;
                EarningsVarianceMax = 10;
                break;

            case MaintenanceTier.Preventative:
                maintenanceCost = 1500;
                ConditionWearMultiplier = 0.6f;
                EarningsVarianceMin = 0;
                EarningsVarianceMax = 5;
                break;
        }
    }

    public string GetMaintenanceTierName()
    {
        switch (maintenanceTier)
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
            currentEarnings += 60 + UnityEngine.Random.Range(EarningsVarianceMin, EarningsVarianceMax); // base fare of 60 with some random variation
        }
    }

    public int PayOutEarnings()
    {
        int Earnings = CurrentEarnings;
        currentEarnings = 0; 
        
        return Earnings;
    }

    // returns amount of condition lost
    public float DegradeJeep()
    {
        if (conditionValue <= 0f)
            return 0f;

        float oldValue = conditionValue;

        float randomRoll = UnityEngine.Random.Range(1f, 5f);

        float damage = randomRoll * ConditionWearMultiplier;

        conditionValue = UnityEngine.Mathf.Clamp(
            conditionValue - damage,
            0f,
            100f
        );

        return oldValue - conditionValue;
    }

    // for events
    public void SetConditionValue(int value)
    {
        conditionValue = UnityEngine.Mathf.Clamp(value, 0f, 100f);
    }

    public void ChangeConditionBy(float amount)
    {
        conditionValue = UnityEngine.Mathf.Clamp(ConditionValue + amount, 0f, 100f);
    }
}

public class JeepneySnapshot
{
    public string Name;
    public float ConditionValue;
    public JeepCondition Condition;
    public string DriverName;
}
