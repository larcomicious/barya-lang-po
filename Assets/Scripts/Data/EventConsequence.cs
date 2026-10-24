using System;

[Serializable]
public class EventConsequence
{
    public int CapitalChange;

    public int ConditionChange;

    public int TrustChange;

    public int FatigueChange;

    public bool PermanentlyLoseVehicle;
    public PermanentLossReason VehicleLossReason = PermanentLossReason.Mechanical;
    public bool DriverResigns;
    public int RegulatoryPressureChange;
    public int ModernizationReadinessChange;
}