using System;
using System.Collections.Generic;

[Serializable]
public class EventChoice
{
    public string ChoiceId;
    public string Text;
    public string Summary;
    public int HandlingTimeMinutes;

    public List<EventConsequence> Consequences = new List<EventConsequence>();

    // Legacy support for a single follow-up.
    public string FollowUpEventId;
    public int FollowUpDelayDays = 1;

    // New support for conditional follow-up branches.
    public List<EventFollowUp> FollowUps = new List<EventFollowUp>();
}

[Serializable]
public class EventFollowUp
{
    public string EventId;

    // All conditions must be satisfied for this branch to be selected.
    public List<EventTriggerCondition> Conditions = new List<EventTriggerCondition>();
}