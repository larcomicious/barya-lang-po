using System;
using System.Collections.Generic;

[Serializable]
public class GameEvent
{
    public string Id;
    public EventCategory Category;
    public string Title;
    public string Description;

    public List<EventChoice> Choices = new List<EventChoice>();

    public Jeepney TargetJeepney;

    public int ChainDepth;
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