using System.Collections.Generic;

public class EventChoice
{
    public string Text { get; }

    public List<EventConsequence> Consequences { get; }
    public string Summary { get; }

    public EventChoice(string text, List<EventConsequence> consequences, string summary)
    {
        Text = text;
        Consequences = consequences;
        Summary = summary;
    }
}