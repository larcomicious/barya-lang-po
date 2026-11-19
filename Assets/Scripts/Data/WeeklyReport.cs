using System;
using System.Collections.Generic;

[Serializable]
public class WeeklyReport
{
    public int WeekNumber;
    public int BoundaryIncome;
    public int MaintenanceExpenses;
    public int EventExpenses;
    public int EventIncome;
    public int CooperativeExpenses;
    public int NetIncome;
    public int StartingCapital;
    public int EndingCapital;
    public List<string> Summary { get; set; } = new();
    public List<SimulationChange> ChangeLog = new();
    public List<WeeklyEventRecord> EventHistory = new();
    public List<JeepneySnapshot> FleetSnapshot = new();

    public CampaignMilestone Milestone;
    public string MilestoneTitle;
    public string MilestoneDescription;

    public WeeklyStateSnapshot WeekStartState;
    public WeeklyStateSnapshot WeekEndState;
    public WeeklyAssessment Assessment;
}