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

    public Jeepney(string id, string name)
    {
        Id = id;
        Name = name;

        OperatingBudget = 1000;

        Condition = Condition.Good;
    }
}
