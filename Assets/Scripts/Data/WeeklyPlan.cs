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
            if (plan == null)
                continue;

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

    public List<string> GetValidationErrors()
    {
        List<string> errors = new();

        if (JeepneyPlans == null || JeepneyPlans.Count == 0)
        {
            errors.Add("No jeepney plans have been created.");
        }

        if (EmergencyReserve < 0)
        {
            errors.Add("Emergency reserve cannot be negative.");
        }

        if (GetTotalMaintenanceCost() < 0)
        {
            errors.Add("Maintenance cost cannot be negative.");
        }

        if (GetRemainingCapital() < 0)
        {
            errors.Add(
                $"Planned costs exceed your available capital by ₱{-GetRemainingCapital():N0}."
            );
        }

        foreach (JeepneyPlan plan in JeepneyPlans)
        {
            if (plan == null)
            {
                errors.Add("One or more jeepney plans are missing.");
                continue;
            }

            if (string.IsNullOrEmpty(plan.JeepneyId))
            {
                errors.Add("One or more jeepney plans has no jeepney assigned.");
            }
        }

        return errors;
    }

    public bool CanCommit()
    {
        return GetValidationErrors().Count == 0;
    }

    public JeepneyPlan GetPlanForJeepney(string jeepneyId)
    {
        return JeepneyPlans.Find(
            plan => plan != null &&
                    plan.JeepneyId == jeepneyId
        );
    }
}