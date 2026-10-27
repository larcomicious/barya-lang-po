using System;
using System.Collections.Generic;

[Serializable]
public class EventChoice
{
    public string ChoiceId;
    public string Text;
    public string Summary;

    public List<EventConsequence> Consequences = new List<EventConsequence>();

    // Optional event to schedule after this choice is selected.
    public string FollowUpEventId;

    // Number of operating days to wait before the follow-up.
    public int FollowUpDelayDays = 1;
}