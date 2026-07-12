using System.Collections.Generic;

[System.Serializable]
public class WeeklyReport
{
    public int WeekNumber;
    public int BoundaryIncome;

    // Expenses
    public int MaintenanceExpenses;
    public int EventExpenses;

    public int NetIncome;
    public int StartingCapital;
    public int EndingCapital;

    public List<string> Summary = new List<string>();

    public List<Jeepney> FleetSnapshot = new();
}