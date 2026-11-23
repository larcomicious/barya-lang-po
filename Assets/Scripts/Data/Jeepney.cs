using System;
using UnityEngine;
public enum JeepCondition
{
    Excellent, 
    Good, 
    Fair, 
    Poor, 
    Critical
}

public enum PermanentLossReason
{
    None,
    Mechanical,
    Driver,
    Regulatory
}

[Serializable]
public class Jeepney
{
    private string id;
    public string Id => id;
    private string name;
    public string Name => name;
    public Driver AssignedDriver;
    public int MaintenanceCost;
    public MaintenanceTier MaintenanceTier;
    public float ConditionValue;
    public float ConditionWearMultiplier;
    public float DegradeChance;
    public float EarningsChance;
    public int EarningsVarianceMin;
    public int EarningsVarianceMax;
    public int CurrentEarnings;
    public int LastDailyIncome { get; private set; }


    public int DailyBoundary { get; private set; }

    public int LastDailyGrossEarnings { get; private set; }
    public int LastDailyBoundaryRemittance { get; private set; }
    public int LastDailyDriverSurplus { get; private set; }
    public int LastDailyBoundaryShortfall { get; private set; }
    public bool LastDailyBoundaryMet { get; private set; }

    public bool IsPermanentlyLost { get; private set; }

    public PermanentLossReason PermanentLossReason { get; private set; }

    private int temporaryUnavailableDaysRemaining;
    private string temporaryUnavailableReason;

    public int TemporaryUnavailableDaysRemaining =>
        temporaryUnavailableDaysRemaining;

    public bool IsTemporarilyUnavailable =>
        temporaryUnavailableDaysRemaining > 0;

    public string TemporaryUnavailableReason =>
        temporaryUnavailableReason;

    public JeepCondition Condition
    {
        get
        {
            if (ConditionValue > 80f) return JeepCondition.Excellent;
            if (ConditionValue > 60f) return JeepCondition.Good;
            if (ConditionValue > 40f) return JeepCondition.Fair;
            if (ConditionValue > 20f) return JeepCondition.Poor;

            return JeepCondition.Critical;
        }
    }


    public Jeepney(string id, string name)
    {
        this.id = id;
        this.name = name;

        SetMaintenanceTier(MaintenanceTier.Standard);

        DailyBoundary = SimulationBalance.GetBaseDailyBoundary();

        EarningsChance = 1.0f;

        CurrentEarnings = 0;

        ConditionWearMultiplier = 2.5f;
        DegradeChance = 1.0f;

        EarningsVarianceMin = -5;
        EarningsVarianceMax = 5;

        ConditionValue = 100f;
    }

    public void SetDriver(Driver driver)
    {
        AssignedDriver = driver;
    }

    public void SetDailyBoundary(int boundary)
    {
        DailyBoundary = Mathf.Max(0, boundary);
    }

    // prototype balancing values
    public void SetMaintenanceTier(MaintenanceTier tier)
    {
        MaintenanceTier = tier;

        switch (tier)
        {
            case MaintenanceTier.Minimal:
                MaintenanceCost = 500;
                ConditionWearMultiplier = 1.5f;
                EarningsVarianceMin = -10;
                EarningsVarianceMax = 10;
                break;

            case MaintenanceTier.Basic:
                MaintenanceCost = 750;
                ConditionWearMultiplier = 1.15f;
                EarningsVarianceMin = -5;
                EarningsVarianceMax = 5;
                break;

            case MaintenanceTier.Standard:
                MaintenanceCost = 1000;
                ConditionWearMultiplier = 0.85f;
                EarningsVarianceMin = 0;
                EarningsVarianceMax = 10;
                break;

            case MaintenanceTier.Preventative:
                MaintenanceCost = 1500;
                ConditionWearMultiplier = 0.6f;
                EarningsVarianceMin = 0;
                EarningsVarianceMax = 5;
                break;
        }
    }

    public string GetMaintenanceTierName()
    {
        switch (MaintenanceTier)
        {
            case MaintenanceTier.Minimal:
                return "Minimal";
            case MaintenanceTier.Basic:
                return "Basic";
            case MaintenanceTier.Standard:
                return "Standard";
            case MaintenanceTier.Preventative:
                return "Preventative";
            default:
                return "Unknown";
        }
    }

    public int GenerateIncome()
    {
        return SimulationBalance.GetBaseDailyIncome() + UnityEngine.Random.Range(EarningsVarianceMin, EarningsVarianceMax);
    }

    public int PayOutEarnings()
    {
        int Earnings = CurrentEarnings;
        CurrentEarnings = 0; 
        
        return Earnings;
    }

    public bool DegradeJeep(float additionalWearMultiplier = 1f)
    {
        if (AssignedDriver == null || IsPermanentlyLost)
            return false;

        if (UnityEngine.Random.value > SimulationBalance.GetJeepneyDegradeChance(AssignedDriver.Agreement))
            return false;

        float fatigueRiskMultiplier = SimulationBalance.GetFatigueRiskMultiplier(AssignedDriver.Fatigue);

        float wear = UnityEngine.Random.Range(1f, 5f) * ConditionWearMultiplier * additionalWearMultiplier * fatigueRiskMultiplier;

        return ChangeConditionBy(-wear);
    }
    public void FatigueDriver()
    {
        if (AssignedDriver == null)
            return;

        int fatigue = SimulationBalance.GetDailyFatigue(AssignedDriver.Agreement);

        AssignedDriver.AddFatigue(fatigue);

        // if (AssignedDriver.Fatigue >= 100)
        // {
        //     AssignedDriver.Resign();
        //     PermanentlyLose(PermanentLossReason.Driver);
        // }
    }

