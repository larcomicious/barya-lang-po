
using System;
using System.Collections.Generic;
using System.Linq;

public static class WeeklyAssessmentGenerator
{
    public static WeeklyAssessment Generate(WeeklyReport report)
    {
        WeeklyAssessment assessment = new WeeklyAssessment();

        if (report == null || report.WeekStartState == null || report.WeekEndState == null)
        {
            assessment.Headline = "Assessment Unavailable";
            assessment.Overview = "The weekly report is missing state data.";
            return assessment;
        }

        WeeklyStateSnapshot start = report.WeekStartState;
        WeeklyStateSnapshot end = report.WeekEndState;

        int capitalChange = end.Capital - start.Capital;
        int pressureChange = end.RegulatoryPressure - start.RegulatoryPressure;
        int readinessChange = end.ModernizationReadiness - start.ModernizationReadiness;

        // --------------------------------------------------
        // CRITICAL CAMPAIGN CONDITIONS
        // --------------------------------------------------

        if (end.CampaignStatus == CampaignStatus.Failed)
        {
            assessment.Headline = "Operation Has Ended";

            assessment.Overview = "The operation could not continue. " +
                "The campaign's final condition takes precedence " +
                "over its weekly financial results.";

            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "CAMPAIGN",
                    Title = "Campaign failure",
                    Description = GetFailureDescription(end),
                    Severity = AssessmentSeverity.Critical
                });

