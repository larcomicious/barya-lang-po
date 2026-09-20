using System;

[Serializable]
public class SimulationChange
{
    public int Day;
    public string Category;
    public string Message;

    public SimulationChange(
        int day,
        string category,
        string message)
    {
        Day = day;
        Category = category;
        Message = message;
    }

    public string GetDisplayText()
    {
        return $"DAY {Day}  |  {Message}";
    }
}