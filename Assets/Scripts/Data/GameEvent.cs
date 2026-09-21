using System;
using System.Collections.Generic;

[Serializable]
public class GameEvent
{
    public string Id;
    public GameEventType Type;
    public EventCategory Category;
    public string Title;
    public string Description;

    public List<EventChoice> Choices = new List<EventChoice>();

    public Jeepney TargetJeepney;

    public bool IsEmergency;
}

public enum GameEventType
{
    Drowsiness,
    Mechanical,
    DriverAttrition,

    LTFRBCheckpoint,
    RegulatoryInspection,
    RegulatoryNotice,
    EnforcementWarning,

    BoundaryIssue,
    DriverConcern,
    DriverRequest,

    PassengerComplaint,
    TrafficDisruption,
    UnexpectedRepair,

    CooperativeUpdate,
    FinancingUpdate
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