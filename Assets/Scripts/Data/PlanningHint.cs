using System;

[Serializable]
public class PlanningHint
{
    public string Title;
    public string Message;
    public string Source;

    public PlanningHint(string title, string message, string source)
    {
        Title = title;
        Message = message;
        Source = source;
    }
}