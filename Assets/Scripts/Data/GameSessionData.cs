using UnityEngine;
using System;
using System.Collections.Generic;

public class GameSessionData : ScriptableObject
{
    public float DayDuration;
    public int NumberOfDays;
    public int Capital;
    public int CurrentWeek;

    public List<Jeepney> Fleet = new();
    private WeeklyPlan currentPlan;
    public WeeklyPlan CurrentPlan => currentPlan;
    public List<WeeklyReport> WeeklyReports = new();
    public CampaignOutcome CampaignOutcome { get; set; }
    public bool HasRegulatoryFailure { get; set; }
    public bool HasCooperativeDebtFailure { get; set; }
    public bool HasFleetAttritionFailure { get; set; }
    public bool HasMechanicalAttritionFailure { get; set; }
    public int ModernizationReadiness { get; set; }
    public bool IsCooperativeMember { get; set; }
    public CampaignStatus CampaignStatus { get; set; }
    public int FailureWeek { get; set; }
    public bool ContinuedAfterFailure { get; set; }
    public ConsolidationStatus ConsolidationStatus { get; set; }
    public int RegulatoryPressure { get; set; }


    // Cooperative share commitment
    public int CooperativeSharePaid { get; set; }
    public int CooperativeDebt { get; set; }

    public bool ConsolidationDecisionMade { get; set; }

    // Cooperative system constants
    public const int CooperativeShareRequirement = 20000;
    public const int CooperativeWeeklyDues = 250;
    public const int CooperativeWeeklySharePayment = 5000;
    public const int CooperativeWeeklyReadinessGain = 5;

    public int CooperativeShareRemaining => Mathf.Max(0, CooperativeShareRequirement - CooperativeSharePaid);

    public bool CooperativeShareRequirementMet => CooperativeShareRemaining <= 0;

    public void InitializeGameElements()
    {
        CurrentWeek = 1;
        Capital = 15000; // initial capital
        
        Fleet.Clear();
        WeeklyReports.Clear();
        
        CreateFleet();

        HasRegulatoryFailure = false;
        HasCooperativeDebtFailure = false;
        HasFleetAttritionFailure = false;
        HasMechanicalAttritionFailure = false;

        CampaignOutcome = CampaignOutcome.None;
        ModernizationReadiness = 0;
        IsCooperativeMember = false;
        CampaignStatus = CampaignStatus.Operational;
        FailureWeek = 0;
        ContinuedAfterFailure = false;

        ConsolidationStatus = ConsolidationStatus.Independent;
        RegulatoryPressure = 0;
        // HasCooperativeFinancing = false;

        CooperativeDebt = 0;
        CooperativeSharePaid = 0;
        CooperativeDebt = 0;

        ConsolidationDecisionMade = false;
    }

    public void SetSimulationVariables(float dur, int num)
    {
        DayDuration = dur;
        NumberOfDays= num;
    }

    private void CreateFleet()
    {
        Driver driver1 = new Driver("Mang Tani");
        Driver driver2 = new Driver("Aling Cora");
        Driver driver3 = new Driver("Ka Noel");

        Jeepney jeepney1 = new Jeepney("j1", "Bulalakaw");
        Jeepney jeepney2 = new Jeepney("j2", "Bagsik Prime");
        Jeepney jeepney3 = new Jeepney("j3", "Jeeperson");

        jeepney1.SetDriver(driver1);
        jeepney2.SetDriver(driver2);
        jeepney3.SetDriver(driver3);

        Fleet.Add(jeepney1);
        Fleet.Add(jeepney2);
        Fleet.Add(jeepney3);

        Debug.Log($"Initialized Week {CurrentWeek}");
        Debug.Log($"Starting Capital: ₱{Capital}");
        Debug.Log($"Fleet Size: {Fleet.Count}");
    }
    
    public void SetCurrentPlan(WeeklyPlan plan)
    {
        currentPlan = plan;
    }

    public void AddModernizationReadiness(int amount)
    {
        ModernizationReadiness = Math.Clamp(ModernizationReadiness + amount, 0,100);
    }

    public void CampaignCheck()
    {
        Debug.Log(
            $"Campaign Check | " +
            $"Capital: ₱{Capital} | " +
            $"Fleet Size: {Fleet.Count} | " +
            $"Campaign Outcome: {CampaignOutcome} | " +
            $"Campaign Status: {CampaignStatus} | " +
            $"Regulatory Failure: {HasRegulatoryFailure} | " +
            $"Cooperative Debt Failure: {HasCooperativeDebtFailure} | " +
            $"Fleet Attrition Failure: {HasFleetAttritionFailure} | " +
            $"Mechanical Attrition Failure: {HasMechanicalAttritionFailure} | " +
            $"Consolidation Status: {ConsolidationStatus} | " +
            $"Consolidation Decision Made: {ConsolidationDecisionMade} | " +
            $"Cooperative Member: {IsCooperativeMember} | " +
            $"Share Paid: ₱{CooperativeSharePaid} | " +
            $"Share Remaining: ₱{CooperativeShareRemaining} | " +
            $"Regulatory Pressure: {RegulatoryPressure}/100 | " +
            $"Modernization Readiness: {ModernizationReadiness}/100"
        );
    }
}