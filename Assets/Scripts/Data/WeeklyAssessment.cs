
using System;
using System.Collections.Generic;

public enum AssessmentSeverity
{
    Positive,
    Neutral,
    Concern,
    Critical
}

[Serializable]
public class WeeklyAssessmentFinding
{
    public string Category;
    public string Title;
    public string Description;
    public AssessmentSeverity Severity;
}

[Serializable]
public class WeeklyAssessment
{
    public string Headline;
    public string Overview;

    public List<WeeklyAssessmentFinding> Findings = new();
}
