using System;
using System.Collections.Generic;

[Serializable]
public class EventChoice
{
    public string Text;

    public List<EventConsequence> Consequences;
    public string Summary;
}