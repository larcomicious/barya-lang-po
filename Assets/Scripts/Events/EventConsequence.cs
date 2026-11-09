using System;

[Serializable]
public class EventConsequence
{
    public int CapitalChange;

    public int ConditionChange;

    public int TrustChange;
    // Applies to all assigned, non-resigned drivers.
    public int FleetDriverTrustChange;

    public int FatigueChange;

    public bool PermanentlyLoseVehicle;
    public PermanentLossReason VehicleLossReason = PermanentLossReason.Mechanical;
    public bool DriverResigns;
    public int TemporaryUnavailableDays;
    public int TemporaryUnavailableActivationDelayDays;

    public string TemporaryUnavailableReason; // optional explanation

    // Fleet-wide operational suspension.
    public int FleetSuspensionDays;
    public string FleetSuspensionReason;

    public int RegulatoryPressureChange;
    public int ModernizationReadinessChange;
}