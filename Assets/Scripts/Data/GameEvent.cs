using System.Collections.Generic;

public class GameEvent
{
    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public List<EventChoice> Choices { get; }
    public Jeepney TargetJeepney;

    public GameEvent(
        string id,
        string title,
        string description,
        List<EventChoice> choices)
    {
        Id = id;
        Title = title;
        Description = description;
        Choices = choices;
    }
}