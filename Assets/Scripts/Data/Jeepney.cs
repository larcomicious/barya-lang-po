using System;
using System.Diagnostics;

[System.Serializable]

public enum Condition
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

    public Condition Condition;

    public Driver AssignedDriver;

    public float EarningsChance;

    public float CurrentEarnings { get; private set; }

    public Jeepney(string id, string name)
    {
        Id = id;
        Name = name;

        OperatingBudget = 1000;

        Condition = Condition.Good;

        EarningsChance = 1.0f;

        CurrentEarnings = 0f;
    }

    public void GenerateIncome()
    {
        float randomFactor = UnityEngine.Random.Range(0, 10);

        if (randomFactor/10.0f <= EarningsChance)
        {
            CurrentEarnings += 60 + UnityEngine.Random.Range(-10, 10); // base fare of 60 with some random variation
        }
    }

    public float PayOutEarnings()
    {
        float Earnings = CurrentEarnings;
        CurrentEarnings = 0f; 
        
        return Earnings;
    }

    public float getCurrentEarnings()
    {
        return CurrentEarnings;
    }
}
