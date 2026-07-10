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

    public float IncomeRate;

    public float CurrentEarnings { get; private set; }

    public Jeepney(string id, string name)
    {
        Id = id;
        Name = name;

        OperatingBudget = 1000;

        Condition = Condition.Good;

        IncomeRate = 1.0f;

        CurrentEarnings = 0f;
    }

    public void GenerateIncome()
    {
        CurrentEarnings += IncomeRate;
    }

    public float GetEarnings()
    {
        float Earnings = CurrentEarnings;
        CurrentEarnings = 0f; 
        
        return Earnings;
    }
}