    // for events
    public bool SetConditionValue(int value)
    {
        ConditionValue = Mathf.Clamp(value, 0f, 100f);

        return CheckForMechanicalLoss();
    }

    public bool ChangeConditionBy(float amount)
    {
        ConditionValue = Mathf.Clamp(ConditionValue + amount, 0f, 100f);

        return CheckForMechanicalLoss();
    }

    private bool CheckForMechanicalLoss()
    {
        if (ConditionValue <= 0f && !IsPermanentlyLost)
        {
            PermanentlyLose(PermanentLossReason.Mechanical);

            Debug.Log($"[Fleet] {Name} has been permanently lost due to mechanical failure.");

            return true;
        }

        return false;
    }
    public int SimulateDailyOperation(out bool mechanicalLossOccurred)
    {
        mechanicalLossOccurred = false;

        if (!CanOperateToday)
            return 0;

        DriverAgreement agreement = AssignedDriver.Agreement;

        float agreementMultiplier = SimulationBalance.GetIncomeMultiplier(agreement);

        float conditionMultiplier = SimulationBalance.GetConditionIncomeMultiplier(ConditionValue);

        float fatigueMultiplier = SimulationBalance.GetFatigueIncomeMultiplier(AssignedDriver.Fatigue);

        CurrentEarnings = GenerateIncome();

        float totalIncomeMultiplier = agreementMultiplier * conditionMultiplier * fatigueMultiplier;

        CurrentEarnings = Mathf.Max(0, Mathf.RoundToInt(CurrentEarnings * totalIncomeMultiplier));

        LastDailyGrossEarnings = CurrentEarnings;

        LastDailyBoundaryMet = LastDailyGrossEarnings >= DailyBoundary;

        LastDailyBoundaryRemittance = Mathf.Min(LastDailyGrossEarnings, DailyBoundary);

        LastDailyDriverSurplus = Mathf.Max(0, LastDailyGrossEarnings - DailyBoundary);

        LastDailyBoundaryShortfall = Mathf.Max(0, DailyBoundary - LastDailyGrossEarnings);

        // Fatigue increases after today's operation.
        FatigueDriver();

        // Wear is calculated using the driver's updated fatigue.
        mechanicalLossOccurred = DegradeJeep(SimulationBalance.GetDriverWearMultiplier(agreement));

        LastDailyIncome = CurrentEarnings;

        PayOutEarnings();

        return LastDailyBoundaryRemittance;
    }

    public bool CanOperateToday
    {
        get
        {
            if (IsPermanentlyLost || ConditionValue <= 0f)
                return false;

            if (AssignedDriver == null)
                return false;

            if (AssignedDriver.HasResigned ||
                !AssignedDriver.IsAvailable)
                return false;

            if (IsTemporarilyUnavailable)
                return false;

            return true;
        }
    }


    public bool CanReturnToService
    {
        get
        {
            // The vehicle itself must not be permanently lost.
            if (IsPermanentlyLost || ConditionValue <= 0f)
                return false;

            // A valid driver must still be assigned.
            if (AssignedDriver == null || AssignedDriver.HasResigned)
                return false;

            // Temporary unavailability is deliberately ignored.
            return true;
        }
    }

    
    public void PermanentlyLose(PermanentLossReason reason)
    {
        IsPermanentlyLost = true;
        PermanentLossReason = reason;
    }

    public void SetTemporaryUnavailability(int days, string reason)
    {
        if (days <= 0 || IsPermanentlyLost)
            return;

        // Ensure the jeepney remains unavailable for at least
        // the specified number of operating days.
        temporaryUnavailableDaysRemaining = Mathf.Max(
            temporaryUnavailableDaysRemaining,
            days
        );

        if (!string.IsNullOrWhiteSpace(reason))
            temporaryUnavailableReason = reason.Trim();
        else
            temporaryUnavailableReason = "Temporarily unavailable";
    }

    public void CompleteUnavailableOperatingDay()
    {
        if (temporaryUnavailableDaysRemaining <= 0)
            return;

        temporaryUnavailableDaysRemaining--;

        if (temporaryUnavailableDaysRemaining == 0)
            temporaryUnavailableReason = string.Empty;
    }




    public string UnavailableReason
    {
        get
        {
            if (IsPermanentlyLost)
            {
                return PermanentLossReason switch
                {
                    PermanentLossReason.Mechanical => "Vehicle permanently lost",
                    PermanentLossReason.Driver => "Driver resigned",
                    PermanentLossReason.Regulatory => "Vehicle confiscated",
                    _ => "Vehicle unavailable"
                };
            }

            if (AssignedDriver == null)
                return "No driver assigned";

            if (AssignedDriver.HasResigned)
                return "Driver resigned";

            if (!AssignedDriver.IsAvailable)
                return "Driver unavailable";
            
            if (IsTemporarilyUnavailable)
            {
                string reason = string.IsNullOrWhiteSpace(
                    temporaryUnavailableReason)
                    ? "Temporarily unavailable"
                    : temporaryUnavailableReason;

                return $"{reason} " +
                    $"({temporaryUnavailableDaysRemaining} day(s) remaining)";
            }

            return "";
        }
    }
}

[Serializable]
public class JeepneySnapshot
{
    public string Name;
    public float ConditionValue;
    public JeepCondition Condition;
    public string DriverName;
}