            return assessment;
        }

        // --------------------------------------------------
        // VEHICLE LOSSES
        // --------------------------------------------------

        List<JeepneyStateSnapshot> newlyLost =
            end.Fleet.Where(vehicle =>
                vehicle.IsPermanentlyLost &&
                !start.Fleet.Any(previous =>
                    previous.Id == vehicle.Id &&
                    previous.IsPermanentlyLost)
            ).ToList();

        foreach (JeepneyStateSnapshot vehicle in newlyLost)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "FLEET",
                    Title = $"{vehicle.Name} lost",
                    Description =
                        $"{vehicle.Name} was permanently lost " +
                        "during this week.",
                    Severity = AssessmentSeverity.Critical
                });
        }

        // --------------------------------------------------
        // DRIVER RESIGNATIONS
        // --------------------------------------------------

        foreach (JeepneyStateSnapshot vehicle in end.Fleet)
        {
            JeepneyStateSnapshot previous =
                start.Fleet.FirstOrDefault(v => v.Id == vehicle.Id);

            if (previous == null ||
                vehicle.Driver == null ||
                previous.Driver == null)
                continue;

            if (vehicle.Driver.HasResigned &&
                !previous.Driver.HasResigned)
            {
                assessment.Findings.Add(
                    new WeeklyAssessmentFinding
                    {
                        Category = "DRIVERS",
                        Title =
                            $"{vehicle.Driver.Name} resigned",
                        Description =
                            $"{vehicle.Driver.Name}, assigned to " +
                            $"{vehicle.Name}, resigned during this week.",
                        Severity = AssessmentSeverity.Critical
                    });
            }
        }

        // --------------------------------------------------
        // FLEET SUSPENSION
        // --------------------------------------------------

        if (end.IsFleetSuspended && !start.IsFleetSuspended)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "OPERATIONS",
                    Title = "Fleet-wide suspension",
                    Description =
                        end.FleetSuspensionReason,
                    Severity = AssessmentSeverity.Critical
                });
        }

        // --------------------------------------------------
        // FINANCIAL PERFORMANCE
        // --------------------------------------------------

        if (report.NetIncome > 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "FINANCES",
                    Title = "Operating income exceeded expenses",
                    Description =
                        $"The operation generated a net income of " +
                        $"₱{report.NetIncome:N0} this week.",
                    Severity = AssessmentSeverity.Positive
                });
        }
        else if (report.NetIncome < 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "FINANCES",
                    Title = "The operation ended at a loss",
                    Description =
                        $"The operation recorded a net loss of " +
                        $"₱{Math.Abs(report.NetIncome):N0}.",
                    Severity = AssessmentSeverity.Concern
                });
        }
        else
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "FINANCES",
                    Title = "The operation broke even",
                    Description =
                        "Weekly income and expenses balanced out.",
                    Severity = AssessmentSeverity.Neutral
                });
        }

        if (capitalChange < 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "CAPITAL",
                    Title = "Capital reserves declined",
                    Description =
                        $"Available capital decreased by " +
                        $"₱{Math.Abs(capitalChange):N0} " +
                        "compared with the start of the week.",
                    Severity = AssessmentSeverity.Concern
                });
        }
        else if (capitalChange > 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "CAPITAL",
                    Title = "Capital reserves increased",
                    Description =
                        $"Available capital increased by " +
                        $"₱{capitalChange:N0} this week.",
                    Severity = AssessmentSeverity.Positive
                });
        }

        // --------------------------------------------------
        // MECHANICAL CONDITION
        // --------------------------------------------------

        float startCondition = GetAverageCondition(start);
        float endCondition = GetAverageCondition(end);

        float conditionChange = endCondition - startCondition;

        if (conditionChange <= -5f)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "FLEET",
                    Title = "Fleet condition deteriorated",
                    Description =
                        $"Average vehicle condition declined by " +
                        $"{Math.Abs(conditionChange):0.0} points.",
                    Severity = AssessmentSeverity.Concern
                });
        }
        else if (conditionChange >= 5f)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "FLEET",
                    Title = "Fleet condition improved",
                    Description =
                        $"Average vehicle condition improved by " +
                        $"{conditionChange:0.0} points.",
                    Severity = AssessmentSeverity.Positive
                });
        }

        // --------------------------------------------------
        // DRIVER WELLBEING
        // --------------------------------------------------

        float startFatigue = GetAverageFatigue(start);
        float endFatigue = GetAverageFatigue(end);

        float fatigueChange = endFatigue - startFatigue;

        if (endFatigue >= 80f)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "DRIVERS",
                    Title = "Severe driver fatigue",
                    Description =
                        $"Average driver fatigue reached " +
                        $"{endFatigue:0} points.",
                    Severity = AssessmentSeverity.Critical
                });
        }
        else if (fatigueChange >= 10f)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "DRIVERS",
                    Title = "Driver fatigue increased",
                    Description =
                        $"Average driver fatigue increased by " +
                        $"{fatigueChange:0} points.",
                    Severity = AssessmentSeverity.Concern
                });
        }
        else if (fatigueChange <= -10f)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "DRIVERS",
                    Title = "Drivers recovered",
                    Description =
                        $"Average driver fatigue decreased by " +
                        $"{Math.Abs(fatigueChange):0} points.",
                    Severity = AssessmentSeverity.Positive
                });
        }

        float startTrust = GetAverageTrust(start);
        float endTrust = GetAverageTrust(end);

        float trustChange = endTrust - startTrust;

        if (trustChange <= -10f)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "DRIVERS",
                    Title = "Driver trust declined",
                    Description =
                        $"Average driver trust decreased by " +
                        $"{Math.Abs(trustChange):0} points.",
                    Severity = AssessmentSeverity.Concern
                });
        }
        else if (trustChange >= 10f)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "DRIVERS",
                    Title = "Driver trust improved",
                    Description =
                        $"Average driver trust increased by " +
                        $"{trustChange:0} points.",
                    Severity = AssessmentSeverity.Positive
                });
        }

        // --------------------------------------------------
        // REGULATORY PRESSURE
        // --------------------------------------------------

        if (end.RegulatoryPressure >= 45)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "REGULATORY",
                    Title = "Regulatory pressure is high",
                    Description =
                        $"Regulatory pressure stands at " +
                        $"{end.RegulatoryPressure}.",
                    Severity = AssessmentSeverity.Critical
                });
        }
        else if (pressureChange > 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "REGULATORY",
                    Title = "Regulatory pressure increased",
                    Description =
                        $"Regulatory pressure increased by " +
                        $"{pressureChange} points.",
                    Severity = AssessmentSeverity.Concern
                });
        }
        else if (pressureChange < 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "REGULATORY",
                    Title = "Regulatory pressure eased",
                    Description =
                        $"Regulatory pressure decreased by " +
                        $"{Math.Abs(pressureChange)} points.",
                    Severity = AssessmentSeverity.Positive
                });
        }

        // --------------------------------------------------
        // MODERNIZATION READINESS
        // --------------------------------------------------

        if (readinessChange > 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "MODERNIZATION",
                    Title = "Readiness improved",
                    Description =
                        $"Modernization Readiness increased by " +
                        $"{readinessChange} points.",
                    Severity = AssessmentSeverity.Positive
                });
        }
        else if (readinessChange < 0)
        {
            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "MODERNIZATION",
                    Title = "Readiness declined",
                    Description =
                        $"Modernization Readiness decreased by " +
                        $"{Math.Abs(readinessChange)} points.",
                    Severity = AssessmentSeverity.Concern
                });
        }

        // --------------------------------------------------
        // COOPERATIVE OBLIGATIONS
        // --------------------------------------------------

        if (end.IsCooperativeMember)
        {
            if (end.CooperativeDebt > start.CooperativeDebt)
            {
                assessment.Findings.Add(
                    new WeeklyAssessmentFinding
                    {
                        Category = "COOPERATIVE",
                        Title = "Cooperative debt increased",
                        Description =
                            $"Outstanding cooperative debt increased " +
                            $"to ₱{end.CooperativeDebt:N0}.",
                        Severity = AssessmentSeverity.Critical
                    });
            }

            if (end.CooperativeShareRequirementMet &&
                !start.CooperativeShareRequirementMet)
            {
                assessment.Findings.Add(
                    new WeeklyAssessmentFinding
                    {
                        Category = "COOPERATIVE",
                        Title = "Share requirement completed",
                        Description =
                            "The required cooperative share " +
                            "contribution has been completed.",
                        Severity = AssessmentSeverity.Positive
                    });
            }
        }

        // --------------------------------------------------
        // WEEKLY INCIDENT CONTEXT
        // --------------------------------------------------

        if (report.EventHistory != null && report.EventHistory.Count > 0)
        {
            List<string> decisions = report.EventHistory
                .Where(e => !string.IsNullOrWhiteSpace(e.ChoiceText))
                .Take(3)
                .Select(e => $"{e.Title}: {e.ChoiceText}")
                .ToList();

            string incidentDescription = $"{report.EventHistory.Count} event(s) were handled this week.";

            if (decisions.Count > 0)
            {
                incidentDescription += "\nKey decisions: " + string.Join("; ", decisions);
            }

            assessment.Findings.Add(
                new WeeklyAssessmentFinding
                {
                    Category = "INCIDENTS",
                    Title = "Weekly operational decisions",
                    Description = incidentDescription,
                    Severity = AssessmentSeverity.Neutral
                });
        }

        // --------------------------------------------------
        // FINAL HEADLINE AND OVERVIEW
        // --------------------------------------------------

        assessment.Headline = GetHeadline(report, assessment);

        assessment.Overview = GetOverview(report);

        return assessment;
    }

    private static string GetFailureDescription(
        WeeklyStateSnapshot state)
    {
        if (state.HasRegulatoryFailure)
            return "The operation lost its authority to continue.";

        if (state.HasFleetAttritionFailure)
            return "The fleet could no longer sustain operations.";

        if (state.HasCooperativeDebtFailure)
            return "Cooperative obligations could no longer be sustained.";

        if (state.Capital <= 0)
            return "The operation exhausted its available capital.";

        return "The campaign reached a terminal condition.";
    }

    private static float GetAverageCondition(
        WeeklyStateSnapshot snapshot)
    {
        var vehicles = snapshot.Fleet
            .Where(v => !v.IsPermanentlyLost)
            .ToList();

        if (vehicles.Count == 0)
            return 0f;

        return vehicles.Average(v => v.ConditionValue);
    }

    private static float GetAverageFatigue(
        WeeklyStateSnapshot snapshot)
    {
        var drivers = snapshot.Fleet
            .Where(v => v.Driver != null &&
                        !v.Driver.HasResigned)
            .Select(v => v.Driver)
            .ToList();

        if (drivers.Count == 0)
            return 0f;

        return (float)drivers.Average(d => d.Fatigue);
    }

    private static float GetAverageTrust(WeeklyStateSnapshot snapshot)
    {
        var drivers = snapshot.Fleet
            .Where(v => v.Driver != null &&
                        !v.Driver.HasResigned)
            .Select(v => v.Driver)
            .ToList();

        if (drivers.Count == 0)
            return 0f;

        return (float)drivers.Average(d => d.Trust);
    }

    private static string GetHeadline(
        WeeklyReport report,
        WeeklyAssessment assessment)
    {
        if (assessment.Findings.Any(f =>
            f.Severity == AssessmentSeverity.Critical))
        {
            return "A Week of Serious Setbacks";
        }

        bool fleetConcern = assessment.Findings.Any(f =>
            f.Category == "FLEET" &&
            f.Severity == AssessmentSeverity.Concern);

        bool driverConcern = assessment.Findings.Any(f =>
            f.Category == "DRIVERS" &&
            f.Severity == AssessmentSeverity.Concern);

        bool regulatoryConcern = assessment.Findings.Any(f =>
            f.Category == "REGULATORY" &&
            f.Severity == AssessmentSeverity.Concern);

        if (report.NetIncome > 0 &&
            (fleetConcern || driverConcern || regulatoryConcern))
        {
            return "A Profitable Week, at a Cost";
        }

        if (report.NetIncome < 0)
        {
            return "A Week of Financial Strain";
        }

        if (fleetConcern || driverConcern || regulatoryConcern)
        {
            return "A Week Under Pressure";
        }

        if (report.NetIncome > 0)
        {
            return "A Stable Week for the Operation";
        }

        return "A Week of Mixed Results";
    }

    private static string GetOverview(WeeklyReport report)
    {
        if (report.NetIncome > 0)
        {
            return
                "The operation generated income this week. " +
                "However, financial results should be considered " +
                "alongside the condition of the fleet, drivers, " +
                "and outstanding obligations.";
        }

        if (report.NetIncome < 0)
        {
            return
                "The operation ended the week at a loss. " +
                "Available capital and operational conditions " +
                "will affect the next week's decisions.";
        }

        return
            "The operation broke even this week. " +
            "Its condition heading into the next week " +
            "will determine how much flexibility remains.";
    }
}
