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

    public float EarningsRate;

    public float CurrentEarnings;

    public Jeepney(string id, string name)
    {
        Id = id;
        Name = name;

        OperatingBudget = 1000;

        Condition = Condition.Good;

        EarningsRate = 0.5f;

        CurrentEarnings = 0f;
    }

    public void GenerateIncome()
    {
        float randomFactor = UnityEngine.Random.Range(0, 10);

        if (randomFactor/10.0f <= EarningsRate)
        {
            CurrentEarnings += 100;
        }
    }

    public float GetEarnings()
    {
        float Earnings = CurrentEarnings;
        CurrentEarnings = 0f; 
        
        return Earnings;
    }
}
