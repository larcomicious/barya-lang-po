using System;
using System.Collections.Generic;

[Serializable]
public class WeeklyEventRecord
{
    // Event appearance
    public int Week;
    public int Day;
    public string TriggerTime;

    // Event information
    public string EventId;
    public EventCategory Category;
    public EventUrgency Urgency;

    public string Title;
    public string Description;

    // Target information
    public string TargetJeepneyId;
    public string TargetJeepneyName;
    public string TargetDriverName;

    // Response window
    public int ResponseWindowMinutes;

    // Player decision
    public string ChoiceId;
    public string ChoiceText;
    public string ChoiceSummary;
    public int HandlingTimeMinutes;

    // Resolution
    public bool TimedOut;
    public int ResolutionWeek;
    public int ResolutionDay;
    public string ResolutionTime;
    public string TimeoutSummary;

    // Changes produced by this event
    public List<SimulationChange> AppliedChanges = new();
}