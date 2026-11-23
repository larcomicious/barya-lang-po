using System;
using System.Collections.Generic;

[Serializable]
public class GameEvent
{
    public string Id;
    public EventCategory Category;
    public string Title;
    public string Description;

    public List<EventChoice> Choices = new();

    public Jeepney TargetJeepney;
    public int ChainDepth;

    // M3: Response deadline configuration.
    public EventUrgency Urgency = EventUrgency.Normal;
    public int ResponseWindowMinutes;

    public List<EventConsequence> TimeoutConsequences = new();

    // Runtime-only response tracking.
    [NonSerialized] public float RemainingResponseMinutes;
    [NonSerialized] public bool ResponseWindowStarted;

    // Keeps the event's history record available across operating weeks.
    [NonSerialized] public WeeklyEventRecord EventRecord;

    public bool HasResponseDeadline => ResponseWindowMinutes > 0;
}

public enum EventCategory
{
    Operational,
    Driver,
    Mechanical,
    Regulatory,
    Financial,
    Cooperative,
    Milestone
}

public enum EventUrgency
{
    Normal,
    TimeSensitive,
    Urgent
}