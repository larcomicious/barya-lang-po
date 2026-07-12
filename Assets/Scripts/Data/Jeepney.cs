using System;
using System.Diagnostics;

[System.Serializable]

public enum JeepCondition
{
    Excellent, 
    Good, 
    Fair, 
    Poor, 
    Critical
}
public class Jeepney // data container for jeepney
{
    public string Id;
    public string Name;
    public int OperatingBudget;

    public JeepCondition Condition;

    public Driver AssignedDriver;

    public float EarningsChance;
    public int EarningsVarianceMin;
    public int EarningsVarianceMax;

    public float CurrentEarnings { get; private set; }

    public float DegradeChance;

    public Jeepney(string id, string name)
    {
        Id = id;
        Name = name;

        OperatingBudget = 500;

        Condition = JeepCondition.Good;

        EarningsChance = 1.0f;

        CurrentEarnings = 0f;

        DegradeChance = 0.1f;

        EarningsVarianceMin = -5;
        EarningsVarianceMax = 5;
    }

    public void GenerateIncome()
    {
        float randomFactor = UnityEngine.Random.Range(0, 10);

        if (randomFactor/10.0f <= EarningsChance)
        {
            CurrentEarnings += 60 + UnityEngine.Random.Range(EarningsVarianceMin, EarningsVarianceMax); // base fare of 60 with some random variation
        }
    }

    public float PayOutEarnings()
    {
        float Earnings = CurrentEarnings;
        CurrentEarnings = 0f; 
        
        return Earnings;
    }

    public void DegradeJeep()
    {
        float randomFactor = UnityEngine.Random.Range(0, 10);

        if (((int)Condition < 5) && randomFactor/10.0f <= DegradeChance)
        {
            Condition = (JeepCondition)((int) Condition + 1); // decrement condition
        }
    }

    // for events
    public void ChangeCondition(int amount) // 0 - excellent, 4 - critical
    {
        Condition = (JeepCondition)amount;
    }
}
