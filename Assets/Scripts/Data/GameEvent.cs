using System;
using System.Collections.Generic;

[Serializable]
public class GameEvent
{
    public string Id;
    public GameEventType Type;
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

    // Future events
    LTFRBCheckpoint,
    BoundaryIssue,
    TrafficDisruption,
    PassengerComplaint,
    FuelProblem,
    DriverConcern
}