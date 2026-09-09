using System;
using System.Collections.Generic;

[Serializable]
public class GameEvent
{
    public string Id;
    public string Title;
    public string Description;

    public List<EventChoice> Choices =
        new List<EventChoice>();

    public Jeepney TargetJeepney;

    public bool IsEmergency;
}