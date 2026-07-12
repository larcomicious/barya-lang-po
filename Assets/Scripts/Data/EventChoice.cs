using System.Collections.Generic;

public class EventChoice
{
    public string Text { get; }

    public List<EventConsequence> Consequences { get; }

    public EventChoice(
        string text,
        List<EventConsequence> consequences)
    {
        Text = text;
        Consequences = consequences;
    }
}