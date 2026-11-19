
using System;
using System.Collections.Generic;

public enum WeeklySnapshotMoment
{
    WeekStartAfterPlanning,
    WeekEndAfterSettlement
}

[Serializable]
public class WeeklyStateSnapshot
{
    public int WeekNumber;
    public int DayNumber;
    public WeeklySnapshotMoment Moment;

    // General operation
    public int Capital;
    public CampaignStatus CampaignStatus;
    public CampaignOutcome CampaignOutcome;

    // Campaign conditions
    public bool HasRegulatoryFailure;
    public bool HasCooperativeDebtFailure;
    public bool HasFleetAttritionFailure;
    public bool HasMechanicalAttritionFailure;

    public int RegulatoryPressure;
    public int ModernizationReadiness;

    // Consolidation and cooperative status
    public ConsolidationStatus ConsolidationStatus;
    public bool IsCooperativeMember;
    public bool ConsolidationDecisionMade;

    public int CooperativeSharePaid;
    public int CooperativeShareRemaining;
    public int CooperativeDebt;
    public bool CooperativeShareRequirementMet;

    // Fleet-wide suspension
    public bool IsFleetSuspended;
    public int FleetSuspensionDaysRemaining;
    public string FleetSuspensionReason;

    // Individual fleet records
    public List<JeepneyStateSnapshot> Fleet = new();
}

[Serializable]
public class JeepneyStateSnapshot
{
    public string Id;
    public string Name;

    // Mechanical state
    public float ConditionValue;
    public JeepCondition Condition;

    public MaintenanceTier MaintenanceTier;
    public int MaintenanceCost;

    // Availability and loss
    public bool IsPermanentlyLost;
    public PermanentLossReason PermanentLossReason;

    public bool IsTemporarilyUnavailable;
    public int TemporaryUnavailableDaysRemaining;
    public string TemporaryUnavailableReason;
    public string UnavailableReason;

    public bool CanOperateToday;
    public bool CanReturnToService;

    // Financial and operational state
    public int CurrentEarnings;
    public int DailyBoundary;

    public int LastDailyGrossEarnings;
    public int LastDailyBoundaryRemittance;
    public int LastDailyDriverSurplus;
    public int LastDailyBoundaryShortfall;
    public bool LastDailyBoundaryMet;

    // Assigned driver
    public DriverStateSnapshot Driver;
}

[Serializable]
public class DriverStateSnapshot
{
    public string Name;

    public int Trust;
    public int Fatigue;

    public DriverAgreement Agreement;

    public bool IsAvailable;
    public bool HasResigned;
}
