using System;
using System.Collections.Generic;

[Serializable]
public class WeeklyPlan
{
    public int WeekNumber;
    public int StartingCapital;

    public int EmergencyReserve;

    public List<JeepneyPlan> JeepneyPlans = new();

    public WeeklyPlan(int weekNumber, int startingCapital)
    {
        WeekNumber = weekNumber;
        StartingCapital = startingCapital;
        EmergencyReserve = 0;
    }

    public int GetTotalMaintenanceCost()
    {
        int total = 0;

        foreach (JeepneyPlan plan in JeepneyPlans)
        {
            total += plan.GetMaintenanceCost();
        }

        return total;
    }

    public int GetRemainingCapital()
    {
        return StartingCapital
               - GetTotalMaintenanceCost()
               - EmergencyReserve;
    }

    public bool CanCommit()
    {
        return GetRemainingCapital() >= 0;
    }

    public JeepneyPlan GetPlanForJeepney(string jeepneyId)
    {
        return JeepneyPlans.Find(plan => plan.JeepneyId == jeepneyId);
    }
}