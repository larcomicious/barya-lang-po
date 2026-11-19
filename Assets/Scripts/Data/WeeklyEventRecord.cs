using System;
using System.Collections.Generic;

[Serializable]
public class WeeklyEventRecord
{
    public int Day;

    // Event information
    public string EventId;
    public EventCategory Category;
    public string Title;
    public string Description;

    // Target information captured when the event appears
    public string TargetJeepneyId;
    public string TargetJeepneyName;
    public string TargetDriverName;

    // Player decision
    public string ChoiceId;
    public string ChoiceText;
    public string ChoiceSummary;

    // Changes produced by the selected choice
    public List<SimulationChange> AppliedChanges = new();
}